using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcCheckbox = AwA.Arc.Checkbox;
using ArcInput = AwA.Arc.Input;
using ArcTextarea = AwA.Arc.Textarea;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Team member identity inside <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardPerson(string Id, string Name, string Role);

/// <summary>External tool link (Figma, GitHub, Stripe) attached to a project in <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardLink(string Tool, string Label, string Detail, string Url);

/// <summary>Project descriptor inside <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardProject(
    string Id,
    string Name,
    string Tone,
    string LeadId,
    string Status,
    string StartDate,
    string EndDate,
    string Summary,
    IReadOnlyList<string> TeamIds,
    IReadOnlyList<ProjectBoardLink> Links);

/// <summary>Project milestone displayed on the interactive milestone track in <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardMilestone(string Id, string ProjectId, string Name, string Date);

/// <summary>Checklist subtask belonging to a <see cref="ProjectBoardTask"/>.</summary>
public sealed record ProjectBoardSubtask(string Id, string Label, bool Done);

/// <summary>Work item displayed across Overview, Tasks, Activity, and the detail drawer in <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardTask(
    string Id,
    string ProjectId,
    string? MilestoneId,
    string Title,
    string Stage,
    string AssigneeId,
    string DueDate,
    string Priority,
    string? Description = null,
    IReadOnlyList<ProjectBoardSubtask>? Subtasks = null);

/// <summary>Activity and comment event entry inside <see cref="ProjectBoard"/>.</summary>
public sealed record ProjectBoardActivity(
    string Id,
    string ProjectId,
    string ActorId,
    string Kind,
    string Verb,
    string? TaskId = null,
    string? Target = null,
    string? Detail = null,
    string? Tool = null,
    string? Body = null,
    string Day = "2026-11-12",
    string Time = "Just now",
    bool ForMe = false,
    bool Read = true);

/// <summary>
/// Full-page Project Overview workspace screen (1:1 port of official <c>uiarc.dev/components/screens/project-board</c>):
/// <para>
/// Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs
/// (<c>Overview</c>, <c>Tasks</c>, <c>Activity</c>, <c>Projects</c>), project status switcher, team avatar filter,
/// a single retained 60fps <see cref="DrawingSurface"/> rendering animated stat cards with circular progress ring,
/// interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with
/// pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory,
/// and an isolated right task detail / team panel leaf.
/// </para>
/// </summary>
public sealed partial class ProjectBoard : Component
{
    public const string CurrentUserId = "emma-collins";
    public const string TodayIso = "2026-11-12";
    private const string WeekEndIso = "2026-11-15";

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_ringStroke = new(3.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stageRingStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_chevronStroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_borderStroke = new(1.0f);
    private static readonly Stroke s_focusStroke = new(2.0f);

    /// <summary>All task workflow stages in lifecycle order.</summary>
    public static IReadOnlyList<string> AllStages { get; } = ["Planned", "In progress", "Review", "Done"];

    /// <summary>Task stage display order in grouped lists.</summary>
    public static IReadOnlyList<string> StageDisplayOrder { get; } = ["In progress", "Review", "Planned", "Done"];

    /// <summary>Task priority levels.</summary>
    public static IReadOnlyList<string> AllPriorities { get; } = ["Urgent", "High", "Medium", "Low"];

    /// <summary>Project status options.</summary>
    public static IReadOnlyList<string> AllStatuses { get; } = ["On track", "At risk", "Off track", "Paused", "Completed"];

    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static readonly string[] s_weekdays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] s_shortWeekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly string[] s_newProjectTones = ["green", "orchid", "rose", "sky"];
    private static readonly string[] s_myTaskScopes = ["all", "week"];
    private static readonly string[] s_myTaskScopeLabels = ["All", "This week"];
    private static readonly string[] s_projTaskScopes = ["all", "mine", "week"];
    private static readonly string[] s_projTaskScopeLabels = ["All", "Mine", "This week"];
    private static readonly string[] s_activityFilters = ["all", "comments", "updates", "work"];
    private static readonly string[] s_activityFilterLabels = ["All", "Comments", "Updates", "Code & design"];
    private static readonly string[] s_smallInts = BuildSmallIntStrings(128);
    private static readonly string[] s_smallPcts = BuildSmallPctStrings(101);

    private static readonly Color s_reviewColorDark = Oklch.ToColor(0.72, 0.14, 242.0);
    private static readonly Color s_reviewColorLight = Oklch.ToColor(0.54, 0.14, 242.0);
    private static readonly Color s_toneTealDark = Oklch.ToColor(0.72, 0.14, 178.0);
    private static readonly Color s_toneTealLight = Oklch.ToColor(0.54, 0.15, 178.0);
    private static readonly Color s_toneVioletDark = Oklch.ToColor(0.72, 0.14, 285.0);
    private static readonly Color s_toneVioletLight = Oklch.ToColor(0.54, 0.15, 285.0);
    private static readonly Color s_toneSkyDark = Oklch.ToColor(0.72, 0.14, 232.0);
    private static readonly Color s_toneSkyLight = Oklch.ToColor(0.54, 0.15, 232.0);
    private static readonly Color s_toneAmberDark = Oklch.ToColor(0.72, 0.14, 72.0);
    private static readonly Color s_toneAmberLight = Oklch.ToColor(0.54, 0.15, 72.0);
    private static readonly Color s_toneGreenDark = Oklch.ToColor(0.72, 0.14, 150.0);
    private static readonly Color s_toneGreenLight = Oklch.ToColor(0.54, 0.15, 150.0);
    private static readonly Color s_toneOrchidDark = Oklch.ToColor(0.72, 0.14, 318.0);
    private static readonly Color s_toneOrchidLight = Oklch.ToColor(0.54, 0.15, 318.0);
    private static readonly Color s_toneRoseDark = Oklch.ToColor(0.72, 0.14, 12.0);
    private static readonly Color s_toneRoseLight = Oklch.ToColor(0.54, 0.15, 12.0);
    private static readonly Color s_toneDefaultDark = Oklch.ToColor(0.72, 0.14, 240.0);
    private static readonly Color s_toneDefaultLight = Oklch.ToColor(0.54, 0.15, 240.0);

    private static string[] BuildSmallIntStrings(int count)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = i.ToString(CultureInfo.InvariantCulture);
        return arr;
    }

    private static string[] BuildSmallPctStrings(int count)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = i.ToString(CultureInfo.InvariantCulture) + "%";
        return arr;
    }

    private static string IntStr(int n)
        => (uint)n < (uint)s_smallInts.Length ? s_smallInts[n] : n.ToString(CultureInfo.InvariantCulture);

    private static string PctStr(int n)
        => (uint)n < (uint)s_smallPcts.Length ? s_smallPcts[n] : n.ToString(CultureInfo.InvariantCulture) + "%";

    private const float WideBreakpoint = 680f;
    private const float CompactBreakpoint = 520f;
    private const float TaskRowH = 38f;
    private const float StageHeaderH = 32f;
    private const float ActivityRowBaseH = 44f;
    private const float ProjectRowH = 56f;

    /// <summary>Default team directory matching official Arc UI.</summary>
    public static IReadOnlyList<ProjectBoardPerson> DefaultPeople { get; } = CreateDefaultPeople();

    /// <summary>Default 4 projects matching official Arc UI.</summary>
    public static IReadOnlyList<ProjectBoardProject> DefaultProjects { get; } = CreateDefaultProjects();

    /// <summary>Default 16 milestones matching official Arc UI.</summary>
    public static IReadOnlyList<ProjectBoardMilestone> DefaultMilestones { get; } = CreateDefaultMilestones();

    /// <summary>Default 43 tasks matching official Arc UI.</summary>
    public static IReadOnlyList<ProjectBoardTask> DefaultTasks { get; } = CreateDefaultTasks();

    /// <summary>Default 18 activity entries matching official Arc UI.</summary>
    public static IReadOnlyList<ProjectBoardActivity> DefaultActivity { get; } = CreateDefaultActivity();

    // Isolated reactive states (NEVER read inside ProjectBoard.Build() -> 0 root rebuilds!)
    private readonly State<int> _chromeVersion = new(0);
    private readonly State<int> _panelVersion = new(0);
    private readonly State<int> _overlayVersion = new(0);
    private State<string> _openTasksCountText = new("12");
    private State<string> _myTasksCountText = new("5");
    private State<string> _inboxCountText = new("3");
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<string, State<string>> _projectPctText = new(StringComparer.Ordinal);
    private readonly Ref<Element> _surfaceRef = new();

    // Cached delegates (zero per-frame or per-build delegate allocation)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Mutable workspace state
    private readonly Dictionary<string, ProjectBoardPerson> _peopleById = new(StringComparer.Ordinal);
    private readonly List<ProjectBoardProject> _projects = new();
    private readonly List<ProjectBoardMilestone> _milestones = new();
    private readonly List<ProjectBoardTask> _tasks = new();
    private readonly List<ProjectBoardActivity> _activity = new();
    private readonly Dictionary<string, string> _previousStage = new(StringComparer.Ordinal);
    private readonly HashSet<string> _collapsedStages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _milestoneShareCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _milestoneShareVel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _milestoneShareTarget = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _milestoneSelCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _milestoneSelVel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _stageOpenCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _stageOpenVel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _projectProgressCur = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _projectProgressVel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _projectProgressTarget = new(StringComparer.Ordinal);

    private string _activeProjectId = "checkout";
    private string _activeView = "overview"; // "overview", "tasks", "activity", "projects", "my-tasks", "inbox"
    private string? _selectedMilestoneId;
    private string? _personFilterId;
    private string _taskScope = "all"; // "all", "mine", "week"
    private string _activityFilter = "all"; // "all", "comments", "updates", "work"
    private string? _selectedTaskId;
    private string? _copiedLinkKey;
    private bool _shareCopied;
    private bool _compactSidebarOpen;
    private bool _compactDetailsOpen;
    private int _localEventSeq;

    // 60Hz animated KPI stat springs
    private double _statCompleteShare, _statCompleteShareVel, _statCompleteShareTarget;
    private double _statCompletePct, _statCompletePctVel, _statCompletePctTarget;
    private double _statOpenCount, _statOpenCountVel, _statOpenCountTarget;
    private double _statDueWeek, _statDueWeekVel, _statDueWeekTarget;
    private double _statDaysLeft, _statDaysLeftVel, _statDaysLeftTarget;

    // Pointer hover, keyboard focus, and drag-to-reorder state (zero VDOM rebuilds, zero string concat!)
    private HitKind _hoveredHitKind;
    private string? _hoveredHitId;
    private string? _focusedTaskId;
    private bool _surfaceFocused;

    private string? _dragTaskId;
    private string? _pendingDragTaskId;
    private string? _pendingDragStage;
    private float _dragStartY;
    private float _dragCurrentY;
    private bool _dragActive;
    private string? _dragDropStage;
    private int _dragDropIndex;
    private float _dragIndicatorY;

    // Hit-test geometry recorded during Paint (surface-local coordinates)
    private readonly List<MilestoneHit> _milestoneHits = new();
    private readonly List<StageHeaderHit> _stageHeaderHits = new();
    private readonly List<TaskRowHit> _taskRowHits = new();
    private readonly List<ActivityRowHit> _activityRowHits = new();
    private readonly List<ProjectRowHit> _projectRowHits = new();
    private readonly List<ActionChipHit> _chipHits = new();
    private Rect _statusPillRect;
    private bool _hasStatusPillRect;

    // Animation loop & layout bookkeeping
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private float _lastMeasuredHeight = -1f;

    // Static zero-alloc stage pie paths (origin-centered, scaled to r * 0.58f where r = 6.5f => 3.77f)
    private static readonly VectorPath s_stageInProgressPie = new PathBuilder()
        .MoveTo(0f, 0f)
        .AddArc(default, 3.77f, 3.77f, -MathF.PI * 0.5f, MathF.PI, connect: true)
        .Close()
        .ToPath();
    private static readonly VectorPath s_stageReviewPie = new PathBuilder()
        .MoveTo(0f, 0f)
        .AddArc(default, 3.77f, 3.77f, -MathF.PI * 0.5f, MathF.PI * 1.5f, connect: true)
        .Close()
        .ToPath();

    // Retained DisplayList cache for static workspace during 60Hz drag-to-reorder
    private readonly record struct DragWorkspaceCacheKey(
        int WidthTenths,
        int HeightTenths,
        bool IsDark,
        string ActiveView,
        string ActiveProjectId,
        string? SelectedMilestoneId,
        string? PersonFilterId,
        string DragTaskId,
        string? DragDropStage,
        int DragDropIndex);

    private readonly DrawingContext _dragCacheDc = new(0);
    private DragWorkspaceCacheKey _dragWorkspaceKey;
    private DisplayList? _cachedDragWorkspace;

    // Cached text layouts, reusable path builder, and zero-alloc paint scratch buffers
    private readonly PathBuilder _pathBuilder = new();
    private readonly List<ProjectBoardMilestone> _scratchMilestones = new();
    private readonly List<ProjectBoardTask> _scratchProjectTasks = new();
    private readonly List<ProjectBoardTask> _scratchViewTasks = new();
    private readonly List<ProjectBoardTask> _scratchStageTasks = new();
    private readonly List<ProjectBoardActivity> _scratchActivities = new();
    private readonly Dictionary<string, int> _commentCountCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MilestoneStats> _milestoneStatsCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _shortDateCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _shortWeekdayCache = new(StringComparer.Ordinal);
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<string, AvatarColors> _avatarColorCache = new(StringComparer.Ordinal);
    private bool _avatarCacheDark;
    private bool _avatarCacheInitialized;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public ProjectBoard()
    {
        _paintDelegate = PaintWorkspace;
        _measureDelegate = MeasureWorkspace;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = _ => HandlePointerLeave();
        _pointerDownDelegate = HandlePointerDown;
        _pointerUpDelegate = HandlePointerUp;
        _pointerCancelDelegate = _ => CancelDrag();
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    /// <summary>Initial active project ID (defaults to <c>"checkout"</c>).</summary>
    public string DefaultProject { get; set; } = "checkout";

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when a task moves to a different workflow stage (<c>(taskId, newStage)</c>).</summary>
    public Action<string, string>? OnTaskMove { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<ProjectBoard>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer screen root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public inspection properties ----

    public string ActiveProjectId => _activeProjectId;
    public string ActiveView => _activeView;
    public string? SelectedMilestoneId => _selectedMilestoneId;
    public string? PersonFilterId => _personFilterId;
    public string? SelectedTaskId => _selectedTaskId;
    public string TaskScope => _taskScope;
    public string ActivityFilter => _activityFilter;
    public IReadOnlyList<ProjectBoardProject> Projects => _projects;
    public IReadOnlyList<ProjectBoardMilestone> Milestones => _milestones;
    public IReadOnlyList<ProjectBoardTask> Tasks => _tasks;
    public IReadOnlyList<ProjectBoardActivity> Activity => _activity;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Interactive Commands

    /// <summary>Switches the active project and navigates to its Overview without rebuilding <see cref="ProjectBoard"/>.</summary>
    public void SelectProject(string projectId)
    {
        EnsureInitialized();
        var proj = FindProject(projectId);
        if (proj is null) return;

        _activeProjectId = proj.Id;
        _activeView = "overview";
        _selectedMilestoneId = FindDefaultMilestoneId(proj.Id);
        _personFilterId = null;
        _taskScope = "all";
        _selectedTaskId = null;
        _shareCopied = false;
        _copiedLinkKey = null;
        _compactSidebarOpen = false;
        _compactDetailsOpen = false;

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        SyncCounts();
        BumpChrome();
        BumpPanel();
        BumpOverlay();
        _announcement.Value = "Switched to project " + proj.Name;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Switches the active view (<c>"overview"</c>, <c>"tasks"</c>, <c>"activity"</c>, <c>"projects"</c>, <c>"my-tasks"</c>, <c>"inbox"</c>).</summary>
    public void SetView(string viewId)
    {
        EnsureInitialized();
        string normalized = viewId switch
        {
            "overview" or "tasks" or "activity" or "projects" or "my-tasks" or "inbox" => viewId,
            "home" => "projects",
            _ => "overview",
        };
        if (string.Equals(_activeView, normalized, StringComparison.Ordinal))
        {
            if (_compactSidebarOpen)
            {
                _compactSidebarOpen = false;
                BumpOverlay();
            }
            return;
        }

        _activeView = normalized;
        _compactSidebarOpen = false;
        if (normalized == "tasks")
        {
            // Official Tasks view starts with Done collapsed
            _collapsedStages.Add("Done");
            _stageOpenCur["Done"] = 0.0;
        }
        else if (normalized == "overview")
        {
            _collapsedStages.Remove("Done");
            _stageOpenCur["Done"] = 1.0;
        }

        if (normalized is "projects" or "my-tasks" or "inbox")
        {
            _selectedTaskId = null;
        }

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        BumpChrome();
        BumpPanel();
        BumpOverlay();
        _announcement.Value = "Showing " + normalized + " view";
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Selects or toggles a milestone filter on the active project with zero VDOM rebuilds.</summary>
    public void SelectMilestone(string? milestoneId)
    {
        EnsureInitialized();
        string? next = string.Equals(_selectedMilestoneId, milestoneId, StringComparison.Ordinal)
            ? null
            : milestoneId;
        _selectedMilestoneId = next;

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);

        var ms = next is not null ? FindMilestone(next) : null;
        _announcement.Value = ms is not null ? "Filtered tasks to milestone " + ms.Name : "Cleared milestone filter";
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Sets the project status (<c>On track</c>, <c>At risk</c>, <c>Off track</c>, <c>Paused</c>).</summary>
    public void SetProjectStatus(string projectId, string status)
    {
        EnsureInitialized();
        int idx = FindProjectIndex(projectId);
        if (idx < 0) return;
        if (string.Equals(_projects[idx].Status, status, StringComparison.Ordinal)) return;

        _projects[idx] = _projects[idx] with { Status = status };
        BumpChrome();
        _announcement.Value = _projects[idx].Name + " status set to " + status;
        InvalidateSurfacePaint();
    }

    /// <summary>Cycles the active project status to the next option.</summary>
    public void CycleProjectStatus(string projectId)
    {
        EnsureInitialized();
        var proj = FindProject(projectId);
        if (proj is null) return;
        int idx = IndexOf(AllStatuses, proj.Status);
        string next = AllStatuses[(idx + 1) % AllStatuses.Count];
        SetProjectStatus(projectId, next);
    }

    /// <summary>Toggles a task between <c>Done</c> and its previous active stage with 60Hz spring animations and zero VDOM rebuilds.</summary>
    public void ToggleTaskDone(string taskId)
    {
        EnsureInitialized();
        var task = FindTask(taskId);
        if (task is null) return;
        string target = string.Equals(task.Stage, "Done", StringComparison.Ordinal)
            ? (_previousStage.TryGetValue(taskId, out string? prev) ? prev : "In progress")
            : "Done";
        SetTaskStage(taskId, target);
    }

    /// <summary>Updates a task's workflow stage, smoothly animating all stats, progress rings, and milestone bars with 0 root rebuilds.</summary>
    public void SetTaskStage(string taskId, string stage)
    {
        EnsureInitialized();
        int idx = FindTaskIndex(taskId);
        if (idx < 0) return;
        var task = _tasks[idx];
        if (string.Equals(task.Stage, stage, StringComparison.Ordinal)) return;

        if (!string.Equals(task.Stage, "Done", StringComparison.Ordinal))
        {
            _previousStage[taskId] = task.Stage;
        }
        _tasks[idx] = task with { Stage = stage };

        AddLocalActivity(
            task.ProjectId,
            "status",
            string.Equals(stage, "Done", StringComparison.Ordinal) ? "completed" : "moved",
            taskId: task.Id,
            detail: string.Equals(stage, "Done", StringComparison.Ordinal) ? null : "to " + stage);

        OnTaskMove?.Invoke(task.Id, stage);
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        SyncCounts();
        if (string.Equals(_selectedTaskId, taskId, StringComparison.Ordinal))
        {
            BumpPanel();
        }
        _announcement.Value = string.Equals(stage, "Done", StringComparison.Ordinal)
            ? "Completed " + task.Title
            : "Moved " + task.Title + " to " + stage;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Reorders a task within its stage or moves it across stages with zero root rebuilds.</summary>
    public void ReorderOrMoveTask(string taskId, string targetStage, int targetIndexInStage)
    {
        EnsureInitialized();
        int oldIdx = FindTaskIndex(taskId);
        if (oldIdx < 0) return;

        var task = _tasks[oldIdx];
        bool stageChanged = !string.Equals(task.Stage, targetStage, StringComparison.Ordinal);
        if (stageChanged && !string.Equals(task.Stage, "Done", StringComparison.Ordinal))
        {
            _previousStage[taskId] = task.Stage;
        }

        var updated = stageChanged ? task with { Stage = targetStage } : task;
        _tasks.RemoveAt(oldIdx);

        // Locate insertion index among tasks matching targetStage & project
        int insertAt = _tasks.Count;
        int seenInStage = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (string.Equals(_tasks[i].ProjectId, updated.ProjectId, StringComparison.Ordinal)
                && string.Equals(_tasks[i].Stage, targetStage, StringComparison.Ordinal))
            {
                if (seenInStage == targetIndexInStage)
                {
                    insertAt = i;
                    break;
                }
                seenInStage++;
                insertAt = i + 1;
            }
        }
        _tasks.Insert(Math.Clamp(insertAt, 0, _tasks.Count), updated);

        if (stageChanged)
        {
            AddLocalActivity(
                updated.ProjectId,
                "status",
                string.Equals(targetStage, "Done", StringComparison.Ordinal) ? "completed" : "moved",
                taskId: updated.Id,
                detail: string.Equals(targetStage, "Done", StringComparison.Ordinal) ? null : "to " + targetStage);
            OnTaskMove?.Invoke(updated.Id, targetStage);
            SyncCounts();
        }

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        if (string.Equals(_selectedTaskId, taskId, StringComparison.Ordinal))
        {
            BumpPanel();
        }
        _announcement.Value = stageChanged
            ? "Moved " + updated.Title + " to " + targetStage
            : "Reordered " + updated.Title;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Collapses or expands a workflow stage group smoothly with zero VDOM rebuilds.</summary>
    public void ToggleStageCollapsed(string stage)
    {
        EnsureInitialized();
        if (!_collapsedStages.Add(stage))
        {
            _collapsedStages.Remove(stage);
        }

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (!animate)
        {
            _stageOpenCur[stage] = _collapsedStages.Contains(stage) ? 0.0 : 1.0;
            _stageOpenVel[stage] = 0.0;
        }
        _announcement.Value = (_collapsedStages.Contains(stage) ? "Collapsed " : "Expanded ") + stage;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Filters tasks by a team member (pass null or the active person ID again to clear).</summary>
    public void SetPersonFilter(string? personId)
    {
        EnsureInitialized();
        string? next = string.Equals(_personFilterId, personId, StringComparison.Ordinal) ? null : personId;
        _personFilterId = next;
        BumpChrome();
        BumpPanel();
        _announcement.Value = next is not null ? "Filtering tasks by " + PersonName(next) : "Cleared person filter";
        InvalidateSurfaceLayout();
    }

    /// <summary>Updates the Tasks view scope filter (<c>"all"</c>, <c>"mine"</c>, <c>"week"</c>).</summary>
    public void SetTaskScope(string scope)
    {
        EnsureInitialized();
        if (string.Equals(_taskScope, scope, StringComparison.Ordinal)) return;
        _taskScope = scope;
        InvalidateSurfaceLayout();
    }

    /// <summary>Updates the Activity view category filter (<c>"all"</c>, <c>"comments"</c>, <c>"updates"</c>, <c>"work"</c>).</summary>
    public void SetActivityFilter(string filter)
    {
        EnsureInitialized();
        if (string.Equals(_activityFilter, filter, StringComparison.Ordinal)) return;
        _activityFilter = filter;
        InvalidateSurfaceLayout();
    }

    /// <summary>Opens the right task detail drawer for the given task without rebuilding <see cref="ProjectBoard"/>.</summary>
    public void OpenTask(string taskId)
    {
        EnsureInitialized();
        if (FindTask(taskId) is null) return;
        _selectedTaskId = taskId;
        _focusedTaskId = taskId;
        if (_compactDetailsOpen)
        {
            _compactDetailsOpen = false;
            BumpOverlay();
        }
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Closes the right task detail drawer and returns to the Project Details panel.</summary>
    public void CloseTask()
    {
        if (_selectedTaskId is null) return;
        _selectedTaskId = null;
        BumpPanel();
        InvalidateSurfacePaint();
    }

    /// <summary>Updates editable fields of a task (title, description, priority, assignee, milestone).</summary>
    public void UpdateTask(
        string taskId,
        string? title = null,
        string? description = null,
        string? priority = null,
        string? assigneeId = null,
        string? milestoneId = null,
        bool clearMilestone = false)
    {
        EnsureInitialized();
        int idx = FindTaskIndex(taskId);
        if (idx < 0) return;

        var t = _tasks[idx];
        _tasks[idx] = t with
        {
            Title = title is not null ? (string.IsNullOrWhiteSpace(title) ? "Untitled task" : title) : t.Title,
            Description = description ?? t.Description,
            Priority = priority ?? t.Priority,
            AssigneeId = assigneeId ?? t.AssigneeId,
            MilestoneId = clearMilestone ? null : (milestoneId ?? t.MilestoneId),
        };

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        SyncCounts();
        BumpPanel();
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Toggles completion of a subtask inside a task's checklist.</summary>
    public void ToggleSubtask(string taskId, string subtaskId)
    {
        EnsureInitialized();
        int idx = FindTaskIndex(taskId);
        if (idx < 0) return;
        var task = _tasks[idx];
        if (task.Subtasks is not { Count: > 0 } subs) return;

        var next = new List<ProjectBoardSubtask>(subs.Count);
        for (int i = 0; i < subs.Count; i++)
        {
            var s = subs[i];
            next.Add(string.Equals(s.Id, subtaskId, StringComparison.Ordinal) ? s with { Done = !s.Done } : s);
        }
        _tasks[idx] = task with { Subtasks = next };
        BumpPanel();
        _announcement.Value = "Updated subtask";
    }

    /// <summary>Appends a new subtask to a task's checklist.</summary>
    public void AddSubtask(string taskId, string label)
    {
        EnsureInitialized();
        string trimmed = label.Trim();
        if (trimmed.Length == 0) return;

        int idx = FindTaskIndex(taskId);
        if (idx < 0) return;
        var task = _tasks[idx];
        var next = task.Subtasks is not null
            ? new List<ProjectBoardSubtask>(task.Subtasks)
            : new List<ProjectBoardSubtask>();
        string subId = string.Concat(task.Id, "-", next.Count.ToString(CultureInfo.InvariantCulture), "-", (++_localEventSeq).ToString(CultureInfo.InvariantCulture));
        next.Add(new ProjectBoardSubtask(subId, trimmed, false));
        _tasks[idx] = task with { Subtasks = next };
        BumpPanel();
        _announcement.Value = "Added subtask " + trimmed;
    }

    /// <summary>Posts a new comment on a task and updates comment counts on the canvas immediately.</summary>
    public void AddComment(string taskId, string body)
    {
        EnsureInitialized();
        string trimmed = body.Trim();
        if (trimmed.Length == 0) return;
        var task = FindTask(taskId);
        if (task is null) return;

        AddLocalActivity(task.ProjectId, "comment", "commented on", taskId: task.Id, body: trimmed);
        RebuildCommentCounts();
        BumpPanel();
        InvalidateSurfacePaint();
        _announcement.Value = "Comment added to " + task.Id;
    }

    /// <summary>Creates a new task in the active project and opens it in the task detail drawer.</summary>
    public void CreateNewTask(string? milestoneId = null)
    {
        EnsureInitialized();
        string projectId = _activeProjectId;
        string? msId = milestoneId ?? _selectedMilestoneId ?? FindDefaultMilestoneId(projectId);
        string prefix = projectId switch
        {
            "checkout" => "CHK",
            "mobile" => "MOB",
            "api" => "API",
            "brand" => "BRD",
            _ => "NEW",
        };
        int maxNum = 100;
        for (int i = 0; i < _tasks.Count; i++)
        {
            string id = _tasks[i].Id;
            if (id.StartsWith(prefix + "-", StringComparison.Ordinal)
                && int.TryParse(id.AsSpan(prefix.Length + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                && n > maxNum)
            {
                maxNum = n;
            }
        }
        string newId = prefix + "-" + (maxNum + 1).ToString(CultureInfo.InvariantCulture);
        string due = FindMilestone(msId)?.Date ?? "2026-11-19";
        if (string.CompareOrdinal(due, TodayIso) < 0) due = "2026-11-19";

        var created = new ProjectBoardTask(newId, projectId, msId, "Untitled task", "Planned", CurrentUserId, due, "Medium");
        _tasks.Insert(0, created);
        AddLocalActivity(projectId, "task", "created", taskId: newId);

        _selectedTaskId = newId;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        RecomputeTargets(animate);
        SyncCounts();
        BumpChrome();
        BumpPanel();
        _announcement.Value = "Created task " + newId;
        TriggerRender(animate, layoutChanged: true);
    }

    /// <summary>Creates a new project and opens it in Overview.</summary>
    public void CreateNewProject()
    {
        EnsureInitialized();
        int num = Math.Max(1, _projects.Count - 3);
        string id = "project-" + (++_localEventSeq).ToString(CultureInfo.InvariantCulture);
        string tone = s_newProjectTones[(num - 1) % s_newProjectTones.Length];
        _projects.Add(new ProjectBoardProject(
            id,
            "Untitled project " + num.ToString(CultureInfo.InvariantCulture),
            tone,
            CurrentUserId,
            "On track",
            TodayIso,
            "2026-12-27",
            "Add a few lines about what this project is for, then plan its first milestone.",
            [CurrentUserId],
            Array.Empty<ProjectBoardLink>()));
        SelectProject(id);
    }

    /// <summary>Marks all inbox items for the current user as read.</summary>
    public void MarkAllInboxRead()
    {
        EnsureInitialized();
        for (int i = 0; i < _activity.Count; i++)
        {
            if (_activity[i].ForMe && !_activity[i].Read)
            {
                _activity[i] = _activity[i] with { Read = true };
            }
        }
        SyncCounts();
        BumpChrome();
        InvalidateSurfacePaint();
    }

    // ---- Test hit-rect inspection helpers ----

    internal bool TryGetMilestoneRect(string milestoneId, out Rect rect)
    {
        for (int i = 0; i < _milestoneHits.Count; i++)
        {
            if (string.Equals(_milestoneHits[i].MilestoneId, milestoneId, StringComparison.Ordinal))
            {
                rect = _milestoneHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetTaskRowRect(string taskId, out Rect rect)
    {
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            if (string.Equals(_taskRowHits[i].TaskId, taskId, StringComparison.Ordinal))
            {
                rect = _taskRowHits[i].RowBounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetTaskStageButtonRect(string taskId, out Rect rect)
    {
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            if (string.Equals(_taskRowHits[i].TaskId, taskId, StringComparison.Ordinal))
            {
                rect = _taskRowHits[i].StageButtonBounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetTaskGripRect(string taskId, out Rect rect)
    {
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            if (string.Equals(_taskRowHits[i].TaskId, taskId, StringComparison.Ordinal))
            {
                rect = _taskRowHits[i].GripBounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetStageHeaderRect(string stage, out Rect rect)
    {
        for (int i = 0; i < _stageHeaderHits.Count; i++)
        {
            if (string.Equals(_stageHeaderHits[i].Stage, stage, StringComparison.Ordinal))
            {
                rect = _stageHeaderHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetProjectRowRect(string projectId, out Rect rect)
    {
        for (int i = 0; i < _projectRowHits.Count; i++)
        {
            if (string.Equals(_projectRowHits[i].ProjectId, projectId, StringComparison.Ordinal))
            {
                rect = _projectRowHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    internal bool TryGetStatusPillRect(out Rect rect)
    {
        rect = _statusPillRect;
        return _hasStatusPillRect;
    }

    // ----------------------------------------------------------------- Lifecycle & Root Build

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // Single retained 60fps DrawingSurface for Overview / Tasks / Activity / Projects
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Project workspace",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-project-canvas";

        var mainScroll = new Div
        {
            Class = "flex-1 min-w-0 min-h-0 overflow-y-auto bg-background",
            Children = [surface],
        };

        var centerCol = new Div
        {
            Class = "flex flex-1 min-w-0 min-h-0 flex-col overflow-hidden bg-background",
            Children =
            [
                new HeaderLeaf { Owner = this, ChromeVersion = _chromeVersion, OpenTasksCountText = _openTasksCountText },
                mainScroll,
            ],
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Children =
            [
                new SidebarLeaf
                {
                    Owner = this,
                    ChromeVersion = _chromeVersion,
                    MyTasksCountText = _myTasksCountText,
                    InboxCountText = _inboxCountText,
                },
                centerCol,
                new RightPanelLeaf { Owner = this, PanelVersion = _panelVersion },
                new CompactOverlayLeaf
                {
                    Owner = this,
                    OverlayVersion = _overlayVersion,
                    ChromeVersion = _chromeVersion,
                    PanelVersion = _panelVersion,
                    MyTasksCountText = _myTasksCountText,
                    InboxCountText = _inboxCountText,
                },
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-project-board",
            "@container relative flex w-full h-[760px] flex-row overflow-hidden rounded-[16px] border border-border bg-background text-foreground",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & Target Sync

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _peopleById.Clear();
        for (int i = 0; i < DefaultPeople.Count; i++)
        {
            _peopleById[DefaultPeople[i].Id] = DefaultPeople[i];
        }

        _projects.Clear();
        _projects.AddRange(DefaultProjects);
        _milestones.Clear();
        _milestones.AddRange(DefaultMilestones);
        _tasks.Clear();
        _tasks.AddRange(DefaultTasks);
        _activity.Clear();
        _activity.AddRange(DefaultActivity);

        _activeProjectId = FindProject(DefaultProject) is not null ? DefaultProject : _projects[0].Id;
        _selectedMilestoneId = FindDefaultMilestoneId(_activeProjectId);

        for (int i = 0; i < StageDisplayOrder.Count; i++)
        {
            _stageOpenCur[StageDisplayOrder[i]] = 1.0;
            _stageOpenVel[StageDisplayOrder[i]] = 0.0;
        }

        RecomputeTargets(animate: false);
        SyncCounts(seed: true);
        RebuildCommentCounts();
    }

    private void RebuildCommentCounts()
    {
        _commentCountCache.Clear();
        for (int i = 0; i < _activity.Count; i++)
        {
            var a = _activity[i];
            if (a.TaskId is not null && string.Equals(a.Kind, "comment", StringComparison.Ordinal))
            {
                _commentCountCache[a.TaskId] = _commentCountCache.GetValueOrDefault(a.TaskId) + 1;
            }
        }
    }

    private void RecomputeTargets(bool animate)
    {
        var proj = FindProject(_activeProjectId) ?? _projects[0];
        int total = 0, done = 0, dueWeek = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (!string.Equals(t.ProjectId, proj.Id, StringComparison.Ordinal)) continue;
            total++;
            if (string.Equals(t.Stage, "Done", StringComparison.Ordinal))
            {
                done++;
            }
            else if (IsDueThisWeek(t))
            {
                dueWeek++;
            }
        }

        double share = total > 0 ? done / (double)total : 0.0;
        double pct = Math.Round(share * 100.0);
        int open = total - done;
        int daysLeft = Math.Max(0, DaysBetween(TodayIso, proj.EndDate));

        _statCompleteShareTarget = share;
        _statCompletePctTarget = pct;
        _statOpenCountTarget = open;
        _statDueWeekTarget = dueWeek;
        _statDaysLeftTarget = daysLeft;

        if (!animate)
        {
            _statCompleteShare = _statCompleteShareTarget;
            _statCompleteShareVel = 0;
            _statCompletePct = _statCompletePctTarget;
            _statCompletePctVel = 0;
            _statOpenCount = _statOpenCountTarget;
            _statOpenCountVel = 0;
            _statDueWeek = _statDueWeekTarget;
            _statDueWeekVel = 0;
            _statDaysLeft = _statDaysLeftTarget;
            _statDaysLeftVel = 0;
        }

        // Milestone fill & selection targets + cached MilestoneStats
        _milestoneStatsCache.Clear();
        for (int i = 0; i < _milestones.Count; i++)
        {
            var ms = _milestones[i];
            var stats = ComputeMilestoneStatsUncached(ms.Id);
            _milestoneStatsCache[ms.Id] = stats;
            _milestoneShareTarget[ms.Id] = stats.Share;
            double selTarget = string.Equals(_selectedMilestoneId, ms.Id, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (!animate || !_milestoneShareCur.ContainsKey(ms.Id))
            {
                _milestoneShareCur[ms.Id] = stats.Share;
                _milestoneShareVel[ms.Id] = 0.0;
            }
            if (!animate || !_milestoneSelCur.ContainsKey(ms.Id))
            {
                _milestoneSelCur[ms.Id] = selTarget;
                _milestoneSelVel[ms.Id] = 0.0;
            }
        }

        // Project portfolio progress targets
        for (int i = 0; i < _projects.Count; i++)
        {
            var p = _projects[i];
            double pShare = ComputeProjectShare(p.Id);
            _projectProgressTarget[p.Id] = pShare;
            if (!animate || !_projectProgressCur.ContainsKey(p.Id))
            {
                _projectProgressCur[p.Id] = pShare;
                _projectProgressVel[p.Id] = 0.0;
            }
        }
    }

    private void SyncCounts(bool seed = false)
    {
        int projectOpen = 0;
        int myOpen = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (string.Equals(t.Stage, "Done", StringComparison.Ordinal)) continue;
            if (string.Equals(t.ProjectId, _activeProjectId, StringComparison.Ordinal)) projectOpen++;
            if (string.Equals(t.AssigneeId, CurrentUserId, StringComparison.Ordinal)) myOpen++;
        }

        int unread = 0;
        for (int i = 0; i < _activity.Count; i++)
        {
            if (_activity[i].ForMe && !_activity[i].Read) unread++;
        }

        string openText = projectOpen.ToString(CultureInfo.InvariantCulture);
        string myText = myOpen.ToString(CultureInfo.InvariantCulture);
        string inboxText = unread > 0 ? unread.ToString(CultureInfo.InvariantCulture) : "";

        if (seed)
        {
            _openTasksCountText = new(openText);
            _myTasksCountText = new(myText);
            _inboxCountText = new(inboxText);
            for (int i = 0; i < _projects.Count; i++)
            {
                string pid = _projects[i].Id;
                string pctText = ((int)Math.Round(ComputeProjectShare(pid) * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";
                _projectPctText[pid] = new State<string>(pctText);
            }
        }
        else
        {
            _openTasksCountText.Value = openText;
            _myTasksCountText.Value = myText;
            _inboxCountText.Value = inboxText;

            for (int i = 0; i < _projects.Count; i++)
            {
                string pid = _projects[i].Id;
                string pctText = ((int)Math.Round(ComputeProjectShare(pid) * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";
                GetProjectPctState(pid).Value = pctText;
            }
        }
    }

    private State<string> GetProjectPctState(string projectId)
    {
        if (!_projectPctText.TryGetValue(projectId, out var st))
        {
            st = new State<string>("0%");
            _projectPctText[projectId] = st;
        }
        return st;
    }

    private void BumpChrome() => _chromeVersion.Value = _chromeVersion.Peek() + 1;
    private void BumpPanel() => _panelVersion.Value = _panelVersion.Peek() + 1;
    private void BumpOverlay() => _overlayVersion.Value = _overlayVersion.Peek() + 1;

    private void TriggerRender(bool animate, bool layoutChanged)
    {
        if (layoutChanged) InvalidateSurfaceLayout();
        else InvalidateSurfacePaint();
        if (animate) EnsureLoop();
    }

    // ----------------------------------------------------------------- 60Hz Zero-Rebuild Animation Loop

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;
        var smooth = ArcMotionPresets.Smooth;
        var snappy = ArcMotionPresets.Snappy;

        anyMoving |= StepSpring(ref _statCompleteShare, ref _statCompleteShareVel, _statCompleteShareTarget, dt, smooth, 0.0008, 0.004);
        anyMoving |= StepSpring(ref _statCompletePct, ref _statCompletePctVel, _statCompletePctTarget, dt, smooth, 0.08, 0.3);
        anyMoving |= StepSpring(ref _statOpenCount, ref _statOpenCountVel, _statOpenCountTarget, dt, smooth, 0.04, 0.2);
        anyMoving |= StepSpring(ref _statDueWeek, ref _statDueWeekVel, _statDueWeekTarget, dt, smooth, 0.04, 0.2);
        anyMoving |= StepSpring(ref _statDaysLeft, ref _statDaysLeftVel, _statDaysLeftTarget, dt, smooth, 0.08, 0.3);

        for (int i = 0; i < _milestones.Count; i++)
        {
            string id = _milestones[i].Id;
            double shareCur = _milestoneShareCur.GetValueOrDefault(id);
            double shareVel = _milestoneShareVel.GetValueOrDefault(id);
            double shareTgt = _milestoneShareTarget.GetValueOrDefault(id);
            if (StepSpring(ref shareCur, ref shareVel, shareTgt, dt, smooth, 0.001, 0.005))
            {
                anyMoving = true;
            }
            _milestoneShareCur[id] = shareCur;
            _milestoneShareVel[id] = shareVel;

            double selCur = _milestoneSelCur.GetValueOrDefault(id);
            double selVel = _milestoneSelVel.GetValueOrDefault(id);
            double selTgt = string.Equals(_selectedMilestoneId, id, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (StepSpring(ref selCur, ref selVel, selTgt, dt, snappy, 0.003, 0.01))
            {
                anyMoving = true;
            }
            _milestoneSelCur[id] = selCur;
            _milestoneSelVel[id] = selVel;
        }

        for (int i = 0; i < StageDisplayOrder.Count; i++)
        {
            string st = StageDisplayOrder[i];
            double cur = _stageOpenCur.GetValueOrDefault(st, 1.0);
            double vel = _stageOpenVel.GetValueOrDefault(st);
            double tgt = _collapsedStages.Contains(st) ? 0.0 : 1.0;
            if (StepSpring(ref cur, ref vel, tgt, dt, snappy, 0.003, 0.01))
            {
                anyMoving = true;
            }
            _stageOpenCur[st] = cur;
            _stageOpenVel[st] = vel;
        }

        for (int i = 0; i < _projects.Count; i++)
        {
            string pid = _projects[i].Id;
            double cur = _projectProgressCur.GetValueOrDefault(pid);
            double vel = _projectProgressVel.GetValueOrDefault(pid);
            double tgt = _projectProgressTarget.GetValueOrDefault(pid);
            if (StepSpring(ref cur, ref vel, tgt, dt, smooth, 0.001, 0.005))
            {
                anyMoving = true;
            }
            _projectProgressCur[pid] = cur;
            _projectProgressVel[pid] = vel;
        }

        InvalidateSurfacePaint();

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }

    // ----------------------------------------------------------------- Retained Surface Measure & Paint

    private Size MeasureWorkspace(DrawingSurfaceMeasureContext ctx)
    {
        EnsureInitialized();
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 740f;
        float h = EstimateContentHeight(w);
        _lastMeasuredHeight = h;
        return new Size(w, MathF.Max(560f, h));
    }

    private static int ComputeStatsCols(float contentW)
        => contentW >= 600f ? 4 : (contentW >= 300f ? 2 : 1);

    private static int ComputeMilestoneCols(float contentW, int count)
        => count <= 0 ? 1
        : contentW >= 680f ? Math.Min(count, 5)
        : contentW >= 480f ? Math.Min(count, 3)
        : contentW >= 260f ? Math.Min(count, 2)
        : 1;

    private float EstimateContentHeight(float width)
    {
        bool wide = width >= WideBreakpoint;
        float padX = width <= CompactBreakpoint ? 16f : 28f;
        float padY = width <= CompactBreakpoint ? 16f : 24f;
        float contentW = MathF.Min(960f, MathF.Max(160f, width - padX * 2f));
        float y = padY;

        if (_activeView == "overview")
        {
            y += wide ? 116f : 138f; // Project hero + summary + props
            int statCols = ComputeStatsCols(contentW);
            int statRows = (4 + statCols - 1) / statCols;
            y += statRows * (statCols == 4 ? 104f : 92f) + 12f;
            y += 28f; // section gap

            // Milestone track
            FillProjectMilestones(_activeProjectId, _scratchMilestones);
            y += 32f; // section head
            int msCols = ComputeMilestoneCols(contentW, _scratchMilestones.Count);
            int msRows = _scratchMilestones.Count > 0 ? (_scratchMilestones.Count + msCols - 1) / msCols : 1;
            y += msRows * 74f + 26f;

            // Filtered stage-grouped task list
            y += 34f; // section head
            FillOverviewTasks(_scratchViewTasks);
            y += EstimateTaskGroupsHeight(_scratchViewTasks);
            y += 26f;

            // Compact recent activity feed
            int actCount = Math.Min(4, CountProjectActivity(_activeProjectId));
            y += 32f + Math.Max(1, actCount) * 56f + 24f;
        }
        else if (_activeView is "tasks" or "my-tasks")
        {
            y += wide ? 48f : 86f; // filter toolbar
            FillTasksViewItems(_scratchViewTasks);
            y += EstimateTaskGroupsHeight(_scratchViewTasks);
            y += 42f; // keyboard hint
        }
        else if (_activeView is "activity" or "inbox")
        {
            y += 48f; // filter bar
            FillActivityViewItems(_scratchActivities);
            string? lastDay = null;
            for (int i = 0; i < _scratchActivities.Count; i++)
            {
                if (!string.Equals(lastDay, _scratchActivities[i].Day, StringComparison.Ordinal))
                {
                    lastDay = _scratchActivities[i].Day;
                    y += 30f;
                }
                y += string.IsNullOrEmpty(_scratchActivities[i].Body) ? ActivityRowBaseH : ActivityRowBaseH + 34f;
            }
            if (_scratchActivities.Count == 0) y += 84f;
        }
        else // "projects"
        {
            y += 78f; // greeting
            y += 32f + _projects.Count * ProjectRowH + 28f; // projects table
            FillMyDueThisWeekTasks(_scratchViewTasks);
            y += 32f + Math.Max(1, _scratchViewTasks.Count) * TaskRowH + 24f;
        }

        return MathF.Ceiling(y + padY);
    }

    private float EstimateTaskGroupsHeight(List<ProjectBoardTask> tasks)
    {
        if (tasks.Count == 0) return 86f;
        float h = 0f;
        for (int s = 0; s < StageDisplayOrder.Count; s++)
        {
            string stage = StageDisplayOrder[s];
            int count = 0;
            for (int i = 0; i < tasks.Count; i++)
            {
                if (string.Equals(tasks[i].Stage, stage, StringComparison.Ordinal)) count++;
            }
            if (count == 0) continue;
            h += StageHeaderH + 4f;
            if (!_collapsedStages.Contains(stage))
            {
                h += count * TaskRowH + 12f;
            }
            else
            {
                h += 8f;
            }
        }
        return h;
    }

    private void PaintWorkspace(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureInitialized();

        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        if (w <= 20f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine, isDark);

        bool wide = w >= WideBreakpoint;
        float padX = w <= CompactBreakpoint ? 16f : 28f;
        float padTop = w <= CompactBreakpoint ? 16f : 24f;
        float contentW = MathF.Min(960f, MathF.Max(160f, w - padX * 2f));
        float leftX = bounds.Left + (w - contentW) * 0.5f;
        float y = bounds.Top + padTop;

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        // Fast path during 60Hz drag-to-reorder: replay cached static workspace DisplayList (1 op!) + PaintDragOverlay only!
        if (_dragActive && _dragTaskId is not null)
        {
            var dragKey = new DragWorkspaceCacheKey(
                (int)MathF.Round(w * 10f),
                (int)MathF.Round(bounds.Height * 10f),
                isDark,
                _activeView,
                _activeProjectId,
                _selectedMilestoneId,
                _personFilterId,
                _dragTaskId,
                _dragDropStage,
                _dragDropIndex);

            if (_cachedDragWorkspace is not null && _dragWorkspaceKey == dragKey)
            {
                dc.Save();
                dc.Translate(bounds.Left, bounds.Top);
                dc.DrawDisplayList(_cachedDragWorkspace);
                dc.Restore();
                PaintDragOverlay(dc, engine, tokens, isDark, bounds, leftX, contentW, paintFg);
                return;
            }

            _milestoneHits.Clear();
            _stageHeaderHits.Clear();
            _taskRowHits.Clear();
            _activityRowHits.Clear();
            _projectRowHits.Clear();
            _chipHits.Clear();
            _hasStatusPillRect = false;

            _dragCacheDc.Reset(4096);
            var localBounds = new Rect(0f, 0f, w, bounds.Height);
            float localLeftX = (w - contentW) * 0.5f;
            float localY = padTop;
            if (_activeView == "overview")
                localY = PaintOverviewView(_dragCacheDc, engine, tokens, isDark, localBounds, localLeftX, localY, contentW, wide, paintFg, paintSec, paintMuted);
            else if (_activeView is "tasks" or "my-tasks")
                localY = PaintTasksView(_dragCacheDc, engine, tokens, isDark, localBounds, localLeftX, localY, contentW, wide, paintFg, paintSec, paintMuted);
            else if (_activeView is "activity" or "inbox")
                localY = PaintActivityView(_dragCacheDc, engine, tokens, isDark, localBounds, localLeftX, localY, contentW, wide, paintFg, paintSec, paintMuted);
            else
                localY = PaintProjectsView(_dragCacheDc, engine, tokens, isDark, localBounds, localLeftX, localY, contentW, wide, paintFg, paintSec, paintMuted);

            _cachedDragWorkspace = _dragCacheDc.Finish();
            _dragWorkspaceKey = dragKey;

            dc.Save();
            dc.Translate(bounds.Left, bounds.Top);
            dc.DrawDisplayList(_cachedDragWorkspace);
            dc.Restore();
            PaintDragOverlay(dc, engine, tokens, isDark, bounds, leftX, contentW, paintFg);
            return;
        }

        _cachedDragWorkspace = null;

        _milestoneHits.Clear();
        _stageHeaderHits.Clear();
        _taskRowHits.Clear();
        _activityRowHits.Clear();
        _projectRowHits.Clear();
        _chipHits.Clear();
        _hasStatusPillRect = false;

        if (_activeView == "overview")
        {
            y = PaintOverviewView(dc, engine, tokens, isDark, bounds, leftX, y, contentW, wide, paintFg, paintSec, paintMuted);
        }
        else if (_activeView is "tasks" or "my-tasks")
        {
            y = PaintTasksView(dc, engine, tokens, isDark, bounds, leftX, y, contentW, wide, paintFg, paintSec, paintMuted);
        }
        else if (_activeView is "activity" or "inbox")
        {
            y = PaintActivityView(dc, engine, tokens, isDark, bounds, leftX, y, contentW, wide, paintFg, paintSec, paintMuted);
        }
        else
        {
            y = PaintProjectsView(dc, engine, tokens, isDark, bounds, leftX, y, contentW, wide, paintFg, paintSec, paintMuted);
        }

        // If actual rendered height differs materially from estimate, update measure once cleanly
        float actualH = (y - bounds.Top) + padTop;
        if (_lastMeasuredHeight > 0 && MathF.Abs(actualH - _lastMeasuredHeight) > 40f)
        {
            _lastMeasuredHeight = actualH;
        }
    }

    // ----------------------------------------------------------------- View 1: Project Overview

    private float PaintOverviewView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, bool wide,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        var proj = FindProject(_activeProjectId) ?? _projects[0];
        FillProjectTasks(proj.Id, _scratchProjectTasks);
        FillProjectMilestones(proj.Id, _scratchMilestones);
        var projTasks = _scratchProjectTasks;
        var projMilestones = _scratchMilestones;
        Color toneColor = ResolveToneColor(proj.Tone, isDark);

        // 1. Project Hero: Icon + Title
        PaintProjectMark(dc, x + 10f, y + 13f, 20f, toneColor, isDark);
        var titleLayout = GetText(engine, proj.Name, wide ? 21f : 18f, FontWeight.Medium, false, w - 34f, 1, true);
        titleLayout.Paint(dc, new Point(x + 28f, y), paintFg);
        y += titleLayout.Height + 6f;

        // Summary paragraph (max 2 lines)
        var sumLayout = GetText(engine, proj.Summary, 13.5f, FontWeight.Normal, false, MathF.Min(w, 640f), 3, false);
        sumLayout.Paint(dc, new Point(x, y), paintSec);
        y += sumLayout.Height + 14f;

        // Properties bar: Status pill, Lead avatar, Date range, Team avatars
        y = PaintProjectPropsRow(dc, engine, tokens, isDark, bounds, proj, x, y, w, wide, paintSec, paintMuted);
        y += 18f;

        // 2. 4 Animated Live Progress Stat Cards
        y = PaintOverviewStatsGrid(dc, engine, tokens, isDark, proj, projTasks, x, y, w, wide, paintFg, paintSec, paintMuted);
        y += 26f;

        // 3. Interactive Milestone Track
        int doneMs = 0;
        for (int i = 0; i < projMilestones.Count; i++)
        {
            if (ComputeMilestoneStats(projMilestones[i].Id).Complete) doneMs++;
        }
        string msMeta = projMilestones.Count > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0} of {1} done", doneMs, projMilestones.Count)
            : "";
        string? clearAction = _selectedMilestoneId is not null ? "Show all" : null;
        y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, "Milestones", msMeta, clearAction, "clear-milestone", paintFg, paintMuted);
        y = PaintMilestoneTrack(dc, engine, tokens, isDark, bounds, projMilestones, x, y, w, wide, paintFg, paintMuted);
        y += 26f;

        // 4. Collapsible Stage-Grouped Task List (filtered by selected milestone & person)
        FillOverviewTasks(_scratchViewTasks);
        var filteredTasks = _scratchViewTasks;
        int openFiltered = 0;
        for (int i = 0; i < filteredTasks.Count; i++)
        {
            if (!string.Equals(filteredTasks[i].Stage, "Done", StringComparison.Ordinal)) openFiltered++;
        }
        var activeMs = _selectedMilestoneId is not null ? FindMilestone(_selectedMilestoneId) : null;
        string taskHeading = activeMs is not null ? activeMs.Name : "All project tasks";
        if (_personFilterId is not null)
        {
            taskHeading += " \u00B7 " + PersonName(_personFilterId);
        }
        string taskMeta = IntStr(openFiltered) + " open";
        y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, taskHeading, taskMeta, "All tasks \u2192", "goto-tasks", paintFg, paintMuted);

        if (filteredTasks.Count == 0)
        {
            y = PaintEmptyBox(dc, engine, tokens, x, y, w, "No tasks match this filter yet.", paintMuted);
        }
        else
        {
            y = PaintStageGroupedTasks(dc, engine, tokens, isDark, bounds, filteredTasks, x, y, w, wide, showProject: false, showMilestone: activeMs is null, paintFg, paintSec, paintMuted);
        }
        y += 22f;

        // 5. Recent Activity Feed (latest 4 events in this project)
        var recent = _scratchActivities;
        recent.Clear();
        for (int i = 0; i < _activity.Count && recent.Count < 4; i++)
        {
            if (string.Equals(_activity[i].ProjectId, proj.Id, StringComparison.Ordinal))
            {
                recent.Add(_activity[i]);
            }
        }
        y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, "Recent activity", IntStr(recent.Count), "All activity \u2192", "goto-activity", paintFg, paintMuted);
        for (int i = 0; i < recent.Count; i++)
        {
            y = PaintActivityRow(dc, engine, tokens, isDark, bounds, recent[i], x, y, w, wide, showProject: false, compact: true, paintFg, paintSec, paintMuted);
        }

        return y;
    }

    private float PaintProjectPropsRow(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, ProjectBoardProject proj, float x, float y, float w, bool wide,
        Paint paintSec, Paint paintMuted)
    {
        float cx = x;
        float rowH = 26f;
        float cy = y + rowH * 0.5f;

        // Clickable Status Pill
        Color statusCol = ResolveStatusColor(proj.Status, tokens);
        Color statusBg = ArcColor.WithOpacity(statusCol, isDark ? 0.18 : 0.12);
        var stText = GetText(engine, proj.Status, 12f, FontWeight.Medium, false, 100f, 1, true);
        float pillW = 24f + stText.Width + 16f;
        var pillRect = new Rect(cx, y + 1f, pillW, 24f);
        dc.FillRoundRect(new RoundRect(pillRect, 999f), statusBg);
        dc.StrokeRoundRect(new RoundRect(pillRect, 999f), ArcColor.WithOpacity(statusCol, 0.30), s_borderStroke);
        dc.FillCircle(new Point(cx + 12f, cy), 3.5f, statusCol);
        stText.Paint(dc, new Point(cx + 21f, cy - stText.Height * 0.5f), new Paint(statusCol));
        // Tiny down chevron
        PaintChevron(dc, cx + pillW - 10f, cy + 0.5f, 0f, statusCol, 2.8f);

        _statusPillRect = new Rect(pillRect.X - bounds.Left, pillRect.Y - bounds.Top, pillRect.Width, pillRect.Height);
        _hasStatusPillRect = true;
        cx += pillW + 16f;

        // Lead avatar + name + "lead"
        PaintAvatarCircle(dc, engine, cx + 10f, cy, 10f, proj.LeadId, isDark);
        cx += 26f;
        var leadName = GetText(engine, PersonName(proj.LeadId), 12.5f, FontWeight.Normal, false, 130f, 1, true);
        leadName.Paint(dc, new Point(cx, cy - leadName.Height * 0.5f), paintSec);
        cx += leadName.Width + 5f;
        var leadTag = GetText(engine, "lead", 12f, FontWeight.Normal, false, 40f, 1, true);
        leadTag.Paint(dc, new Point(cx, cy - leadTag.Height * 0.5f), paintMuted);
        cx += leadTag.Width + 16f;

        // Date range
        string rangeStr = GetCachedShortDate(proj.StartDate) + " to " + GetCachedShortDate(proj.EndDate);
        var dateLayout = GetText(engine, rangeStr, 12.5f, FontWeight.Normal, true, 160f, 1, true);
        if (cx + dateLayout.Width > x + w)
        {
            y += rowH + 6f;
            cx = x;
            cy = y + rowH * 0.5f;
        }
        dateLayout.Paint(dc, new Point(cx, cy - dateLayout.Height * 0.5f), paintSec);
        cx += dateLayout.Width + 16f;

        // Team Avatar Stack (wide) — clicking any avatar toggles person filter!
        if (wide && proj.TeamIds.Count > 0 && cx + 90f <= x + w)
        {
            int shown = Math.Min(5, proj.TeamIds.Count);
            for (int i = 0; i < shown; i++)
            {
                string pid = proj.TeamIds[i];
                float ax = cx + i * 18f + 11f;
                bool activePerson = string.Equals(_personFilterId, pid, StringComparison.Ordinal);
                bool dimmed = _personFilterId is not null && !activePerson;
                dc.FillCircle(new Point(ax, cy), 12.5f, activePerson ? tokens.Accent : tokens.Background);
                PaintAvatarCircle(dc, engine, ax, cy, 10.5f, pid, isDark, dimmed ? 0.38f : 1f);
                _chipHits.Add(new ActionChipHit(
                    new Rect(ax - bounds.Left - 11f, cy - bounds.Top - 11f, 22f, 22f),
                    "person:" + pid));
            }
            if (proj.TeamIds.Count > shown)
            {
                float ox = cx + shown * 18f + 11f;
                dc.FillCircle(new Point(ox, cy), 11f, tokens.SurfaceMuted);
                dc.StrokeRoundRect(new RoundRect(new Rect(ox - 11f, cy - 11f, 22f, 22f), 11f), tokens.Border, s_borderStroke);
                var more = GetText(engine, "+" + (proj.TeamIds.Count - shown).ToString(CultureInfo.InvariantCulture), 10f, FontWeight.Medium, true, 24f, 1, true);
                more.Paint(dc, new Point(ox - more.Width * 0.5f, cy - more.Height * 0.5f), paintMuted);
            }
        }

        return y + rowH;
    }

    private float PaintOverviewStatsGrid(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        ProjectBoardProject proj, List<ProjectBoardTask> projTasks,
        float x, float y, float w, bool wide,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        int cols = ComputeStatsCols(w);
        int rows = (4 + cols - 1) / cols;
        float cellW = w / cols;
        float cellH = cols == 4 ? 104f : 92f;
        float totalH = rows * cellH;
        float cardPad = cellW < 172f ? 12f : 16f;
        float valFontSize = cellW < 172f ? 21f : 24f;

        var box = new Rect(x, y, w, totalH);
        dc.FillRoundRect(new RoundRect(box, 16f), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(box, 16f), tokens.Border, s_borderStroke);

        // Internal hairline dividers (batched into 1 FillRects command)
        int divCount = Math.Max(0, cols - 1) + Math.Max(0, rows - 1);
        if (divCount > 0)
        {
            Span<Rect> divs = stackalloc Rect[divCount];
            int di = 0;
            for (int c = 1; c < cols; c++)
            {
                divs[di++] = new Rect(x + c * cellW, y + 1f, 1f, totalH - 2f);
            }
            for (int r = 1; r < rows; r++)
            {
                divs[di++] = new Rect(x + 1f, y + r * cellH, w - 2f, 1f);
            }
            dc.FillRects(divs[..di], tokens.BorderSubtle);
        }

        int inProgressOrReview = 0;
        int overdue = 0;
        for (int i = 0; i < projTasks.Count; i++)
        {
            var t = projTasks[i];
            if (string.Equals(t.Stage, "In progress", StringComparison.Ordinal) || string.Equals(t.Stage, "Review", StringComparison.Ordinal))
                inProgressOrReview++;
            if (IsOverdue(t)) overdue++;
        }

        Color ringColor = ResolveStatusColor(proj.Status, tokens);

        // Card 0: Complete % + Animated Circular Progress Ring + Progress Bar
        {
            float bx = x;
            float by = y;
            float cx = bx + cardPad;
            float cy = by + 14f;
            float innerW = MathF.Max(48f, cellW - cardPad * 2f);

            var lbl = GetText(engine, "Complete", 12f, FontWeight.Normal, false, innerW, 1, true);
            lbl.Paint(dc, new Point(cx, cy), paintMuted);

            float ringR = cellW < 172f ? 13f : 16f;
            string pctStr = PctStr((int)Math.Round(_statCompletePct));
            var val = GetText(engine, pctStr, valFontSize, FontWeight.Medium, true, MathF.Max(36f, innerW - ringR * 2f - 8f), 1, true);
            val.Paint(dc, new Point(cx, cy + 20f), paintFg);

            // Animated circular progress ring on the right side of card 0
            var ringCenter = new Point(bx + cellW - cardPad - ringR, by + 36f);
            Color trackColor = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.14 : 0.09);
            dc.StrokeRoundRect(new RoundRect(new Rect(ringCenter.X - ringR, ringCenter.Y - ringR, ringR * 2f, ringR * 2f), ringR), trackColor, s_ringStroke);
            double clampedShare = Math.Clamp(_statCompleteShare, 0.0, 1.0);
            if (clampedShare > 0.004)
            {
                var arcPath = ArcPath(ringCenter, ringR, -MathF.PI * 0.5f, (float)(clampedShare * Math.PI * 2.0));
                dc.StrokePath(arcPath, ringColor, s_ringStroke);
            }

            // Bottom horizontal progress bar
            float barY = by + cellH - 18f;
            var barTrack = new Rect(cx, barY, innerW, 4f);
            dc.FillRoundRect(new RoundRect(barTrack, 2f), trackColor);
            float fillW = MathF.Max(0f, (float)clampedShare * innerW);
            if (fillW > 1f)
            {
                dc.FillRoundRect(new RoundRect(new Rect(cx, barY, fillW, 4f), 2f), ringColor);
            }
        }

        // Card 1: Open tasks
        {
            float bx = x + (1 % cols) * cellW;
            float by = y + (1 / cols) * cellH;
            float cx = bx + cardPad;
            float innerW = MathF.Max(48f, cellW - cardPad * 2f);
            GetText(engine, "Open tasks", 12f, FontWeight.Normal, false, innerW, 1, true).Paint(dc, new Point(cx, by + 14f), paintMuted);
            string openStr = IntStr((int)Math.Round(_statOpenCount));
            GetText(engine, openStr, valFontSize, FontWeight.Medium, true, innerW, 1, true).Paint(dc, new Point(cx, by + 34f), paintFg);
            string note = IntStr(inProgressOrReview) + " in progress or review";
            GetText(engine, note, 11.5f, FontWeight.Normal, true, innerW, 1, true).Paint(dc, new Point(cx, by + cellH - 24f), paintMuted);
        }

        // Card 2: Due this week
        {
            float bx = x + (2 % cols) * cellW;
            float by = y + (2 / cols) * cellH;
            float cx = bx + cardPad;
            float innerW = MathF.Max(48f, cellW - cardPad * 2f);
            GetText(engine, "Due this week", 12f, FontWeight.Normal, false, innerW, 1, true).Paint(dc, new Point(cx, by + 14f), paintMuted);
            string dueStr = IntStr((int)Math.Round(_statDueWeek));
            GetText(engine, dueStr, valFontSize, FontWeight.Medium, true, innerW, 1, true).Paint(dc, new Point(cx, by + 34f), paintFg);
            string note = overdue > 0
                ? IntStr(overdue) + " overdue"
                : "Nothing overdue";
            var notePaint = overdue > 0 ? new Paint(tokens.Danger) : paintMuted;
            GetText(engine, note, 11.5f, FontWeight.Normal, true, innerW, 1, true).Paint(dc, new Point(cx, by + cellH - 24f), notePaint);
        }

        // Card 3: Until launch
        {
            float bx = x + (3 % cols) * cellW;
            float by = y + (3 / cols) * cellH;
            float cx = bx + cardPad;
            float innerW = MathF.Max(48f, cellW - cardPad * 2f);
            GetText(engine, "Until launch", 12f, FontWeight.Normal, false, innerW, 1, true).Paint(dc, new Point(cx, by + 14f), paintMuted);
            string daysStr = IntStr((int)Math.Round(_statDaysLeft));
            var daysVal = GetText(engine, daysStr, valFontSize, FontWeight.Medium, true, MathF.Max(36f, innerW - 36f), 1, true);
            daysVal.Paint(dc, new Point(cx, by + 34f), paintFg);
            var unit = GetText(engine, "days", 13f, FontWeight.Normal, false, 44f, 1, true);
            unit.Paint(dc, new Point(cx + daysVal.Width + 6f, by + 34f + daysVal.Height - unit.Height - 2f), paintSec);
            string targetDate = GetCachedShortWeekday(proj.EndDate) + ", " + GetCachedShortDate(proj.EndDate);
            GetText(engine, targetDate, 11.5f, FontWeight.Normal, true, innerW, 1, true).Paint(dc, new Point(cx, by + cellH - 24f), paintMuted);
        }

        return y + totalH;
    }

    private float PaintMilestoneTrack(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, List<ProjectBoardMilestone> milestones, float x, float y, float w, bool wide,
        Paint paintFg, Paint paintMuted)
    {
        if (milestones.Count == 0)
        {
            return PaintEmptyBox(dc, engine, tokens, x, y, w, "No milestones yet. Group tasks into milestones to track dates.", paintMuted);
        }

        int cols = ComputeMilestoneCols(w, milestones.Count);
        const float gap = 6f;
        float cardW = (w - gap * (cols - 1)) / cols;
        const float cardH = 68f;

        Color trackBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.09);
        Color activeBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.09 : 0.065);
        Color hoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);

        int rowCount = (milestones.Count + cols - 1) / cols;
        for (int i = 0; i < milestones.Count; i++)
        {
            var ms = milestones[i];
            int row = i / cols;
            int col = i % cols;
            float cx = x + col * (cardW + gap);
            float cy = y + row * (cardH + gap);
            var cardRect = new Rect(cx, cy, cardW, cardH);

            var stats = ComputeMilestoneStats(ms.Id);
            double fillShare = Math.Clamp(_milestoneShareCur.GetValueOrDefault(ms.Id, stats.Share), 0.0, 1.0);
            double selMix = Math.Clamp(_milestoneSelCur.GetValueOrDefault(ms.Id, 0.0), 0.0, 1.0);
            bool isHovered = _hoveredHitKind == HitKind.Milestone && string.Equals(_hoveredHitId, ms.Id, StringComparison.Ordinal);

            // Card background (smooth spring selection highlight)
            if (selMix > 0.01)
            {
                dc.FillRoundRect(new RoundRect(cardRect, 10f), ArcColor.WithOpacity(activeBg, selMix));
                dc.StrokeRoundRect(new RoundRect(cardRect, 10f), ArcColor.WithOpacity(tokens.Accent, 0.35 * selMix), s_borderStroke);
            }
            else if (isHovered)
            {
                dc.FillRoundRect(new RoundRect(cardRect, 10f), hoverBg);
            }
            else
            {
                dc.StrokeRoundRect(new RoundRect(cardRect, 10f), ArcColor.WithOpacity(tokens.BorderSubtle, 0.65), s_borderStroke);
            }

            // Proportional spring progress bar at top of milestone card
            float barX = cx + 11f;
            float barY = cy + 11f;
            float barW = MathF.Max(20f, cardW - 22f);
            dc.FillRoundRect(new RoundRect(new Rect(barX, barY, barW, 3.5f), 2f), trackBg);
            float fillW = (float)fillShare * barW;
            if (fillW > 1f)
            {
                Color barCol = stats.Complete ? tokens.Success : tokens.Accent;
                dc.FillRoundRect(new RoundRect(new Rect(barX, barY, fillW, 3.5f), 2f), barCol);
            }

            // Milestone name
            var nameLayout = GetText(engine, ms.Name, 12.5f, FontWeight.Medium, false, barW, 1, true);
            nameLayout.Paint(dc, new Point(barX, cy + 23f), paintFg);

            // Due date + fraction / completion
            string rightMeta = stats.Complete
                ? "Done"
                : string.Concat(IntStr(stats.Done), "/", IntStr(stats.Total));
            string metaStr = GetCachedShortDate(ms.Date) + " \u00B7 " + rightMeta;
            var metaLayout = GetText(engine, metaStr, 11.5f, FontWeight.Normal, true, barW, 1, true);
            metaLayout.Paint(dc, new Point(barX, cy + 43f), stats.Complete ? new Paint(tokens.Success) : paintMuted);

            _milestoneHits.Add(new MilestoneHit(
                new Rect(cardRect.X - bounds.Left, cardRect.Y - bounds.Top, cardRect.Width, cardRect.Height),
                ms.Id));
        }

        return y + rowCount * cardH + Math.Max(0, rowCount - 1) * gap;
    }

    // ----------------------------------------------------------------- View 2: Tasks View

    private float PaintTasksView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, bool wide,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool isMyTasks = _activeView == "my-tasks";
        FillTasksViewItems(_scratchViewTasks);
        var tasks = _scratchViewTasks;
        int openCount = 0;
        for (int i = 0; i < tasks.Count; i++)
        {
            if (!string.Equals(tasks[i].Stage, "Done", StringComparison.Ordinal)) openCount++;
        }

        // Interactive Canvas Filter Toolbar
        float cx = x;
        float rowH = 30f;

        // Scope filter pills
        string[] scopes = isMyTasks ? s_myTaskScopes : s_projTaskScopes;
        string[] scopeLabels = isMyTasks ? s_myTaskScopeLabels : s_projTaskScopeLabels;
        for (int i = 0; i < scopes.Length; i++)
        {
            bool active = string.Equals(_taskScope, scopes[i], StringComparison.Ordinal);
            cx = PaintFilterChip(dc, engine, tokens, bounds, cx, y, scopeLabels[i], active, "scope:" + scopes[i], paintFg, paintSec) + 6f;
        }

        // Team person avatar filter toggles (project Tasks view)
        if (!isMyTasks)
        {
            var proj = FindProject(_activeProjectId);
            if (proj is not null && proj.TeamIds.Count > 0)
            {
                if (cx + proj.TeamIds.Count * 28f > x + w - 90f)
                {
                    y += rowH + 8f;
                    cx = x;
                }
                else
                {
                    cx += 10f;
                }

                float cy = y + 14f;
                for (int i = 0; i < proj.TeamIds.Count; i++)
                {
                    string pid = proj.TeamIds[i];
                    float ax = cx + 13f;
                    bool pressed = string.Equals(_personFilterId, pid, StringComparison.Ordinal);
                    bool dimmed = _personFilterId is not null && !pressed;
                    if (pressed)
                    {
                        dc.FillCircle(new Point(ax, cy), 13.5f, ArcColor.WithOpacity(tokens.Accent, 0.20));
                        dc.StrokeRoundRect(new RoundRect(new Rect(ax - 13.5f, cy - 13.5f, 27f, 27f), 13.5f), tokens.Accent, s_borderStroke);
                    }
                    PaintAvatarCircle(dc, engine, ax, cy, 10.5f, pid, isDark, dimmed ? 0.35f : 1f);
                    _chipHits.Add(new ActionChipHit(
                        new Rect(ax - bounds.Left - 13f, cy - bounds.Top - 13f, 26f, 26f),
                        "person:" + pid));
                    cx += 28f;
                }
            }
        }

        // Right-aligned open count + Clear filters chip
        bool hasFilters = _taskScope != "all" || (!isMyTasks && (_selectedMilestoneId is not null || _personFilterId is not null));
        string countStr = openCount.ToString(CultureInfo.InvariantCulture) + " open";
        var countLayout = GetText(engine, countStr, 12f, FontWeight.Normal, true, 80f, 1, true);
        float rightEdge = x + w;
        if (hasFilters)
        {
            var clrText = GetText(engine, "Clear", 12f, FontWeight.Medium, false, 60f, 1, true);
            float clrW = clrText.Width + 16f;
            var clrRect = new Rect(rightEdge - clrW, y + 2f, clrW, 24f);
            dc.FillRoundRect(new RoundRect(clrRect, 7f), ArcColor.WithOpacity(tokens.Foreground, 0.05));
            clrText.Paint(dc, new Point(clrRect.X + 8f, clrRect.Y + (24f - clrText.Height) * 0.5f), paintSec);
            _chipHits.Add(new ActionChipHit(
                new Rect(clrRect.X - bounds.Left, clrRect.Y - bounds.Top, clrRect.Width, clrRect.Height),
                "clear-filters"));
            rightEdge -= clrW + 10f;
        }
        countLayout.Paint(dc, new Point(rightEdge - countLayout.Width, y + 14f - countLayout.Height * 0.5f), paintMuted);

        y += rowH + 14f;

        if (tasks.Count == 0)
        {
            y = PaintEmptyBox(dc, engine, tokens, x, y, w, "No tasks match these filters.", paintMuted);
        }
        else
        {
            y = PaintStageGroupedTasks(dc, engine, tokens, isDark, bounds, tasks, x, y, w, wide, showProject: isMyTasks, showMilestone: !isMyTasks && _selectedMilestoneId is null, paintFg, paintSec, paintMuted);
        }

        y += 14f;
        var hint = GetText(engine, "Drag the handle or press Alt+Up/Down to reorder. Press X to complete the focused task.", 11.5f, FontWeight.Normal, false, w, 2, false);
        hint.Paint(dc, new Point(x, y), paintMuted);
        return y + hint.Height + 8f;
    }

    // ----------------------------------------------------------------- View 3: Activity / Inbox View

    private float PaintActivityView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, bool wide,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool isInbox = _activeView == "inbox";
        FillActivityViewItems(_scratchActivities);
        var items = _scratchActivities;

        if (!isInbox)
        {
            float cx = x;
            string[] filters = s_activityFilters;
            string[] labels = s_activityFilterLabels;
            for (int i = 0; i < filters.Length; i++)
            {
                bool active = string.Equals(_activityFilter, filters[i], StringComparison.Ordinal);
                cx = PaintFilterChip(dc, engine, tokens, bounds, cx, y, labels[i], active, "act:" + filters[i], paintFg, paintSec) + 6f;
            }
            string evStr = items.Count.ToString(CultureInfo.InvariantCulture) + (items.Count == 1 ? " event" : " events");
            var evLayout = GetText(engine, evStr, 12f, FontWeight.Normal, true, 90f, 1, true);
            evLayout.Paint(dc, new Point(x + w - evLayout.Width, y + 14f - evLayout.Height * 0.5f), paintMuted);
            y += 42f;
        }
        else
        {
            int unread = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].Read) unread++;
            }
            string meta = unread > 0 ? unread.ToString(CultureInfo.InvariantCulture) + " unread" : "All caught up";
            y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, "Inbox", meta, unread > 0 ? "Mark all read" : null, "mark-all-read", paintFg, paintMuted);
        }

        if (items.Count == 0)
        {
            return PaintEmptyBox(dc, engine, tokens, x, y, w, isInbox ? "You're all caught up." : "No activity of this kind yet.", paintMuted);
        }

        string? currentDay = null;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!string.Equals(currentDay, item.Day, StringComparison.Ordinal))
            {
                if (currentDay is not null) y += 14f;
                currentDay = item.Day;
                var dayHead = GetText(engine, FormatDayHeading(currentDay), 12f, FontWeight.Medium, false, w, 1, true);
                dayHead.Paint(dc, new Point(x, y), paintMuted);
                y += dayHead.Height + 6f;
            }

            y = PaintActivityRow(dc, engine, tokens, isDark, bounds, item, x, y, w, wide, showProject: isInbox, compact: false, paintFg, paintSec, paintMuted);
        }

        return y;
    }

    // ----------------------------------------------------------------- View 4: Projects Portfolio View

    private float PaintProjectsView(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float y, float w, bool wide,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        FillMyDueThisWeekTasks(_scratchViewTasks);
        var dueTasks = _scratchViewTasks;
        bool anyOverdue = false;
        for (int i = 0; i < dueTasks.Count; i++)
        {
            if (IsOverdue(dueTasks[i])) { anyOverdue = true; break; }
        }

        var greeting = GetText(engine, "Good morning, Emma", 21f, FontWeight.Medium, false, w, 1, true);
        greeting.Paint(dc, new Point(x, y), paintFg);
        y += greeting.Height + 6f;

        string summary = dueTasks.Count > 0
            ? string.Format(
                CultureInfo.InvariantCulture,
                "You have {0} {1} due by Sunday{2}.",
                dueTasks.Count,
                dueTasks.Count == 1 ? "task" : "tasks",
                anyOverdue ? ", and some are overdue" : "")
            : "Nothing of yours is due this week.";
        var sumLayout = GetText(engine, summary, 13.5f, FontWeight.Normal, false, w, 2, false);
        sumLayout.Paint(dc, new Point(x, y), paintSec);
        y += sumLayout.Height + 24f;

        // Projects Directory Table
        y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, "Projects", _projects.Count.ToString(CultureInfo.InvariantCulture) + " active", null, null, paintFg, paintMuted);

        Color hoverBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);
        Color trackBg = ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.12 : 0.09);

        for (int i = 0; i < _projects.Count; i++)
        {
            var proj = _projects[i];
            if (i > 0)
            {
                dc.FillRect(new Rect(x, y, w, 1f), tokens.BorderSubtle);
            }
            var rowRect = new Rect(x - 8f, y + 1f, w + 16f, ProjectRowH - 2f);
            bool hovered = _hoveredHitKind == HitKind.ProjectRow && string.Equals(_hoveredHitId, proj.Id, StringComparison.Ordinal);
            if (hovered)
            {
                dc.FillRoundRect(new RoundRect(rowRect, 10f), hoverBg);
            }

            float cy = y + ProjectRowH * 0.5f;
            Color toneColor = ResolveToneColor(proj.Tone, isDark);
            PaintProjectMark(dc, x + 9f, cy, 18f, toneColor, isDark);

            float nameMaxW = wide ? w * 0.27f : w - 120f;
            var nameLayout = GetText(engine, proj.Name, 13.5f, FontWeight.Medium, false, nameMaxW, 1, true);
            nameLayout.Paint(dc, new Point(x + 26f, cy - nameLayout.Height * 0.5f), paintFg);

            if (wide)
            {
                // Lead column
                float leadX = x + w * 0.30f;
                PaintAvatarCircle(dc, engine, leadX + 10f, cy, 10f, proj.LeadId, isDark);
                var leadLbl = GetText(engine, PersonName(proj.LeadId), 12.5f, FontWeight.Normal, false, w * 0.18f - 26f, 1, true);
                leadLbl.Paint(dc, new Point(leadX + 26f, cy - leadLbl.Height * 0.5f), paintSec);

                // Progress bar + %
                float progX = x + w * 0.50f;
                float progBarW = 84f;
                double share = Math.Clamp(_projectProgressCur.GetValueOrDefault(proj.Id, ComputeProjectShare(proj.Id)), 0.0, 1.0);
                dc.FillRoundRect(new RoundRect(new Rect(progX, cy - 2f, progBarW, 4f), 2f), trackBg);
                if (share > 0.01)
                {
                    Color fillCol = ResolveStatusColor(proj.Status, tokens);
                    dc.FillRoundRect(new RoundRect(new Rect(progX, cy - 2f, (float)share * progBarW, 4f), 2f), fillCol);
                }
                string pctStr = PctStr((int)Math.Round(share * 100.0));
                var pctLbl = GetText(engine, pctStr, 12f, FontWeight.Normal, true, 36f, 1, true);
                pctLbl.Paint(dc, new Point(progX + progBarW + 10f, cy - pctLbl.Height * 0.5f), paintSec);

                // Status badge
                float stX = x + w * 0.67f;
                PaintStatusBadgeInline(dc, engine, tokens, isDark, proj.Status, stX, cy);

                // Next milestone
                float nextX = x + w * 0.81f;
                var nextMs = FindNextOpenMilestone(proj.Id);
                string nextText = nextMs is not null
                    ? nextMs.Name + " \u00B7 " + GetCachedShortDate(nextMs.Date)
                    : "All milestones done";
                var nextLbl = GetText(engine, nextText, 12f, FontWeight.Normal, true, MathF.Max(40f, x + w - nextX), 1, true);
                nextLbl.Paint(dc, new Point(nextX, cy - nextLbl.Height * 0.5f), paintMuted);
            }
            else
            {
                PaintStatusBadgeInline(dc, engine, tokens, isDark, proj.Status, x + w - 84f, cy);
            }

            _projectRowHits.Add(new ProjectRowHit(
                new Rect(rowRect.X - bounds.Left, rowRect.Y - bounds.Top, rowRect.Width, rowRect.Height),
                proj.Id));

            y += ProjectRowH;
        }

        y += 26f;

        // Due this week section
        string dueMeta = dueTasks.Count.ToString(CultureInfo.InvariantCulture) + (dueTasks.Count == 1 ? " task" : " tasks");
        y = PaintSectionHead(dc, engine, tokens, bounds, x, y, w, "Due this week", dueMeta, "My tasks \u2192", "goto-my-tasks", paintFg, paintMuted);
        if (dueTasks.Count == 0)
        {
            y = PaintEmptyBox(dc, engine, tokens, x, y, w, "Nothing due this week.", paintMuted);
        }
        else
        {
            for (int i = 0; i < dueTasks.Count; i++)
            {
                y = PaintTaskRow(dc, engine, tokens, isDark, bounds, dueTasks[i], x, y, w, wide, showProject: true, showMilestone: false, allowDrag: false, paintFg, paintSec, paintMuted);
            }
        }

        return y;
    }

    // ----------------------------------------------------------------- Shared Stage-Grouped Task List Painting

    private float PaintStageGroupedTasks(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, List<ProjectBoardTask> tasks, float x, float y, float w, bool wide,
        bool showProject, bool showMilestone,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        for (int s = 0; s < StageDisplayOrder.Count; s++)
        {
            string stage = StageDisplayOrder[s];
            var stageTasks = _scratchStageTasks;
            stageTasks.Clear();
            for (int i = 0; i < tasks.Count; i++)
            {
                if (string.Equals(tasks[i].Stage, stage, StringComparison.Ordinal))
                {
                    stageTasks.Add(tasks[i]);
                }
            }
            if (stageTasks.Count == 0) continue;

            bool collapsed = _collapsedStages.Contains(stage);
            double openAnim = Math.Clamp(_stageOpenCur.GetValueOrDefault(stage, collapsed ? 0.0 : 1.0), 0.0, 1.0);

            // Collapsible Stage Header
            var hdrRect = new Rect(x - 6f, y, w + 12f, StageHeaderH);
            bool hdrHover = _hoveredHitKind == HitKind.StageHeader && string.Equals(_hoveredHitId, stage, StringComparison.Ordinal);
            if (hdrHover)
            {
                dc.FillRoundRect(new RoundRect(hdrRect, 7f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.05 : 0.04));
            }

            float hcy = y + StageHeaderH * 0.5f;
            // Rotating chevron: 0 rad (pointing right) -> PI/2 rad (pointing down)
            PaintChevronRight(dc, x + 5f, hcy, (float)(openAnim * Math.PI * 0.5), tokens.TextMuted);
            PaintStageGlyph(dc, tokens, isDark, stage, x + 22f, hcy, 14f);
            var stLbl = GetText(engine, stage, 12.5f, FontWeight.Medium, false, 140f, 1, true);
            stLbl.Paint(dc, new Point(x + 35f, hcy - stLbl.Height * 0.5f), paintSec);

            var cntLbl = GetText(engine, IntStr(stageTasks.Count), 12f, FontWeight.Normal, true, 40f, 1, true);
            cntLbl.Paint(dc, new Point(x + 41f + stLbl.Width, hcy - cntLbl.Height * 0.5f), paintMuted);

            _stageHeaderHits.Add(new StageHeaderHit(
                new Rect(hdrRect.X - bounds.Left, hdrRect.Y - bounds.Top, hdrRect.Width, hdrRect.Height),
                stage));

            y += StageHeaderH + 2f;

            if (!collapsed)
            {
                for (int i = 0; i < stageTasks.Count; i++)
                {
                    y = PaintTaskRow(dc, engine, tokens, isDark, bounds, stageTasks[i], x, y, w, wide, showProject, showMilestone, allowDrag: true, paintFg, paintSec, paintMuted);
                }
                y += 12f;
            }
            else
            {
                y += 6f;
            }
        }

        return y;
    }

    private float PaintTaskRow(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, ProjectBoardTask task, float x, float y, float w, bool wide,
        bool showProject, bool showMilestone, bool allowDrag,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool isSelected = string.Equals(_selectedTaskId, task.Id, StringComparison.Ordinal);
        bool isHovered = (_hoveredHitKind is HitKind.Task or HitKind.StageBtn or HitKind.Grip)
            && string.Equals(_hoveredHitId, task.Id, StringComparison.Ordinal);
        bool isFocused = _surfaceFocused && string.Equals(_focusedTaskId, task.Id, StringComparison.Ordinal);
        bool isDraggingThis = _dragActive && string.Equals(_dragTaskId, task.Id, StringComparison.Ordinal);
        bool isDone = string.Equals(task.Stage, "Done", StringComparison.Ordinal);

        var rowRect = new Rect(x - 8f, y, w + 16f, TaskRowH);
        if (isDraggingThis)
        {
            dc.FillRoundRect(new RoundRect(rowRect, 8f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.04 : 0.03));
        }
        else if (isSelected)
        {
            dc.FillRoundRect(new RoundRect(rowRect, 8f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.09 : 0.065));
        }
        else if (isHovered || isFocused)
        {
            dc.FillRoundRect(new RoundRect(rowRect, 8f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.055 : 0.04));
        }

        if (isFocused && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(rowRect.X + 1f, rowRect.Y + 1f, rowRect.Width - 2f, rowRect.Height - 2f), 7f), tokens.FocusRing, s_focusStroke);
        }

        float cy = y + TaskRowH * 0.5f;
        float rowOpacity = isDraggingThis ? 0.35f : 1f;

        // 1. Grip handle (6-dot drag icon on left)
        float gripX = x - 6f;
        float gripW = allowDrag ? 18f : 0f;
        if (allowDrag)
        {
            float gripAlpha = (isHovered || isSelected || isDraggingThis) ? 0.72f : 0.24f;
            PaintGripDots(dc, gripX + 9f, cy, ArcColor.WithOpacity(tokens.TextMuted, gripAlpha));
        }

        // 2. Clickable Stage Icon button
        float stageBtnX = x + (allowDrag ? 12f : 0f);
        float stageBtnW = 28f;
        PaintStageGlyph(dc, tokens, isDark, task.Stage, stageBtnX + 14f, cy, 15f, rowOpacity);

        // 3. Right-side metadata columns (laid out right-to-left so title always gets maximum room!)
        float rightCursor = x + w;

        // Assignee OKLCH Avatar (22px)
        float avCenterX = rightCursor - 11f;
        PaintAvatarCircle(dc, engine, avCenterX, cy, 10.5f, task.AssigneeId, isDark, rowOpacity);
        rightCursor -= 30f;

        // Due date (48px tabular)
        bool overdue = IsOverdue(task);
        var dueLbl = GetText(engine, GetCachedShortDate(task.DueDate), 12f, FontWeight.Normal, true, 54f, 1, true);
        Color dueColor = overdue ? tokens.Danger : tokens.TextMuted;
        dueLbl.Paint(dc, new Point(rightCursor - dueLbl.Width, cy - dueLbl.Height * 0.5f), new Paint(ArcColor.WithOpacity(dueColor, rowOpacity)));
        rightCursor -= 56f;

        // Priority 3-bar icon + comment count (wide)
        if (wide)
        {
            PaintPriorityBars(dc, tokens, task.Priority, rightCursor - 14f, cy, rowOpacity);
            rightCursor -= 24f;

            int comments = CountComments(task.Id);
            if (comments > 0)
            {
                var cLbl = GetText(engine, IntStr(comments), 11.5f, FontWeight.Normal, true, 24f, 1, true);
                cLbl.Paint(dc, new Point(rightCursor - cLbl.Width, cy - cLbl.Height * 0.5f), new Paint(ArcColor.WithOpacity(tokens.TextMuted, rowOpacity)));
                // Tiny comment bubble glyph
                PaintCommentGlyph(dc, rightCursor - cLbl.Width - 11f, cy, ArcColor.WithOpacity(tokens.TextMuted, rowOpacity));
                rightCursor -= cLbl.Width + 24f;
            }
        }

        // Tag pill (project or milestone, wide)
        if (wide && (showProject || showMilestone))
        {
            string? tagText = null;
            Color tagDot = tokens.TextMuted;
            if (showProject)
            {
                var p = FindProject(task.ProjectId);
                if (p is not null) { tagText = p.Name; tagDot = ResolveToneColor(p.Tone, isDark); }
            }
            else if (showMilestone && task.MilestoneId is not null)
            {
                tagText = FindMilestone(task.MilestoneId)?.Name;
            }

            if (!string.IsNullOrEmpty(tagText))
            {
                var tagLbl = GetText(engine, tagText, 11.5f, FontWeight.Normal, false, 136f, 1, true);
                float tagW = tagLbl.Width + (showProject ? 22f : 14f);
                if (rightCursor - tagW > stageBtnX + stageBtnW + 170f)
                {
                    var pillR = new Rect(rightCursor - tagW, cy - 10f, tagW, 20f);
                    dc.FillRoundRect(new RoundRect(pillR, 999f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045));
                    float tx = pillR.X + 7f;
                    if (showProject)
                    {
                        dc.FillCircle(new Point(tx + 3f, cy), 3f, ArcColor.WithOpacity(tagDot, rowOpacity));
                        tx += 10f;
                    }
                    tagLbl.Paint(dc, new Point(tx, cy - tagLbl.Height * 0.5f), new Paint(ArcColor.WithOpacity(tokens.TextSecondary, rowOpacity)));
                    rightCursor -= tagW + 10f;
                }
            }
        }

        // 4. Left-side Task ID (wide) + Task Title
        float textX = stageBtnX + stageBtnW + 4f;
        if (wide)
        {
            var idLbl = GetText(engine, task.Id, 12f, FontWeight.Normal, true, 64f, 1, true);
            idLbl.Paint(dc, new Point(textX, cy - idLbl.Height * 0.5f), new Paint(ArcColor.WithOpacity(tokens.TextMuted, rowOpacity)));
            textX += 68f;
        }

        float titleAvailW = MathF.Max(48f, rightCursor - textX - 8f);
        var titleLbl = GetText(engine, task.Title, 13f, FontWeight.Normal, false, titleAvailW, 1, true);
        Color titleColor = isDone ? tokens.TextMuted : tokens.Foreground;
        float titleY = cy - titleLbl.Height * 0.5f;
        titleLbl.Paint(dc, new Point(textX, titleY), new Paint(ArcColor.WithOpacity(titleColor, rowOpacity)));
        if (isDone)
        {
            float strikeW = MathF.Min(titleAvailW, titleLbl.Width);
            dc.FillRect(new Rect(textX, cy + 0.5f, strikeW, 1f), ArcColor.WithOpacity(tokens.TextMuted, 0.65 * rowOpacity));
        }

        _taskRowHits.Add(new TaskRowHit(
            new Rect(rowRect.X - bounds.Left, rowRect.Y - bounds.Top, rowRect.Width, rowRect.Height),
            new Rect(gripX - bounds.Left, y - bounds.Top, gripW, TaskRowH),
            new Rect(stageBtnX - bounds.Left, y - bounds.Top, stageBtnW, TaskRowH),
            task.Id,
            task.Stage));

        return y + TaskRowH;
    }

    private float PaintActivityRow(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, ProjectBoardActivity item, float x, float y, float w, bool wide,
        bool showProject, bool compact,
        Paint paintFg, Paint paintSec, Paint paintMuted)
    {
        bool unread = item.ForMe && !item.Read;
        bool clickable = item.TaskId is not null;
        bool hovered = clickable && _hoveredHitKind == HitKind.ActivityRow && string.Equals(_hoveredHitId, item.Id, StringComparison.Ordinal);

        string who = string.Equals(item.ActorId, CurrentUserId, StringComparison.Ordinal) ? "You" : PersonName(item.ActorId);
        string targetText = item.TaskId is not null ? (FindTask(item.TaskId)?.Title ?? item.TaskId) : (item.Target ?? "");
        string sentence = string.IsNullOrEmpty(item.Detail)
            ? string.Concat(who, " ", item.Verb, " ", targetText)
            : string.Concat(who, " ", item.Verb, " ", targetText, " ", item.Detail);

        float textX = x + 32f;
        float timeReserve = 52f;
        float textW = MathF.Max(80f, w - 32f - timeReserve);
        var sentLayout = GetText(engine, sentence, 12.5f, unread ? FontWeight.Medium : FontWeight.Normal, false, textW, compact ? 1 : 2, compact);

        TextLayout? bodyLayout = null;
        if (!string.IsNullOrEmpty(item.Body))
        {
            bodyLayout = GetText(engine, item.Body, 12f, FontWeight.Normal, false, MathF.Max(60f, textW - 20f), compact ? 1 : 2, compact);
        }

        float rowH = 16f + sentLayout.Height + (bodyLayout is not null ? bodyLayout.Height + 18f : 0f);
        var rowRect = new Rect(x - 8f, y, w + 16f, rowH);
        if (hovered)
        {
            dc.FillRoundRect(new RoundRect(rowRect, 9f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.055 : 0.04));
        }

        // Actor avatar
        PaintAvatarCircle(dc, engine, x + 11f, y + 17f, 10.5f, item.ActorId, isDark);

        // Unread indicator dot
        if (unread)
        {
            dc.FillCircle(new Point(x - 3f, y + 17f), 3f, tokens.Accent);
        }

        // Sentence
        sentLayout.Paint(dc, new Point(textX, y + 8f), unread ? paintFg : paintSec);

        // Optional comment body bubble
        if (bodyLayout is not null)
        {
            float by = y + 8f + sentLayout.Height + 5f;
            var bubble = new Rect(textX, by, MathF.Min(textW, bodyLayout.Width + 20f), bodyLayout.Height + 12f);
            dc.FillRoundRect(new RoundRect(bubble, 8f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.04));
            bodyLayout.Paint(dc, new Point(textX + 10f, by + 6f), paintSec);
        }

        // Right timestamp + optional project tag (wide inbox)
        var timeLbl = GetText(engine, item.Time, 11.5f, unread ? FontWeight.Medium : FontWeight.Normal, true, 54f, 1, true);
        float rightEdge = x + w;
        timeLbl.Paint(dc, new Point(rightEdge - timeLbl.Width, y + 9f), unread ? new Paint(tokens.Accent) : paintMuted);
        if (showProject && wide)
        {
            var p = FindProject(item.ProjectId);
            if (p is not null)
            {
                var pLbl = GetText(engine, p.Name, 11f, FontWeight.Normal, false, 110f, 1, true);
                float pillW = pLbl.Width + 18f;
                float pillX = rightEdge - timeLbl.Width - 10f - pillW;
                if (pillX > textX + 120f)
                {
                    var pr = new Rect(pillX, y + 7f, pillW, 19f);
                    dc.FillRoundRect(new RoundRect(pr, 999f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045));
                    dc.FillCircle(new Point(pillX + 7f, y + 16.5f), 2.8f, ResolveToneColor(p.Tone, isDark));
                    pLbl.Paint(dc, new Point(pillX + 13f, y + 16.5f - pLbl.Height * 0.5f), paintSec);
                }
            }
        }

        if (clickable)
        {
            _activityRowHits.Add(new ActivityRowHit(
                new Rect(rowRect.X - bounds.Left, rowRect.Y - bounds.Top, rowRect.Width, rowRect.Height),
                item.Id,
                item.TaskId!));
        }

        return y + rowH + 2f;
    }

    private void PaintDragOverlay(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, float x, float w, Paint paintFg)
    {
        var task = FindTask(_dragTaskId!);
        if (task is null) return;

        // Crisp accent insertion line
        float lineY = bounds.Top + _dragIndicatorY;
        dc.FillRect(new Rect(x, lineY - 1f, w, 2f), tokens.Accent);
        dc.FillCircle(new Point(x, lineY), 3.5f, tokens.Accent);

        // Elevated floating task card following pointer Y
        float cardY = bounds.Top + _dragCurrentY - TaskRowH * 0.5f;
        var cardRect = new Rect(x - 6f, cardY, w + 12f, TaskRowH);
        dc.FillRoundRect(new RoundRect(cardRect, 9f), tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(cardRect, 9f), tokens.Accent, s_borderStroke);

        float cy = cardY + TaskRowH * 0.5f;
        PaintGripDots(dc, x + 5f, cy, tokens.Accent);
        PaintStageGlyph(dc, tokens, isDark, task.Stage, x + 26f, cy, 15f);
        var titleLbl = GetText(engine, task.Title, 13f, FontWeight.Medium, false, w - 120f, 1, true);
        titleLbl.Paint(dc, new Point(x + 42f, cy - titleLbl.Height * 0.5f), paintFg);
        if (_dragDropStage is not null)
        {
            var badge = GetText(engine, "\u2192 " + _dragDropStage, 11.5f, FontWeight.Medium, false, 96f, 1, true);
            badge.Paint(dc, new Point(x + w - badge.Width - 6f, cy - badge.Height * 0.5f), new Paint(tokens.Accent));
        }
    }

    // ----------------------------------------------------------------- Small Drawing Primitives

    private float PaintSectionHead(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, Rect bounds,
        float x, float y, float w, string title, string? meta, string? actionLabel, string? actionKey,
        Paint paintFg, Paint paintMuted)
    {
        float cy = y + 12f;
        float rightReserve = 0f;

        if (!string.IsNullOrEmpty(actionLabel) && actionKey is not null)
        {
            var actLbl = GetText(engine, actionLabel, 12.5f, FontWeight.Medium, false, 110f, 1, true);
            var actRect = new Rect(x + w - actLbl.Width - 12f, y, actLbl.Width + 12f, 24f);
            rightReserve = actRect.Width + 8f;
            bool hovered = _hoveredHitKind == HitKind.Chip && string.Equals(_hoveredHitId, actionKey, StringComparison.Ordinal);
            if (hovered)
            {
                dc.FillRoundRect(new RoundRect(actRect, 7f), ArcColor.WithOpacity(tokens.Foreground, 0.05));
            }
            actLbl.Paint(dc, new Point(actRect.X + 6f, cy - actLbl.Height * 0.5f), new Paint(hovered ? tokens.Foreground : tokens.TextSecondary));
            _chipHits.Add(new ActionChipHit(
                new Rect(actRect.X - bounds.Left, actRect.Y - bounds.Top, actRect.Width, actRect.Height),
                actionKey));
        }

        float titleMaxW = MathF.Max(60f, w - rightReserve - (string.IsNullOrEmpty(meta) ? 4f : 72f));
        var titleLbl = GetText(engine, title, 14f, FontWeight.Medium, false, titleMaxW, 1, true);
        titleLbl.Paint(dc, new Point(x, cy - titleLbl.Height * 0.5f), paintFg);

        if (!string.IsNullOrEmpty(meta))
        {
            float metaX = x + titleLbl.Width + 8f;
            float metaAvail = (x + w - rightReserve) - metaX;
            if (metaAvail >= 24f)
            {
                var metaLbl = GetText(engine, meta, 12f, FontWeight.Normal, true, MathF.Min(120f, metaAvail), 1, true);
                metaLbl.Paint(dc, new Point(metaX, cy - metaLbl.Height * 0.5f), paintMuted);
            }
        }

        return y + 30f;
    }

    private float PaintFilterChip(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, Rect bounds,
        float x, float y, string label, bool active, string key,
        Paint paintFg, Paint paintSec)
    {
        var lbl = GetText(engine, label, 12f, FontWeight.Medium, false, 120f, 1, true);
        float w = lbl.Width + 20f;
        var rect = new Rect(x, y + 1f, w, 26f);
        if (active)
        {
            dc.FillRoundRect(new RoundRect(rect, 8f), tokens.Surface);
            dc.StrokeRoundRect(new RoundRect(rect, 8f), tokens.BorderStrong, s_borderStroke);
        }
        else
        {
            dc.FillRoundRect(new RoundRect(rect, 8f), ArcColor.WithOpacity(tokens.Foreground, 0.04));
        }
        lbl.Paint(dc, new Point(x + 10f, rect.Y + (26f - lbl.Height) * 0.5f), active ? paintFg : paintSec);
        _chipHits.Add(new ActionChipHit(
            new Rect(rect.X - bounds.Left, rect.Y - bounds.Top, rect.Width, rect.Height),
            key));
        return x + w;
    }

    private float PaintEmptyBox(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, float x, float y, float w, string message, Paint paintMuted)
    {
        var rect = new Rect(x, y, w, 68f);
        dc.FillRoundRect(new RoundRect(rect, 14f), ArcColor.WithOpacity(tokens.Foreground, 0.03));
        var lbl = GetText(engine, message, 13f, FontWeight.Normal, false, w - 32f, 2, false);
        lbl.Paint(dc, new Point(x + (w - lbl.Width) * 0.5f, y + (68f - lbl.Height) * 0.5f), paintMuted);
        return y + 76f;
    }

    private void PaintStatusBadgeInline(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark, string status, float x, float cy)
    {
        Color col = ResolveStatusColor(status, tokens);
        var lbl = GetText(engine, status, 11.5f, FontWeight.Medium, false, 80f, 1, true);
        float w = lbl.Width + 22f;
        var r = new Rect(x, cy - 11f, w, 22f);
        dc.FillRoundRect(new RoundRect(r, 999f), ArcColor.WithOpacity(col, isDark ? 0.18 : 0.12));
        dc.FillCircle(new Point(x + 9f, cy), 3f, col);
        lbl.Paint(dc, new Point(x + 16f, cy - lbl.Height * 0.5f), new Paint(col));
    }

    private void PaintProjectMark(DrawingContext dc, float cx, float cy, float size, Color color, bool isDark)
    {
        float r = size * 0.5f;
        dc.FillRoundRect(new RoundRect(new Rect(cx - r, cy - r, size, size), 5f), ArcColor.WithOpacity(color, isDark ? 0.22 : 0.14));
        dc.FillCircle(new Point(cx, cy), size * 0.22f, color);
    }

    private void PaintStageGlyph(DrawingContext dc, ArcDesignTokens tokens, bool isDark, string stage, float cx, float cy, float size, float opacity = 1f)
    {
        float r = size * 0.44f;
        var center = new Point(cx, cy);
        if (string.Equals(stage, "Done", StringComparison.Ordinal))
        {
            dc.FillCircle(center, r + 0.5f, ArcColor.WithOpacity(tokens.Success, opacity));
            Color checkCol = ArcColor.WithOpacity(tokens.Background, opacity);
            dc.DrawLine(new Point(cx - 2.8f, cy + 0.2f), new Point(cx - 0.7f, cy + 2.3f), checkCol, s_checkStroke);
            dc.DrawLine(new Point(cx - 0.7f, cy + 2.3f), new Point(cx + 3.0f, cy - 2.0f), checkCol, s_checkStroke);
            return;
        }

        Color col = stage switch
        {
            "In progress" => tokens.Warning,
            "Review" => isDark ? s_reviewColorDark : s_reviewColorLight,
            _ => tokens.TextMuted,
        };
        Color strokeCol = ArcColor.WithOpacity(col, opacity);
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), r), strokeCol, s_stageRingStroke);

        if (string.Equals(stage, "In progress", StringComparison.Ordinal))
        {
            if (MathF.Abs(r - 6.5f) < 0.01f)
            {
                dc.Save();
                dc.Translate(cx, cy);
                dc.FillPath(s_stageInProgressPie, strokeCol);
                dc.Restore();
            }
            else
            {
                dc.FillPath(PiePath(center, r * 0.58f, -MathF.PI * 0.5f, MathF.PI), strokeCol);
            }
        }
        else if (string.Equals(stage, "Review", StringComparison.Ordinal))
        {
            if (MathF.Abs(r - 6.5f) < 0.01f)
            {
                dc.Save();
                dc.Translate(cx, cy);
                dc.FillPath(s_stageReviewPie, strokeCol);
                dc.Restore();
            }
            else
            {
                dc.FillPath(PiePath(center, r * 0.58f, -MathF.PI * 0.5f, MathF.PI * 1.5f), strokeCol);
            }
        }
    }

    private static void PaintPriorityBars(DrawingContext dc, ArcDesignTokens tokens, string priority, float x, float cy, float opacity = 1f)
    {
        int lit = priority switch
        {
            "Low" => 1,
            "Medium" => 2,
            _ => 3,
        };
        Color baseCol = string.Equals(priority, "Urgent", StringComparison.Ordinal) ? tokens.Danger : tokens.TextSecondary;
        for (int i = 0; i < 3; i++)
        {
            float barH = 3.5f + i * 3f;
            float bx = x + i * 4f;
            float by = cy + 5.5f - barH;
            double alpha = (i < lit ? 1.0 : 0.25) * opacity;
            dc.FillRoundRect(new RoundRect(new Rect(bx, by, 2.8f, barH), 1f), ArcColor.WithOpacity(baseCol, alpha));
        }
    }

    private static void PaintGripDots(DrawingContext dc, float cx, float cy, Color color)
    {
        Span<Point> pts =
        [
            new Point(cx - 2f, cy - 4f),
            new Point(cx + 2f, cy - 4f),
            new Point(cx - 2f, cy),
            new Point(cx + 2f, cy),
            new Point(cx - 2f, cy + 4f),
            new Point(cx + 2f, cy + 4f),
        ];
        dc.FillCircles(pts, 1.05f, color);
    }

    private static void PaintCommentGlyph(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.5f, cy - 3.8f, 9f, 7f), 2f), color, s_borderStroke);
    }

    private static void PaintChevron(DrawingContext dc, float cx, float cy, float angleRad, Color color, float arm = 3.5f)
    {
        float cos = MathF.Cos(angleRad);
        float sin = MathF.Sin(angleRad);
        Span<Point> pts =
        [
            new Point(cx + (-arm) * cos - (-arm * 0.5f) * sin, cy + (-arm) * sin + (-arm * 0.5f) * cos),
            new Point(cx + 0f * cos - (arm * 0.5f) * sin, cy + 0f * sin + (arm * 0.5f) * cos),
            new Point(cx + arm * cos - (-arm * 0.5f) * sin, cy + arm * sin + (-arm * 0.5f) * cos),
        ];
        dc.DrawPolyline(pts, color, s_chevronStroke);
    }

    private static void PaintChevronRight(DrawingContext dc, float cx, float cy, float angleRad, Color color)
    {
        float cos = MathF.Cos(angleRad);
        float sin = MathF.Sin(angleRad);
        const float x0 = -1.8f, y0 = -3.4f;
        const float x1 = 1.8f, y1 = 0f;
        const float x2 = -1.8f, y2 = 3.4f;
        Span<Point> pts =
        [
            new Point(cx + x0 * cos - y0 * sin, cy + x0 * sin + y0 * cos),
            new Point(cx + x1 * cos - y1 * sin, cy + x1 * sin + y1 * cos),
            new Point(cx + x2 * cos - y2 * sin, cy + x2 * sin + y2 * cos),
        ];
        dc.DrawPolyline(pts, color, s_chevronStroke);
    }

    private void PaintAvatarCircle(DrawingContext dc, TextEngine engine, float cx, float cy, float radius, string personId, bool isDark, float opacity = 1f)
    {
        var colors = GetAvatarColors(personId, isDark);
        dc.FillCircle(new Point(cx, cy), radius, ArcColor.WithOpacity(colors.Bg, opacity));
        float fontSize = radius >= 10f ? 9.5f : 8.5f;
        var init = GetText(engine, colors.Initials, fontSize, FontWeight.SemiBold, false, radius * 2f, 1, false);
        init.Paint(dc, new Point(cx - init.Width * 0.5f, cy - init.Height * 0.5f), new Paint(ArcColor.WithOpacity(colors.Fg, opacity)));
    }

    private VectorPath ArcPath(Point center, float radius, float startAngle, float sweepAngle)
    {
        _pathBuilder.Clear();
        if (MathF.Abs(sweepAngle) >= MathF.PI * 1.999f)
        {
            _pathBuilder.AddCircle(center, radius);
        }
        else
        {
            _pathBuilder.AddArc(center, radius, radius, startAngle, sweepAngle);
        }
        return _pathBuilder.ToPath();
    }

    private VectorPath PiePath(Point center, float radius, float startAngle, float sweepAngle)
    {
        _pathBuilder.Clear()
            .MoveTo(center)
            .AddArc(center, radius, radius, startAngle, sweepAngle, connect: true)
            .Close();
        return _pathBuilder.ToPath();
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Input

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        if (_pendingDragTaskId is not null && !_dragActive)
        {
            if (MathF.Abs(pt.Y - _dragStartY) >= 5f)
            {
                _dragActive = true;
                _dragTaskId = _pendingDragTaskId;
                _dragCurrentY = pt.Y;
                UpdateDragDropTarget(pt.Y);
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                InvalidateSurfacePaint();
                return;
            }
        }

        if (_dragActive)
        {
            _dragCurrentY = pt.Y;
            UpdateDragDropTarget(pt.Y);
            InvalidateSurfacePaint();
            return;
        }

        HitTest(pt, out var hitKind, out string? hitId, out string cursor);
        if (hitKind != _hoveredHitKind || !string.Equals(hitId, _hoveredHitId, StringComparison.Ordinal))
        {
            _hoveredHitKind = hitKind;
            _hoveredHitId = hitId;
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave()
    {
        if (_dragActive) return;
        if (_hoveredHitKind != HitKind.None)
        {
            _hoveredHitKind = HitKind.None;
            _hoveredHitId = null;
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        // 1. Check task grip handle -> immediate drag start!
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            var hit = _taskRowHits[i];
            if (hit.GripBounds.Width > 0 && hit.GripBounds.Contains(pt))
            {
                _pendingDragTaskId = hit.TaskId;
                _pendingDragStage = hit.Stage;
                _dragTaskId = hit.TaskId;
                _dragActive = true;
                _dragStartY = pt.Y;
                _dragCurrentY = pt.Y;
                UpdateDragDropTarget(pt.Y);
                _surfaceRef.Current?.SetStyleOverride("cursor", "grabbing");
                InvalidateSurfacePaint();
                return;
            }
            if (hit.StageButtonBounds.Contains(pt))
            {
                _focusedTaskId = hit.TaskId;
                ToggleTaskDone(hit.TaskId);
                return;
            }
            if (hit.RowBounds.Contains(pt))
            {
                _pendingDragTaskId = hit.TaskId;
                _pendingDragStage = hit.Stage;
                _dragStartY = pt.Y;
                _dragCurrentY = pt.Y;
                return;
            }
        }

        // 2. Milestone track click
        for (int i = 0; i < _milestoneHits.Count; i++)
        {
            if (_milestoneHits[i].Bounds.Contains(pt))
            {
                SelectMilestone(_milestoneHits[i].MilestoneId);
                return;
            }
        }

        // 3. Collapsible stage header click
        for (int i = 0; i < _stageHeaderHits.Count; i++)
        {
            if (_stageHeaderHits[i].Bounds.Contains(pt))
            {
                ToggleStageCollapsed(_stageHeaderHits[i].Stage);
                return;
            }
        }

        // 4. Status pill click
        if (_hasStatusPillRect && _statusPillRect.Contains(pt))
        {
            CycleProjectStatus(_activeProjectId);
            return;
        }

        // 5. Filter & action chips
        for (int i = 0; i < _chipHits.Count; i++)
        {
            if (_chipHits[i].Bounds.Contains(pt))
            {
                ExecuteChipAction(_chipHits[i].ActionKey);
                return;
            }
        }

        // 6. Activity row click -> open task & mark read
        for (int i = 0; i < _activityRowHits.Count; i++)
        {
            if (_activityRowHits[i].Bounds.Contains(pt))
            {
                MarkActivityRead(_activityRowHits[i].ActivityId);
                OpenTask(_activityRowHits[i].TaskId);
                return;
            }
        }

        // 7. Portfolio project row click
        for (int i = 0; i < _projectRowHits.Count; i++)
        {
            if (_projectRowHits[i].Bounds.Contains(pt))
            {
                SelectProject(_projectRowHits[i].ProjectId);
                return;
            }
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_dragActive && _dragTaskId is not null)
        {
            string taskId = _dragTaskId;
            string dropStage = _dragDropStage ?? _pendingDragStage ?? "In progress";
            int dropIdx = _dragDropIndex;
            CancelDrag();
            ReorderOrMoveTask(taskId, dropStage, dropIdx);
            return;
        }

        if (_pendingDragTaskId is not null)
        {
            string clickedTaskId = _pendingDragTaskId;
            _pendingDragTaskId = null;
            _pendingDragStage = null;
            OpenTask(clickedTaskId);
        }
    }

    private void CancelDrag()
    {
        _dragActive = false;
        _dragTaskId = null;
        _pendingDragTaskId = null;
        _pendingDragStage = null;
        _dragDropStage = null;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        InvalidateSurfacePaint();
    }

    private void UpdateDragDropTarget(float localY)
    {
        string bestStage = _pendingDragStage ?? "In progress";
        int bestIndex = 0;
        float bestIndicatorY = localY;

        // Determine which stage section pointer Y falls into
        for (int i = 0; i < _stageHeaderHits.Count; i++)
        {
            var hdr = _stageHeaderHits[i];
            if (localY >= hdr.Bounds.Top)
            {
                bestStage = hdr.Stage;
                bestIndicatorY = hdr.Bounds.Bottom + 2f;
                bestIndex = 0;
            }
        }

        int idxInStage = 0;
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            var hit = _taskRowHits[i];
            if (!string.Equals(hit.Stage, bestStage, StringComparison.Ordinal)) continue;
            if (string.Equals(hit.TaskId, _dragTaskId, StringComparison.Ordinal)) continue;

            float mid = hit.RowBounds.Top + hit.RowBounds.Height * 0.5f;
            if (localY > mid)
            {
                idxInStage++;
                bestIndex = idxInStage;
                bestIndicatorY = hit.RowBounds.Bottom;
            }
            else if (idxInStage == 0)
            {
                bestIndex = 0;
                bestIndicatorY = hit.RowBounds.Top;
                break;
            }
            else
            {
                break;
            }
        }

        _dragDropStage = bestStage;
        _dragDropIndex = bestIndex;
        _dragIndicatorY = bestIndicatorY;
    }

    private void ExecuteChipAction(string key)
    {
        if (key == "clear-milestone") { SelectMilestone(null); return; }
        if (key == "goto-tasks") { SetView("tasks"); return; }
        if (key == "goto-activity") { SetView("activity"); return; }
        if (key == "goto-my-tasks") { SetView("my-tasks"); return; }
        if (key == "mark-all-read") { MarkAllInboxRead(); return; }
        if (key == "clear-filters")
        {
            _taskScope = "all";
            _selectedMilestoneId = null;
            _personFilterId = null;
            BumpChrome();
            BumpPanel();
            InvalidateSurfaceLayout();
            return;
        }
        if (key.StartsWith("scope:", StringComparison.Ordinal)) { SetTaskScope(key[6..]); return; }
        if (key.StartsWith("act:", StringComparison.Ordinal)) { SetActivityFilter(key[4..]); return; }
        if (key.StartsWith("person:", StringComparison.Ordinal)) { SetPersonFilter(key[7..]); return; }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        BlockFocusModality.MarkKeyboard();

        if (e.Key == "Escape" && _selectedTaskId is not null)
        {
            e.PreventDefault();
            CloseTask();
            return;
        }

        if (_taskRowHits.Count == 0) return;
        int cur = -1;
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            if (string.Equals(_taskRowHits[i].TaskId, _focusedTaskId, StringComparison.Ordinal))
            {
                cur = i;
                break;
            }
        }
        if (cur < 0) cur = 0;

        if ((e.Modifiers & KeyModifiers.Alt) != 0 && (e.Key == "ArrowUp" || e.Key == "ArrowDown"))
        {
            e.PreventDefault();
            var curHit = _taskRowHits[cur];
            int delta = e.Key == "ArrowUp" ? -1 : 1;
            int idxInStage = 0;
            for (int i = 0; i < cur; i++)
            {
                if (string.Equals(_taskRowHits[i].Stage, curHit.Stage, StringComparison.Ordinal)) idxInStage++;
            }
            ReorderOrMoveTask(curHit.TaskId, curHit.Stage, Math.Max(0, idxInStage + delta));
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                _focusedTaskId = _taskRowHits[Math.Min(_taskRowHits.Count - 1, cur + 1)].TaskId;
                InvalidateSurfacePaint();
                break;
            case "ArrowUp":
                e.PreventDefault();
                _focusedTaskId = _taskRowHits[Math.Max(0, cur - 1)].TaskId;
                InvalidateSurfacePaint();
                break;
            case "x":
            case "X":
                e.PreventDefault();
                ToggleTaskDone(_taskRowHits[cur].TaskId);
                break;
            case "Enter":
                e.PreventDefault();
                OpenTask(_taskRowHits[cur].TaskId);
                break;
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        if (_focusedTaskId is null && _taskRowHits.Count > 0)
        {
            _focusedTaskId = _taskRowHits[0].TaskId;
        }
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarCacheInitialized = false;
        InvalidateSurfacePaint();
        BumpChrome();
        BumpPanel();
    }

    private bool TryToLocalPoint(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } surfEl)
        {
            localPos = default;
            return false;
        }
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private void HitTest(Point pt, out HitKind kind, out string? id, out string cursor)
    {
        for (int i = 0; i < _taskRowHits.Count; i++)
        {
            var hit = _taskRowHits[i];
            if (hit.GripBounds.Width > 0 && hit.GripBounds.Contains(pt)) { kind = HitKind.Grip; id = hit.TaskId; cursor = "grab"; return; }
            if (hit.StageButtonBounds.Contains(pt)) { kind = HitKind.StageBtn; id = hit.TaskId; cursor = "pointer"; return; }
            if (hit.RowBounds.Contains(pt)) { kind = HitKind.Task; id = hit.TaskId; cursor = "pointer"; return; }
        }
        for (int i = 0; i < _milestoneHits.Count; i++)
        {
            if (_milestoneHits[i].Bounds.Contains(pt)) { kind = HitKind.Milestone; id = _milestoneHits[i].MilestoneId; cursor = "pointer"; return; }
        }
        for (int i = 0; i < _stageHeaderHits.Count; i++)
        {
            if (_stageHeaderHits[i].Bounds.Contains(pt)) { kind = HitKind.StageHeader; id = _stageHeaderHits[i].Stage; cursor = "pointer"; return; }
        }
        if (_hasStatusPillRect && _statusPillRect.Contains(pt)) { kind = HitKind.StatusPill; id = null; cursor = "pointer"; return; }
        for (int i = 0; i < _chipHits.Count; i++)
        {
            if (_chipHits[i].Bounds.Contains(pt)) { kind = HitKind.Chip; id = _chipHits[i].ActionKey; cursor = "pointer"; return; }
        }
        for (int i = 0; i < _activityRowHits.Count; i++)
        {
            if (_activityRowHits[i].Bounds.Contains(pt)) { kind = HitKind.ActivityRow; id = _activityRowHits[i].ActivityId; cursor = "pointer"; return; }
        }
        for (int i = 0; i < _projectRowHits.Count; i++)
        {
            if (_projectRowHits[i].Bounds.Contains(pt)) { kind = HitKind.ProjectRow; id = _projectRowHits[i].ProjectId; cursor = "pointer"; return; }
        }
        kind = HitKind.None;
        id = null;
        cursor = "default";
    }

    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Cached TextLayout & Helpers

    private void EnsureTextEngine(TextEngine engine, bool isDark)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (!_avatarCacheInitialized || _avatarCacheDark != isDark)
        {
            _avatarCacheInitialized = true;
            _avatarCacheDark = isDark;
            _avatarColorCache.Clear();
        }
    }

    private TextLayout GetText(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular, float maxWidth, int maxLines, bool ellipsis)
    {
        int widthBucket = Math.Max(20, ((int)MathF.Ceiling(maxWidth) + 7) & ~7);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight, tabular, widthBucket, maxLines, ellipsis);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 512)
        {
            _textCache.Clear();
        }
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
            MaxLines = maxLines,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private AvatarColors GetAvatarColors(string personId, bool isDark)
    {
        if (_avatarColorCache.TryGetValue(personId, out var c)) return c;
        string name = PersonName(personId);
        double hue = ComputeDeterministicHue(name);
        var bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        var fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        c = new AvatarColors(bg, fg, BlockParts.InitialsOf(name));
        _avatarColorCache[personId] = c;
        return c;
    }

    // ----------------------------------------------------------------- Query & Formatting Helpers

    private ProjectBoardProject? FindProject(string id)
    {
        for (int i = 0; i < _projects.Count; i++)
            if (string.Equals(_projects[i].Id, id, StringComparison.Ordinal)) return _projects[i];
        return null;
    }

    private int FindProjectIndex(string id)
    {
        for (int i = 0; i < _projects.Count; i++)
            if (string.Equals(_projects[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private ProjectBoardMilestone? FindMilestone(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _milestones.Count; i++)
            if (string.Equals(_milestones[i].Id, id, StringComparison.Ordinal)) return _milestones[i];
        return null;
    }

    private ProjectBoardTask? FindTask(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _tasks.Count; i++)
            if (string.Equals(_tasks[i].Id, id, StringComparison.Ordinal)) return _tasks[i];
        return null;
    }

    private int FindTaskIndex(string id)
    {
        for (int i = 0; i < _tasks.Count; i++)
            if (string.Equals(_tasks[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private void FillProjectMilestones(string projectId, List<ProjectBoardMilestone> list)
    {
        list.Clear();
        for (int i = 0; i < _milestones.Count; i++)
            if (string.Equals(_milestones[i].ProjectId, projectId, StringComparison.Ordinal)) list.Add(_milestones[i]);
    }

    private List<ProjectBoardMilestone> GetProjectMilestones(string projectId)
    {
        var list = new List<ProjectBoardMilestone>();
        FillProjectMilestones(projectId, list);
        return list;
    }

    private void FillProjectTasks(string projectId, List<ProjectBoardTask> list)
    {
        list.Clear();
        for (int i = 0; i < _tasks.Count; i++)
            if (string.Equals(_tasks[i].ProjectId, projectId, StringComparison.Ordinal)) list.Add(_tasks[i]);
    }

    private List<ProjectBoardTask> GetProjectTasks(string projectId)
    {
        var list = new List<ProjectBoardTask>();
        FillProjectTasks(projectId, list);
        return list;
    }

    private void FillOverviewTasks(List<ProjectBoardTask> list)
    {
        list.Clear();
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (!string.Equals(t.ProjectId, _activeProjectId, StringComparison.Ordinal)) continue;
            if (_selectedMilestoneId is not null && !string.Equals(t.MilestoneId, _selectedMilestoneId, StringComparison.Ordinal)) continue;
            if (_personFilterId is not null && !string.Equals(t.AssigneeId, _personFilterId, StringComparison.Ordinal)) continue;
            list.Add(t);
        }
    }

    private void FillTasksViewItems(List<ProjectBoardTask> list)
    {
        bool myTasks = _activeView == "my-tasks";
        list.Clear();
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (myTasks)
            {
                if (!string.Equals(t.AssigneeId, CurrentUserId, StringComparison.Ordinal)) continue;
                if (_taskScope == "week" && !IsDueThisWeek(t)) continue;
            }
            else
            {
                if (!string.Equals(t.ProjectId, _activeProjectId, StringComparison.Ordinal)) continue;
                if (_taskScope == "mine" && !string.Equals(t.AssigneeId, CurrentUserId, StringComparison.Ordinal)) continue;
                if (_taskScope == "week" && !IsDueThisWeek(t)) continue;
                if (_selectedMilestoneId is not null && !string.Equals(t.MilestoneId, _selectedMilestoneId, StringComparison.Ordinal)) continue;
                if (_personFilterId is not null && !string.Equals(t.AssigneeId, _personFilterId, StringComparison.Ordinal)) continue;
            }
            list.Add(t);
        }
    }

    private void FillActivityViewItems(List<ProjectBoardActivity> list)
    {
        bool inbox = _activeView == "inbox";
        list.Clear();
        for (int i = 0; i < _activity.Count; i++)
        {
            var a = _activity[i];
            if (inbox)
            {
                if (a.ForMe) list.Add(a);
                continue;
            }
            if (!string.Equals(a.ProjectId, _activeProjectId, StringComparison.Ordinal)) continue;
            bool match = _activityFilter switch
            {
                "comments" => a.Kind == "comment",
                "updates" => a.Kind is "status" or "task",
                "work" => a.Kind is "code" or "design",
                _ => true,
            };
            if (match) list.Add(a);
        }
    }

    private void FillMyDueThisWeekTasks(List<ProjectBoardTask> list)
    {
        list.Clear();
        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (string.Equals(t.AssigneeId, CurrentUserId, StringComparison.Ordinal) && IsDueThisWeek(t))
            {
                list.Add(t);
            }
        }
        list.Sort(static (a, b) => string.CompareOrdinal(a.DueDate, b.DueDate));
    }

    private int CountProjectActivity(string projectId)
    {
        int count = 0;
        for (int i = 0; i < _activity.Count; i++)
            if (string.Equals(_activity[i].ProjectId, projectId, StringComparison.Ordinal)) count++;
        return count;
    }

    private int CountComments(string taskId)
        => _commentCountCache.GetValueOrDefault(taskId);

    private List<ProjectBoardActivity> GetTaskComments(string taskId)
    {
        var list = new List<ProjectBoardActivity>();
        for (int i = _activity.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_activity[i].TaskId, taskId, StringComparison.Ordinal) && _activity[i].Kind == "comment")
            {
                list.Add(_activity[i]);
            }
        }
        return list;
    }

    private MilestoneStats ComputeMilestoneStats(string milestoneId)
        => _milestoneStatsCache.TryGetValue(milestoneId, out var cached) ? cached : ComputeMilestoneStatsUncached(milestoneId);

    private MilestoneStats ComputeMilestoneStatsUncached(string milestoneId)
    {
        int total = 0, done = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (!string.Equals(_tasks[i].MilestoneId, milestoneId, StringComparison.Ordinal)) continue;
            total++;
            if (string.Equals(_tasks[i].Stage, "Done", StringComparison.Ordinal)) done++;
        }
        double share = total > 0 ? done / (double)total : 0.0;
        return new MilestoneStats(total, done, total - done, share, total > 0 && done == total);
    }

    private double ComputeProjectShare(string projectId)
    {
        int total = 0, done = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (!string.Equals(_tasks[i].ProjectId, projectId, StringComparison.Ordinal)) continue;
            total++;
            if (string.Equals(_tasks[i].Stage, "Done", StringComparison.Ordinal)) done++;
        }
        return total > 0 ? done / (double)total : 0.0;
    }

    private ProjectBoardMilestone? FindNextOpenMilestone(string projectId)
    {
        for (int i = 0; i < _milestones.Count; i++)
        {
            var ms = _milestones[i];
            if (!string.Equals(ms.ProjectId, projectId, StringComparison.Ordinal)) continue;
            if (!ComputeMilestoneStats(ms.Id).Complete) return ms;
        }
        return null;
    }

    private string? FindDefaultMilestoneId(string projectId)
    {
        var next = FindNextOpenMilestone(projectId);
        if (next is not null) return next.Id;
        var all = GetProjectMilestones(projectId);
        return all.Count > 0 ? all[^1].Id : null;
    }

    private void AddLocalActivity(string projectId, string kind, string verb, string? taskId = null, string? detail = null, string? body = null)
    {
        string id = "local-" + (++_localEventSeq).ToString(CultureInfo.InvariantCulture);
        _activity.Insert(0, new ProjectBoardActivity(id, projectId, CurrentUserId, kind, verb, taskId, null, detail, null, body, TodayIso, "Just now", false, true));
    }

    private void MarkActivityRead(string activityId)
    {
        for (int i = 0; i < _activity.Count; i++)
        {
            if (string.Equals(_activity[i].Id, activityId, StringComparison.Ordinal) && !_activity[i].Read)
            {
                _activity[i] = _activity[i] with { Read = true };
                SyncCounts();
                BumpChrome();
                break;
            }
        }
    }

    private string PersonName(string personId)
        => _peopleById.TryGetValue(personId, out var p) ? p.Name : personId;

    private string PersonRole(string personId)
        => _peopleById.TryGetValue(personId, out var p) ? p.Role : "";

    private static bool IsOverdue(ProjectBoardTask t)
        => !string.Equals(t.Stage, "Done", StringComparison.Ordinal) && string.CompareOrdinal(t.DueDate, TodayIso) < 0;

    private static bool IsDueThisWeek(ProjectBoardTask t)
        => !string.Equals(t.Stage, "Done", StringComparison.Ordinal) && string.CompareOrdinal(t.DueDate, WeekEndIso) <= 0;

    private static DateTime ParseIsoDate(string iso)
    {
        if (DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt))
            return dt;
        return new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);
    }

    public static string FormatShortDate(string iso)
    {
        var d = ParseIsoDate(iso);
        return s_months[d.Month - 1] + " " + d.Day.ToString(CultureInfo.InvariantCulture);
    }

    private string GetCachedShortDate(string iso)
    {
        if (_shortDateCache.TryGetValue(iso, out string? cached)) return cached;
        string formatted = FormatShortDate(iso);
        _shortDateCache[iso] = formatted;
        return formatted;
    }

    private static string FormatShortWeekday(string iso)
        => s_shortWeekdays[(int)ParseIsoDate(iso).DayOfWeek];

    private string GetCachedShortWeekday(string iso)
    {
        if (_shortWeekdayCache.TryGetValue(iso, out string? cached)) return cached;
        string formatted = FormatShortWeekday(iso);
        _shortWeekdayCache[iso] = formatted;
        return formatted;
    }

    private static string FormatDayHeading(string iso)
    {
        if (iso == TodayIso) return "Today";
        int diff = DaysBetween(iso, TodayIso);
        if (diff == 1) return "Yesterday";
        var d = ParseIsoDate(iso);
        return s_weekdays[(int)d.DayOfWeek] + ", " + s_months[d.Month - 1] + " " + d.Day.ToString(CultureInfo.InvariantCulture);
    }

    private static int DaysBetween(string fromIso, string toIso)
        => (int)Math.Round((ParseIsoDate(toIso) - ParseIsoDate(fromIso)).TotalDays);

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(list[i], value, StringComparison.Ordinal)) return i;
        return 0;
    }

    private static Color ResolveStatusColor(string status, ArcDesignTokens tokens) => status switch
    {
        "On track" or "Completed" => tokens.Success,
        "At risk" => tokens.Warning,
        "Off track" => tokens.Danger,
        _ => tokens.TextMuted,
    };

    private static BadgeVariant ResolveStatusBadgeVariant(string status) => status switch
    {
        "On track" or "Completed" => BadgeVariant.Success,
        "At risk" => BadgeVariant.Warning,
        "Off track" => BadgeVariant.Danger,
        _ => BadgeVariant.Default,
    };

    private static SvgDocument ResolveProjectIcon(string projectId) => projectId switch
    {
        "checkout" => ArcIcons.CreditCard,
        "mobile" => ArcIcons.Smartphone,
        "api" => ArcIcons.Code,
        "brand" => ArcIcons.Palette,
        _ => ArcIcons.Folder,
    };

    private static Color ResolveToneColor(string tone, bool isDark) => tone switch
    {
        "teal" => isDark ? s_toneTealDark : s_toneTealLight,
        "violet" => isDark ? s_toneVioletDark : s_toneVioletLight,
        "sky" => isDark ? s_toneSkyDark : s_toneSkyLight,
        "amber" => isDark ? s_toneAmberDark : s_toneAmberLight,
        "green" => isDark ? s_toneGreenDark : s_toneGreenLight,
        "orchid" => isDark ? s_toneOrchidDark : s_toneOrchidLight,
        "rose" => isDark ? s_toneRoseDark : s_toneRoseLight,
        _ => isDark ? s_toneDefaultDark : s_toneDefaultLight,
    };

    private static double ComputeDeterministicHue(string input)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        return hash % 360u;
    }

    // ----------------------------------------------------------------- Isolated Leaf Components

    /// <summary>Left workspace sidebar leaf (projects list with icons, progress, next milestone, and nav).</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public ProjectBoard Owner { get; set; } = null!;
        public State<int> ChromeVersion { get; set; } = null!;
        public State<string> MyTasksCountText { get; set; } = null!;
        public State<string> InboxCountText { get; set; } = null!;

        protected override Node Build()
        {
            _ = ChromeVersion.Value;
            var aside = new Div
            {
                Class = "hidden @[840px]:flex! w-[228px] shrink-0 flex-col border-r border-border bg-surface",
                Children = BuildSidebarSections(Owner, MyTasksCountText, InboxCountText, onClose: null),
            };
            aside.Attributes["data-slot"] = "arc-project-sidebar";
            return aside;
        }

        public static NodeList BuildSidebarSections(
            ProjectBoard o,
            State<string> myTasksCountText,
            State<string> inboxCountText,
            Action? onClose)
        {
            var brandMark = new Div
            {
                Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-warning/15 text-warning font-semibold text-xs",
                Children = [new UIText("T")],
            };

            var headActions = new NodeList
            {
                new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "New project",
                    OnClick = _ => o.CreateNewProject(),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5")],
                },
            };
            if (onClose is not null)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Close sidebar",
                    OnClick = _ => onClose(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeBtn.Attributes["type"] = "button";
                headActions.Add(closeBtn);
            }

            var brandHead = new Div
            {
                Class = "flex items-center justify-between gap-2 px-3 py-3 border-b border-border-subtle",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            brandMark,
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground truncate leading-tight", Children = [new UIText("Tidewater")] },
                                    new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText("Product team")] },
                                ],
                            },
                        ],
                    },
                    new Div { Class = "flex items-center gap-1 shrink-0", Children = headActions },
                ],
            };

            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 py-2.5",
                Children =
                [
                    BuildNavButton("Home", ArcIcons.House, o._activeView == "projects", () => o.SetView("projects"), null),
                    BuildNavButton("My tasks", ArcIcons.ListChecks, o._activeView == "my-tasks", () => o.SetView("my-tasks"), UIText.Bind(() => myTasksCountText.Value)),
                    BuildNavButton("Inbox", ArcIcons.Inbox, o._activeView == "inbox", () => o.SetView("inbox"), UIText.Bind(() => inboxCountText.Value)),
                ],
            };

            var projNodes = new NodeList();
            bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
            for (int i = 0; i < o._projects.Count; i++)
            {
                var proj = o._projects[i];
                string pid = proj.Id;
                bool active = o._activeView is "overview" or "tasks" or "activity" && string.Equals(o._activeProjectId, pid, StringComparison.Ordinal);
                var pctState = o.GetProjectPctState(pid);
                var nextMs = o.FindNextOpenMilestone(pid);
                string nextSub = nextMs is not null
                    ? FormatShortDate(nextMs.Date) + " \u00B7 " + nextMs.Name
                    : "All milestones done";

                Color toneColor = ResolveToneColor(proj.Tone, isDark);
                string toneHex = Oklch.ToCssHex(toneColor);
                string pctClass = proj.Status switch
                {
                    "On track" or "Completed" => "text-success",
                    "At risk" => "text-warning",
                    "Off track" => "text-danger",
                    _ => "text-muted",
                };

                var iconWrap = new Span
                {
                    Class = "mt-0.5 flex size-4 shrink-0 items-center justify-center",
                    Style = "color: " + toneHex,
                    Children = [BlockParts.Glyph(ResolveProjectIcon(pid), "size-3.5")],
                };

                var btn = new UIButton
                {
                    Class = active
                        ? "flex w-full items-start gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-2 text-left text-foreground cursor-pointer outline-none"
                        : "flex w-full items-start gap-2.5 rounded-[8px] px-2.5 py-2 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                    OnClick = _ => o.SelectProject(pid),
                    Children =
                    [
                        iconWrap,
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "text-[13px] font-medium leading-tight truncate", Children = [new UIText(proj.Name)] },
                                new Span { Class = "text-[11px] text-muted leading-tight truncate tabular-nums", Children = [new UIText(nextSub)] },
                            ],
                        },
                        new Span
                        {
                            Class = BlockParts.Cn("mt-0.5 shrink-0 text-[11px] font-medium tabular-nums", pctClass),
                            Children = [UIText.Bind(() => pctState.Value)],
                        },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-project-sidebar-item";
                if (active) btn.Attributes["aria-current"] = "page";
                projNodes.Add(btn);
            }

            var projSection = new Div
            {
                Class = "flex flex-1 flex-col gap-1 px-2 pt-1 pb-3 overflow-y-auto",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between px-2.5 py-1 text-[11px] font-medium uppercase tracking-wider text-muted",
                        Children = [new UIText("Projects")],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = projNodes },
                ],
            };

            var footer = new Div
            {
                Class = "flex items-center gap-2.5 border-t border-border-subtle px-3 py-2.5",
                Children =
                [
                    new Avatar { Name = "Emma Collins", Size = ControlSize.Small, Class = "size-7 text-[11px]" },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText("Emma Collins")] },
                            new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText("emma@tidewater.app")] },
                        ],
                    },
                ],
            };

            return [brandHead, navList, projSection, footer];
        }

        private static UIButton BuildNavButton(string label, SvgDocument icon, bool active, Action onClick, Node? countNode)
        {
            var children = new NodeList
            {
                BlockParts.Glyph(icon, "size-3.5 shrink-0"),
                new Span { Class = "flex-1 truncate text-[13px]", Children = [new UIText(label)] },
            };
            if (countNode is not null)
            {
                children.Add(new Span
                {
                    Class = "text-[11px] text-muted tabular-nums",
                    Children = [countNode],
                });
            }

            var btn = new UIButton
            {
                Class = active
                    ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left font-medium text-foreground cursor-pointer outline-none"
                    : "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            if (active) btn.Attributes["aria-current"] = "page";
            return btn;
        }
    }

    /// <summary>Top header bar leaf with breadcrumbs, status switcher, view tabs, and actions.</summary>
    private sealed partial class HeaderLeaf : Component
    {
        public ProjectBoard Owner { get; set; } = null!;
        public State<int> ChromeVersion { get; set; } = null!;
        public State<string> OpenTasksCountText { get; set; } = null!;

        protected override Node Build()
        {
            _ = ChromeVersion.Value;
            var o = Owner;
            var proj = o.FindProject(o._activeProjectId) ?? o._projects[0];

            var sidebarToggleBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                AriaLabel = "Toggle projects sidebar",
                OnClick = _ =>
                {
                    o._compactSidebarOpen = !o._compactSidebarOpen;
                    o._compactDetailsOpen = false;
                    o.BumpOverlay();
                },
                Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
            };
            sidebarToggleBtn.Attributes["type"] = "button";
            sidebarToggleBtn.Attributes["data-slot"] = "arc-project-sidebar-toggle";

            var crumbChildren = new NodeList
            {
                new Div { Class = "@[840px]:hidden! shrink-0", Children = [sidebarToggleBtn] },
            };
            if (o._activeView is "overview" or "tasks" or "activity")
            {
                var projCrumb = new UIButton
                {
                    Class = "text-xs text-muted hover:text-foreground cursor-pointer bg-transparent border-0 p-0",
                    OnClick = _ => o.SetView("projects"),
                    Children = [new UIText("Projects")],
                };
                projCrumb.Attributes["type"] = "button";
                crumbChildren.Add(projCrumb);
                crumbChildren.Add(new Span { Class = "text-xs text-muted", Children = [new UIText("/")] });
                crumbChildren.Add(new Span { Class = "text-sm font-semibold text-foreground truncate", Children = [new UIText(proj.Name)] });

                // Status switcher button in header
                var statusBtn = new UIButton
                {
                    Class = "ml-1.5 inline-flex items-center gap-1 rounded-pill border border-border bg-surface-muted/60 px-2.5 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    AriaLabel = "Cycle project status",
                    OnClick = _ => o.CycleProjectStatus(proj.Id),
                    Children =
                    [
                        new Badge
                        {
                            Variant = ResolveStatusBadgeVariant(proj.Status),
                            ShowDot = true,
                            Class = "min-h-0 border-0 bg-transparent px-0 py-0 text-[11px]",
                            Children = [new UIText(proj.Status)],
                        },
                        BlockParts.Glyph(ArcIcons.ChevronDown, "size-3 text-muted"),
                    ],
                };
                statusBtn.Attributes["type"] = "button";
                statusBtn.Attributes["data-slot"] = "arc-project-status-button";
                crumbChildren.Add(statusBtn);
            }
            else
            {
                string title = o._activeView switch
                {
                    "my-tasks" => "My tasks",
                    "inbox" => "Inbox",
                    _ => "Projects",
                };
                crumbChildren.Add(new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(title)] });
            }

            var shareBtn = new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    o._shareCopied = !o._shareCopied;
                    o._announcement.Value = o._shareCopied ? "Project link copied" : "Share ready";
                    o.BumpChrome();
                },
                Children =
                [
                    BlockParts.Glyph(o._shareCopied ? ArcIcons.Check : ArcIcons.Share2, "size-3.5"),
                    new UIText(o._shareCopied ? "Copied" : "Share"),
                ],
            };

            var newTaskBtn = new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => o.CreateNewTask(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                    new UIText("New task"),
                ],
            };

            var detailsToggleBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                AriaLabel = "Toggle project details",
                OnClick = _ =>
                {
                    o._compactDetailsOpen = !o._compactDetailsOpen;
                    o._compactSidebarOpen = false;
                    o.BumpOverlay();
                },
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
            };
            detailsToggleBtn.Attributes["type"] = "button";
            detailsToggleBtn.Attributes["data-slot"] = "arc-project-details-toggle";

            var teamItems = new List<(string Name, string? Src)>(proj.TeamIds.Count);
            for (int i = 0; i < proj.TeamIds.Count; i++)
            {
                teamItems.Add((o.PersonName(proj.TeamIds[i]), null));
            }
            var teamGroup = new Div
            {
                Class = "hidden @[1180px]:inline-flex! items-center mr-1",
                Children =
                [
                    new AvatarGroup
                    {
                        Items = teamItems,
                        Max = 4,
                        Size = ControlSize.Small,
                    },
                ],
            };

            var topRow = new Div
            {
                Class = "flex items-center justify-between gap-2 px-4 @[840px]:px-6! pt-3 pb-2 flex-wrap min-w-0 overflow-hidden",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5 min-w-0 flex-wrap", Children = crumbChildren },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 shrink-0 flex-wrap",
                        Children =
                        [
                            teamGroup,
                            new Div { Class = "@[1080px]:hidden! shrink-0", Children = [detailsToggleBtn] },
                            shareBtn,
                            newTaskBtn,
                        ],
                    },
                ],
            };

            // Official View Tabs: Overview, Tasks (with live count), Activity, Projects
            var tabsRow = new Div
            {
                Class = "flex items-center gap-1 px-4 @[840px]:px-6! pb-2.5 overflow-x-auto min-w-0",
                Role = Role.TabList,
                AriaLabel = "Project views",
                Children =
                [
                    BuildTabButton("Overview", "overview", o._activeView == "overview", () => o.SetView("overview"), null),
                    BuildTabButton("Tasks", "tasks", o._activeView == "tasks", () => o.SetView("tasks"), UIText.Bind(() => OpenTasksCountText.Value)),
                    BuildTabButton("Activity", "activity", o._activeView == "activity", () => o.SetView("activity"), null),
                    BuildTabButton("Projects", "projects", o._activeView == "projects", () => o.SetView("projects"), null),
                ],
            };

            var header = new Div
            {
                Class = "flex flex-col border-b border-border bg-surface shrink-0 min-w-0 overflow-hidden",
                Children = [topRow, tabsRow],
            };
            header.Attributes["data-slot"] = "arc-project-header";
            return header;
        }

        private static UIButton BuildTabButton(string label, string id, bool active, Action onClick, Node? countNode)
        {
            var children = new NodeList { new UIText(label) };
            if (countNode is not null)
            {
                children.Add(new Span
                {
                    Class = "ml-1 text-[11px] text-muted tabular-nums font-normal",
                    Children = [countNode],
                });
            }

            var btn = new UIButton
            {
                Role = Role.Tab,
                Class = active
                    ? "inline-flex h-8 items-center rounded-[8px] bg-surface-muted px-3 text-xs font-medium text-foreground cursor-pointer outline-none"
                    : "inline-flex h-8 items-center rounded-[8px] px-3 text-xs font-medium text-secondary hover:bg-surface-muted/60 hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => onClick(),
                Children = children,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-tab"] = id;
            btn.Attributes["aria-selected"] = active ? "true" : "false";
            return btn;
        }
    }

    /// <summary>Isolated right side panel: renders Task Detail Drawer when a task is open, or Project Team &amp; Links panel.</summary>
    private sealed partial class RightPanelLeaf : Component
    {
        private readonly State<string> _subtaskDraft = new("");
        private readonly State<string> _commentDraft = new("");

        public ProjectBoard Owner { get; set; } = null!;
        public State<int> PanelVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = PanelVersion.Value;
            var o = Owner;
            var task = o.FindTask(o._selectedTaskId);

            if (task is not null)
            {
                return BuildTaskDetailDrawer(o, task);
            }

            return BuildProjectDetailsPanel(o);
        }

        private Div BuildTaskDetailDrawer(ProjectBoard o, ProjectBoardTask task)
        {
            var proj = o.FindProject(task.ProjectId);
            var milestones = o.GetProjectMilestones(task.ProjectId);
            var comments = o.GetTaskComments(task.Id);
            var subtasks = task.Subtasks ?? Array.Empty<ProjectBoardSubtask>();
            int doneSubs = 0;
            for (int i = 0; i < subtasks.Count; i++)
                if (subtasks[i].Done) doneSubs++;

            // Top bar: Back button + project breadcrumb + Task ID
            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Close task details",
                OnClick = _ => o.CloseTask(),
                Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["data-slot"] = "arc-project-drawer-close";

            var topBar = new Div
            {
                Class = "flex items-center gap-2 pb-2 text-xs text-muted",
                Children =
                [
                    closeBtn,
                    new Span { Class = "truncate font-medium text-secondary", Children = [new UIText(proj?.Name ?? "Project")] },
                    new Span { Class = "ml-auto shrink-0 font-mono text-[11px] tabular-nums", Children = [new UIText(task.Id)] },
                ],
            };

            // Title input + Stage toggle
            string taskId = task.Id;
            bool isDone = string.Equals(task.Stage, "Done", StringComparison.Ordinal);
            var titleRow = new Div
            {
                Class = "flex items-center gap-2 pb-3",
                Children =
                [
                    new UIButton
                    {
                        Class = isDone
                            ? "inline-flex size-7 shrink-0 items-center justify-center rounded-pill bg-success text-background cursor-pointer"
                            : "inline-flex size-7 shrink-0 items-center justify-center rounded-pill border border-border-strong text-secondary hover:border-foreground cursor-pointer",
                        AriaLabel = isDone ? "Reopen task" : "Complete task",
                        OnClick = _ => o.ToggleTaskDone(taskId),
                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5")],
                    },
                    new ArcInput
                    {
                        Value = task.Title,
                        Size = ControlSize.Small,
                        Variant = FieldVariant.Ghost,
                        Class = "font-medium text-foreground",
                        ValueChanged = v => o.UpdateTask(taskId, title: v),
                    },
                ],
            };

            // Stage switcher pills
            var stageBtns = new NodeList();
            for (int i = 0; i < AllStages.Count; i++)
            {
                string st = AllStages[i];
                bool active = string.Equals(task.Stage, st, StringComparison.Ordinal);
                stageBtns.Add(BuildMiniOption(st, active, () => o.SetTaskStage(taskId, st)));
            }

            // Priority switcher pills
            var prioBtns = new NodeList();
            for (int i = 0; i < AllPriorities.Count; i++)
            {
                string pr = AllPriorities[i];
                bool active = string.Equals(task.Priority, pr, StringComparison.Ordinal);
                prioBtns.Add(BuildMiniOption(pr, active, () => o.UpdateTask(taskId, priority: pr)));
            }

            // Assignee switcher (cycle / list)
            var teamIds = proj?.TeamIds ?? [task.AssigneeId];
            var assigneeBtns = new NodeList();
            for (int i = 0; i < Math.Min(4, teamIds.Count); i++)
            {
                string pid = teamIds[i];
                bool active = string.Equals(task.AssigneeId, pid, StringComparison.Ordinal);
                string firstName = o.PersonName(pid).Split(' ')[0];
                assigneeBtns.Add(BuildMiniOption(firstName, active, () => o.UpdateTask(taskId, assigneeId: pid)));
            }

            // Milestone switcher
            var msBtns = new NodeList();
            for (int i = 0; i < Math.Min(3, milestones.Count); i++)
            {
                var ms = milestones[i];
                bool active = string.Equals(task.MilestoneId, ms.Id, StringComparison.Ordinal);
                string mid = ms.Id;
                msBtns.Add(BuildMiniOption(ms.Name, active, () => o.UpdateTask(taskId, milestoneId: mid)));
            }

            var fields = new Div
            {
                Class = "flex flex-col gap-2.5 pb-3 border-b border-border-subtle",
                Children =
                [
                    BuildFieldRow("Status", stageBtns),
                    BuildFieldRow("Priority", prioBtns),
                    BuildFieldRow("Assignee", assigneeBtns),
                    milestones.Count > 0 ? BuildFieldRow("Milestone", msBtns) : new Div(),
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new Span { Class = "text-muted", Children = [new UIText("Due")] },
                            new Span
                            {
                                Class = IsOverdue(task) ? "font-medium text-danger tabular-nums" : "text-foreground tabular-nums",
                                Children = [new UIText(FormatShortDate(task.DueDate) + (IsOverdue(task) ? " \u00B7 overdue" : ""))],
                            },
                        ],
                    },
                ],
            };

            // Description editor
            var descSection = new Div
            {
                Class = "flex flex-col gap-1.5 py-3 border-b border-border-subtle",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-muted", Children = [new UIText("Description")] },
                    new ArcTextarea
                    {
                        Value = task.Description ?? "",
                        Placeholder = "Add a description...",
                        Rows = 3,
                        Class = "text-xs",
                        ValueChanged = v => o.UpdateTask(taskId, description: v),
                    },
                ],
            };

            // Subtasks checklist
            var subList = new NodeList();
            for (int i = 0; i < subtasks.Count; i++)
            {
                var sub = subtasks[i];
                string sid = sub.Id;
                subList.Add(new ArcCheckbox
                {
                    Label = sub.Label,
                    Checked = sub.Done,
                    OnCheckedChange = _ => o.ToggleSubtask(taskId, sid),
                    Class = sub.Done ? "opacity-65" : null,
                });
            }

            string subDraftVal = _subtaskDraft.Value;
            Action submitSubtask = () =>
            {
                string trimmed = _subtaskDraft.Peek().Trim();
                if (trimmed.Length == 0) return;
                _subtaskDraft.Value = "";
                o.AddSubtask(taskId, trimmed);
            };

            var subtaskSection = new Div
            {
                Class = "flex flex-col gap-2 py-3 border-b border-border-subtle",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground", Children = [new UIText("Subtasks")] },
                            new Span
                            {
                                Class = "text-muted tabular-nums",
                                Children = [new UIText(string.Format(CultureInfo.InvariantCulture, "{0} of {1}", doneSubs, subtasks.Count))],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1.5", Children = subList },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 pt-1",
                        Children =
                        [
                            new ArcInput
                            {
                                Value = subDraftVal,
                                Placeholder = "Add a subtask",
                                Size = ControlSize.Small,
                                ValueChanged = v => _subtaskDraft.Value = v,
                                OnSubmit = _ => submitSubtask(),
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Disabled = string.IsNullOrWhiteSpace(subDraftVal),
                                OnClick = _ => submitSubtask(),
                                Children = [new UIText("Add")],
                            },
                        ],
                    },
                ],
            };

            // Comments thread + composer
            var threadNodes = new NodeList();
            for (int i = 0; i < comments.Count; i++)
            {
                var c = comments[i];
                string author = string.Equals(c.ActorId, CurrentUserId, StringComparison.Ordinal) ? "You" : o.PersonName(c.ActorId);
                string when = c.Day == TodayIso ? c.Time : FormatShortDate(c.Day);
                threadNodes.Add(new Div
                {
                    Class = "flex items-start gap-2 py-1.5",
                    Children =
                    [
                        new Avatar { Name = o.PersonName(c.ActorId), Size = ControlSize.Small, Class = "size-6 text-[10px] mt-0.5" },
                        new Div
                        {
                            Class = "flex-1 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-baseline gap-1.5 text-xs",
                                    Children =
                                    [
                                        new Span { Class = "font-medium text-foreground", Children = [new UIText(author)] },
                                        new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(when)] },
                                    ],
                                },
                                new Div { Class = "mt-0.5 text-xs text-secondary leading-relaxed", Children = [new UIText(c.Body ?? "")] },
                            ],
                        },
                    ],
                });
            }

            string commentDraftVal = _commentDraft.Value;
            Action submitComment = () =>
            {
                string trimmed = _commentDraft.Peek().Trim();
                if (trimmed.Length == 0) return;
                _commentDraft.Value = "";
                o.AddComment(taskId, trimmed);
            };

            var commentSection = new Div
            {
                Class = "flex flex-col gap-2 pt-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs",
                        Children =
                        [
                            new Span { Class = "font-medium text-foreground", Children = [new UIText("Comments")] },
                            new Span { Class = "text-muted tabular-nums", Children = [new UIText(comments.Count.ToString(CultureInfo.InvariantCulture))] },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-1", Children = threadNodes },
                    new ArcTextarea
                    {
                        Value = commentDraftVal,
                        Placeholder = "Leave a comment...",
                        Rows = 2,
                        Class = "text-xs",
                        ValueChanged = v => _commentDraft.Value = v,
                    },
                    new Div
                    {
                        Class = "flex justify-end",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                Disabled = string.IsNullOrWhiteSpace(commentDraftVal),
                                OnClick = _ => submitComment(),
                                Children =
                                [
                                    BlockParts.Glyph(ArcIcons.Send, "size-3"),
                                    new UIText("Comment"),
                                ],
                            },
                        ],
                    },
                ],
            };

            var drawer = new Div
            {
                Class = "absolute top-0 right-0 bottom-0 z-20 flex w-[312px] max-w-full flex-col overflow-y-auto border-l border-border bg-surface p-4 shadow-floating",
                Children = [topBar, titleRow, fields, descSection, subtaskSection, commentSection],
            };
            drawer.Attributes["data-slot"] = "arc-project-task-drawer";
            return drawer;
        }

        private static Div BuildProjectDetailsPanel(ProjectBoard o)
        {
            var panel = new Div
            {
                Class = "hidden @[1080px]:flex! w-[288px] shrink-0 flex-col overflow-y-auto border-l border-border bg-surface p-4",
                Children = BuildProjectDetailsSections(o),
            };
            panel.Attributes["data-slot"] = "arc-project-details-panel";
            return panel;
        }

        public static NodeList BuildProjectDetailsSections(ProjectBoard o)
        {
            var proj = o.FindProject(o._activeProjectId) ?? o._projects[0];
            var projTasks = o.GetProjectTasks(proj.Id);

            int maxOpen = 1;
            var loads = new List<(string Id, int Open)>(proj.TeamIds.Count);
            for (int i = 0; i < proj.TeamIds.Count; i++)
            {
                string pid = proj.TeamIds[i];
                int open = 0;
                for (int t = 0; t < projTasks.Count; t++)
                {
                    if (string.Equals(projTasks[t].AssigneeId, pid, StringComparison.Ordinal)
                        && !string.Equals(projTasks[t].Stage, "Done", StringComparison.Ordinal))
                    {
                        open++;
                    }
                }
                if (open > maxOpen) maxOpen = open;
                loads.Add((pid, open));
            }

            var teamRows = new NodeList();
            for (int i = 0; i < loads.Count; i++)
            {
                var (pid, open) = loads[i];
                bool filtered = string.Equals(o._personFilterId, pid, StringComparison.Ordinal);
                double frac = open / (double)maxOpen;
                string barPct = (frac * 100.0).ToString("0.#", CultureInfo.InvariantCulture) + "%";

                var fill = new Div { Class = "h-full rounded-pill bg-secondary" };
                fill.Style = "width: " + barPct;

                var rowBtn = new UIButton
                {
                    Class = filtered
                        ? "flex w-full items-center gap-2.5 rounded-[9px] bg-surface-muted px-2 py-1.5 text-left cursor-pointer outline-none"
                        : "flex w-full items-center gap-2.5 rounded-[9px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
                    OnClick = _ => o.SetPersonFilter(pid),
                    Children =
                    [
                        new Avatar { Name = o.PersonName(pid), Size = ControlSize.Small, Class = "size-7 text-[11px]" },
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span
                                {
                                    Class = "text-xs font-medium text-foreground truncate",
                                    Children = [new UIText(o.PersonName(pid) + (pid == proj.LeadId ? " \u00B7 lead" : ""))],
                                },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(o.PersonRole(pid))] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "h-1 w-10 overflow-hidden rounded-pill bg-surface-muted",
                                    Children = [fill],
                                },
                                new Span { Class = "w-3 text-right text-[11px] text-secondary tabular-nums", Children = [new UIText(open.ToString(CultureInfo.InvariantCulture))] },
                            ],
                        },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-project-team-member";
                rowBtn.Attributes["aria-pressed"] = filtered ? "true" : "false";
                teamRows.Add(rowBtn);
            }

            var sections = new NodeList
            {
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between px-2 pb-1 text-xs",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground", Children = [new UIText("Team")] },
                                new Span { Class = "text-muted tabular-nums", Children = [new UIText(proj.TeamIds.Count.ToString(CultureInfo.InvariantCulture))] },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = teamRows },
                    ],
                },
            };

            if (proj.Links.Count > 0)
            {
                var linkNodes = new NodeList();
                for (int i = 0; i < proj.Links.Count; i++)
                {
                    var lnk = proj.Links[i];
                    string urlKey = lnk.Url;
                    bool copied = string.Equals(o._copiedLinkKey, urlKey, StringComparison.Ordinal);
                    string toolBadgeClass = lnk.Tool switch
                    {
                        "figma" => "bg-danger/15 text-danger",
                        "stripe" => "bg-accent/15 text-accent",
                        _ => "bg-foreground/10 text-foreground",
                    };
                    string toolLetter = lnk.Tool switch
                    {
                        "figma" => "F",
                        "stripe" => "S",
                        _ => "G",
                    };

                    var lnkBtn = new UIButton
                    {
                        Class = "flex w-full items-center gap-2.5 rounded-[9px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
                        OnClick = _ =>
                        {
                            o._copiedLinkKey = urlKey;
                            o._announcement.Value = "Copied link to " + lnk.Label;
                            o.BumpPanel();
                        },
                        Children =
                        [
                            new Span
                            {
                                Class = BlockParts.Cn("flex size-6 shrink-0 items-center justify-center rounded-[6px] text-[11px] font-semibold", toolBadgeClass),
                                Children = [new UIText(toolLetter)],
                            },
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(lnk.Label)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(lnk.Detail)] },
                                ],
                            },
                            new Span
                            {
                                Class = copied ? "text-[11px] font-medium text-success shrink-0" : "text-muted shrink-0",
                                Children = [copied ? new UIText("Copied") : BlockParts.Glyph(ArcIcons.Copy, "size-3.5")],
                            },
                        ],
                    };
                    lnkBtn.Attributes["type"] = "button";
                    linkNodes.Add(lnkBtn);
                }

                sections.Add(new Div
                {
                    Class = "flex flex-col gap-1.5 pt-4 mt-4 border-t border-border-subtle",
                    Children =
                    [
                        new Div
                        {
                            Class = "px-2 pb-1 text-xs font-medium text-foreground",
                            Children = [new UIText("Links")],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = linkNodes },
                    ],
                });
            }

            return sections;
        }

        private static Div BuildFieldRow(string label, NodeList options) => new()
        {
            Class = "flex flex-col gap-1",
            Children =
            [
                new Span { Class = "text-[11px] text-muted", Children = [new UIText(label)] },
                new Div { Class = "flex flex-wrap gap-1", Children = options },
            ],
        };

        private static UIButton BuildMiniOption(string label, bool active, Action onClick)
        {
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-6 items-center rounded-[6px] border border-foreground bg-foreground px-2 text-[11px] font-medium text-background cursor-pointer"
                    : "inline-flex h-6 items-center rounded-[6px] border border-border bg-surface px-2 text-[11px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }
    }

    /// <summary>Compact container slide-over drawer overlay for Projects sidebar (&lt;840px) and Team/Links panel (&lt;1080px).</summary>
    private sealed partial class CompactOverlayLeaf : Component
    {
        public ProjectBoard Owner { get; set; } = null!;
        public State<int> OverlayVersion { get; set; } = null!;
        public State<int> ChromeVersion { get; set; } = null!;
        public State<int> PanelVersion { get; set; } = null!;
        public State<string> MyTasksCountText { get; set; } = null!;
        public State<string> InboxCountText { get; set; } = null!;

        protected override Node Build()
        {
            _ = OverlayVersion.Value;
            var o = Owner;
            if (!o._compactSidebarOpen && !o._compactDetailsOpen)
            {
                return new Div { Class = "hidden" };
            }

            if (o._compactSidebarOpen)
            {
                _ = ChromeVersion.Value;
                var drawer = new Div
                {
                    Class = "flex w-[244px] max-w-[85%] h-full shrink-0 flex-col border-r border-border bg-surface shadow-floating",
                    OnClick = e => e.StopPropagation(),
                    Children = SidebarLeaf.BuildSidebarSections(o, MyTasksCountText, InboxCountText, onClose: () =>
                    {
                        o._compactSidebarOpen = false;
                        o.BumpOverlay();
                    }),
                };
                return new Div
                {
                    Class = "absolute inset-0 z-30 flex bg-scrim/40 @[840px]:hidden!",
                    OnClick = _ =>
                    {
                        o._compactSidebarOpen = false;
                        o.BumpOverlay();
                    },
                    Children = [drawer],
                };
            }

            _ = PanelVersion.Value;
            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                AriaLabel = "Close project details",
                OnClick = _ =>
                {
                    o._compactDetailsOpen = false;
                    o.BumpOverlay();
                },
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";

            var bodyNodes = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between pb-3 mb-2 border-b border-border-subtle",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Project details")] },
                        closeBtn,
                    ],
                },
            };
            bodyNodes.AddRange(RightPanelLeaf.BuildProjectDetailsSections(o));

            var detailsDrawer = new Div
            {
                Class = "flex w-[288px] max-w-[85%] h-full shrink-0 flex-col overflow-y-auto border-l border-border bg-surface p-4 shadow-floating",
                OnClick = e => e.StopPropagation(),
                Children = bodyNodes,
            };
            return new Div
            {
                Class = "absolute inset-0 z-30 flex justify-end bg-scrim/40 @[1080px]:hidden!",
                OnClick = _ =>
                {
                    o._compactDetailsOpen = false;
                    o.BumpOverlay();
                },
                Children = [detailsDrawer],
            };
        }
    }

    // ----------------------------------------------------------------- Internal Value Types

    private enum HitKind : byte
    {
        None = 0,
        Task,
        StageBtn,
        Grip,
        Milestone,
        StageHeader,
        StatusPill,
        Chip,
        ActivityRow,
        ProjectRow,
    }

    private readonly record struct MilestoneStats(int Total, int Done, int Open, double Share, bool Complete);
    private readonly record struct MilestoneHit(Rect Bounds, string MilestoneId);
    private readonly record struct StageHeaderHit(Rect Bounds, string Stage);
    private readonly record struct TaskRowHit(Rect RowBounds, Rect GripBounds, Rect StageButtonBounds, string TaskId, string Stage);
    private readonly record struct ActivityRowHit(Rect Bounds, string ActivityId, string TaskId);
    private readonly record struct ProjectRowHit(Rect Bounds, string ProjectId);
    private readonly record struct ActionChipHit(Rect Bounds, string ActionKey);
    private readonly record struct AvatarColors(Color Bg, Color Fg, string Initials);
    private readonly record struct TextCacheKey(string Text, int SizeTenths, FontWeight Weight, bool Tabular, int WidthBucket, int MaxLines, bool Ellipsis);

    // ----------------------------------------------------------------- Official Arc UI Default Dataset

    private static ProjectBoardPerson[] CreateDefaultPeople() =>
    [
        new("emma-collins", "Emma Collins", "Product designer"),
        new("marcus-johnson", "Marcus Johnson", "Frontend engineer"),
        new("jasmine-brooks", "Jasmine Brooks", "Design lead"),
        new("olivia-bennett", "Olivia Bennett", "Platform engineer"),
        new("sofia-ramirez", "Sofia Ramirez", "Operations lead"),
        new("ryan-sullivan", "Ryan Sullivan", "Account executive"),
        new("hannah-walsh", "Hannah Walsh", "Customer success"),
        new("chloe-nguyen", "Chloe Nguyen", "Data analyst"),
        new("ava-mitchell", "Ava Mitchell", "Marketing manager"),
        new("daniel-kim", "Daniel Kim", "Backend engineer"),
        new("jordan-reyes", "Jordan Reyes", "Support specialist"),
        new("mateo-alvarez", "Mateo Alvarez", "Mobile engineer"),
        new("tyler-hayes", "Tyler Hayes", "Sales lead"),
        new("andre-williams", "Andre Williams", "Finance partner"),
        new("nathan-cole", "Nathan Cole", "Engineering manager"),
        new("diane-foster", "Diane Foster", "Chief operating officer"),
    ];

    private static ProjectBoardProject[] CreateDefaultProjects() =>
    [
        new(
            "checkout",
            "Checkout redesign",
            "teal",
            "jasmine-brooks",
            "On track",
            "2026-09-29",
            "2026-12-12",
            "One page checkout with saved cards, wallets and address autocomplete. The goal is 4% more completed orders by launch.",
            ["jasmine-brooks", "emma-collins", "marcus-johnson", "daniel-kim", "chloe-nguyen", "hannah-walsh"],
            [
                new("figma", "Checkout v4 flows", "Edited 2 hours ago", "https://figma.com/file/tidewater-checkout-v4"),
                new("github", "tidewater/web-checkout", "3 open pull requests", "https://github.com/tidewater/web-checkout"),
                new("stripe", "Payment Element", "Test mode, 1,248 payments", "https://dashboard.stripe.com/test/payments"),
            ]),
        new(
            "mobile",
            "Mobile app 3.0",
            "violet",
            "mateo-alvarez",
            "At risk",
            "2026-10-05",
            "2027-01-22",
            "Offline drafts, a faster composer and push settings per channel for iOS and Android.",
            ["mateo-alvarez", "emma-collins", "olivia-bennett", "nathan-cole", "ava-mitchell"],
            [
                new("figma", "Mobile 3.0 composer", "Edited yesterday", "https://figma.com/file/tidewater-mobile-3"),
                new("github", "tidewater/mobile", "5 open pull requests", "https://github.com/tidewater/mobile"),
            ]),
        new(
            "api",
            "Partner API",
            "sky",
            "olivia-bennett",
            "On track",
            "2026-08-17",
            "2026-11-27",
            "A public REST API with OAuth apps, signed webhooks and usage based rate limits for partners.",
            ["olivia-bennett", "daniel-kim", "marcus-johnson", "nathan-cole"],
            [
                new("github", "tidewater/partner-api", "2 open pull requests", "https://github.com/tidewater/partner-api"),
                new("stripe", "Usage records", "Metered billing", "https://dashboard.stripe.com/test/billing/meters"),
            ]),
        new(
            "brand",
            "Brand refresh",
            "amber",
            "ava-mitchell",
            "Paused",
            "2026-09-14",
            "2027-01-29",
            "A new logo, type and colour system, then a rollout across the site and the product.",
            ["ava-mitchell", "jasmine-brooks", "emma-collins"],
            [
                new("figma", "Brand directions", "Edited Nov 10", "https://figma.com/file/tidewater-brand"),
            ]),
    ];

    private static ProjectBoardMilestone[] CreateDefaultMilestones() =>
    [
        new("chk-research", "checkout", "Research and audit", "2026-10-09"),
        new("chk-payment", "checkout", "Payment step", "2026-10-30"),
        new("chk-address", "checkout", "Address autocomplete", "2026-11-20"),
        new("chk-beta", "checkout", "Beta at 10% traffic", "2026-12-03"),
        new("chk-ga", "checkout", "General availability", "2026-12-12"),
        new("mob-composer", "mobile", "Composer prototype", "2026-10-23"),
        new("mob-offline", "mobile", "Offline drafts", "2026-11-20"),
        new("mob-push", "mobile", "Push settings", "2026-12-11"),
        new("mob-release", "mobile", "Store release", "2027-01-22"),
        new("api-oauth", "api", "OAuth apps", "2026-09-25"),
        new("api-webhooks", "api", "Webhooks", "2026-10-23"),
        new("api-limits", "api", "Rate limits", "2026-11-20"),
        new("api-docs", "api", "Public docs", "2026-11-27"),
        new("brd-mood", "brand", "Moodboards", "2026-10-16"),
        new("brd-logo", "brand", "Logo and type", "2026-11-27"),
        new("brd-site", "brand", "Site rollout", "2027-01-29"),
    ];

    private static ProjectBoardSubtask[] MakeSubs(string taskId, params (string Label, bool Done)[] items)
    {
        var arr = new ProjectBoardSubtask[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            arr[i] = new ProjectBoardSubtask(taskId + "-" + i.ToString(CultureInfo.InvariantCulture), items[i].Label, items[i].Done);
        }
        return arr;
    }

    private static ProjectBoardTask[] CreateDefaultTasks() =>
    [
        new("CHK-137", "checkout", "chk-address", "Design states for unmatched addresses", "In progress", "emma-collins", "2026-11-12", "High",
            "Cover no match, partial match and a manual entry fallback. Keep the field focused while suggestions change.",
            MakeSubs("CHK-137", ("No match state", true), ("Partial match with a correction", true), ("Manual entry after two misses", false), ("Mobile keyboard layout", false))),
        new("CHK-135", "checkout", "chk-address", "Autocomplete field with keyboard support", "In progress", "marcus-johnson", "2026-11-14", "Urgent",
            "Combobox pattern with arrow keys, Enter to accept and Escape to keep typed text.",
            MakeSubs("CHK-135", ("Combobox semantics", true), ("Debounced lookup", true), ("Highlight matched text", false))),
        new("CHK-132", "checkout", "chk-address", "Address lookup service behind a feature flag", "Review", "daniel-kim", "2026-11-13", "High",
            "Proxy the provider through our API so keys stay on the server. Flag: checkout_address_lookup."),
        new("CHK-141", "checkout", "chk-address", "Copy for address errors and hints", "Review", "emma-collins", "2026-11-10", "Medium"),
        new("CHK-139", "checkout", "chk-address", "Validate postcodes for the UK, Germany and Switzerland", "Planned", "daniel-kim", "2026-11-18", "Medium"),
        new("CHK-144", "checkout", "chk-address", "Track the autocomplete accept rate", "Planned", "chloe-nguyen", "2026-11-19", "Low"),
        new("CHK-130", "checkout", "chk-address", "Pick an address data provider", "Done", "jasmine-brooks", "2026-11-03", "High"),
        new("CHK-138", "checkout", "chk-address", "Remove the legacy address form", "Done", "marcus-johnson", "2026-11-06", "Low"),
        new("CHK-150", "checkout", "chk-beta", "Rollout plan and kill switch", "Planned", "jasmine-brooks", "2026-11-26", "High"),
        new("CHK-152", "checkout", "chk-beta", "Dashboard for beta conversion", "Planned", "chloe-nguyen", "2026-11-27", "Medium"),
        new("CHK-157", "checkout", "chk-beta", "Load test payment intents at three times peak", "Planned", "daniel-kim", "2026-12-01", "High"),
        new("CHK-155", "checkout", "chk-beta", "Support macros for checkout questions", "Planned", "hannah-walsh", "2026-12-02", "Low"),
        new("CHK-161", "checkout", "chk-ga", "Launch notes and help center article", "Planned", "hannah-walsh", "2026-12-09", "Medium"),
        new("CHK-163", "checkout", "chk-ga", "Remove the old checkout route", "Planned", "marcus-johnson", "2026-12-11", "Low"),
        new("CHK-118", "checkout", "chk-payment", "Card form with the Stripe Payment Element", "Done", "marcus-johnson", "2026-10-23", "High"),
        new("CHK-121", "checkout", "chk-payment", "Save cards for signed in customers", "Done", "daniel-kim", "2026-10-28", "High"),
        new("CHK-126", "checkout", "chk-payment", "Apple Pay and Google Pay buttons", "Done", "marcus-johnson", "2026-10-30", "Medium"),
        new("CHK-101", "checkout", "chk-research", "Audit drop-off in the current funnel", "Done", "chloe-nguyen", "2026-10-02", "High"),
        new("CHK-104", "checkout", "chk-research", "Interview eight customers who left a cart", "Done", "emma-collins", "2026-10-07", "Medium"),
        new("CHK-109", "checkout", "chk-research", "Benchmark five competitor checkouts", "Done", "jasmine-brooks", "2026-10-09", "Low"),
        new("MOB-221", "mobile", "mob-offline", "Draft storage with conflict resolution", "In progress", "mateo-alvarez", "2026-11-14", "Urgent",
            null, MakeSubs("MOB-221", ("SQLite schema", true), ("Merge rules for edits on two devices", false), ("Conflict dialog", false))),
        new("MOB-224", "mobile", "mob-offline", "Sync queue for flaky networks", "In progress", "olivia-bennett", "2026-11-17", "High"),
        new("MOB-226", "mobile", "mob-offline", "Offline banner and retry states", "Review", "emma-collins", "2026-11-11", "Medium"),
        new("MOB-230", "mobile", "mob-push", "Push settings per channel API", "Planned", "olivia-bennett", "2026-11-30", "Medium"),
        new("MOB-233", "mobile", "mob-push", "Settings screen design", "Planned", "emma-collins", "2026-12-04", "Medium"),
        new("MOB-240", "mobile", "mob-release", "App Store screenshots and copy", "Planned", "ava-mitchell", "2027-01-12", "Low"),
        new("MOB-242", "mobile", "mob-release", "Release checklist and phased rollout", "Planned", "nathan-cole", "2027-01-18", "High"),
        new("MOB-210", "mobile", "mob-composer", "Composer prototype in SwiftUI", "Done", "mateo-alvarez", "2026-10-20", "High"),
        new("MOB-214", "mobile", "mob-composer", "Usability test the new composer", "Done", "emma-collins", "2026-10-23", "Medium"),
        new("API-320", "api", "api-limits", "Usage based rate limits", "In progress", "daniel-kim", "2026-11-16", "Urgent"),
        new("API-330", "api", "api-docs", "Reference docs from the OpenAPI spec", "In progress", "marcus-johnson", "2026-11-24", "Medium"),
        new("API-323", "api", "api-limits", "Rate limit headers and 429 guidance", "Review", "olivia-bennett", "2026-11-13", "High"),
        new("API-327", "api", "api-limits", "Report usage to Stripe metering", "Planned", "daniel-kim", "2026-11-20", "Medium"),
        new("API-334", "api", "api-docs", "Partner onboarding guide", "Planned", "nathan-cole", "2026-11-26", "Low"),
        new("API-301", "api", "api-oauth", "OAuth app registration", "Done", "olivia-bennett", "2026-09-18", "High"),
        new("API-305", "api", "api-oauth", "Scopes and consent screen", "Done", "marcus-johnson", "2026-09-25", "Medium"),
        new("API-312", "api", "api-webhooks", "Webhook delivery with retries", "Done", "daniel-kim", "2026-10-16", "High"),
        new("API-315", "api", "api-webhooks", "Signing secrets for webhooks", "Done", "olivia-bennett", "2026-10-22", "Medium"),
        new("BRD-408", "brand", "brd-logo", "Logo refinements", "In progress", "jasmine-brooks", "2026-11-20", "Medium"),
        new("BRD-411", "brand", "brd-logo", "Type scale and licensing", "Planned", "emma-collins", "2026-11-25", "Low"),
        new("BRD-415", "brand", "brd-site", "Update the marketing site", "Planned", "ava-mitchell", "2027-01-20", "Medium"),
        new("BRD-401", "brand", "brd-mood", "Moodboards for three directions", "Done", "ava-mitchell", "2026-10-09", "Medium"),
        new("BRD-404", "brand", "brd-mood", "Pick a direction with leadership", "Done", "ava-mitchell", "2026-10-16", "High"),
    ];

    private static ProjectBoardActivity[] CreateDefaultActivity() =>
    [
        new("a-01", "mobile", "mateo-alvarez", "comment", "commented on", "MOB-226", null, null, null, "Emma, can the retry state keep the draft visible behind the banner?", TodayIso, "11:05", true, false),
        new("a-02", "checkout", "daniel-kim", "status", "moved", "CHK-132", null, "to Review", null, null, TodayIso, "10:42"),
        new("a-03", "checkout", "marcus-johnson", "code", "opened pull request", null, "#482 Address autocomplete field", null, "github", null, TodayIso, "10:15"),
        new("a-04", "checkout", "jasmine-brooks", "comment", "commented on", "CHK-137", null, null, null, "Let's show the manual form after two misses, not three. Pilot data backs it up.", TodayIso, "9:30", true, false),
        new("a-05", "checkout", "emma-collins", "design", "updated", null, "Checkout v4 flows", null, "figma", null, TodayIso, "9:02"),
        new("a-06", "api", "olivia-bennett", "status", "moved", "API-323", null, "to Review", null, null, TodayIso, "8:50"),
        new("a-07", "checkout", "marcus-johnson", "code", "requested your review on", null, "#482 Address autocomplete field", null, "github", null, TodayIso, "8:12", true, false),
        new("a-08", "checkout", "chloe-nguyen", "comment", "commented on", "CHK-144", null, null, null, "Baseline accept rate from the pilot is 61%. I'll add it to the beta dashboard.", "2026-11-11", "17:20"),
        new("a-09", "checkout", "daniel-kim", "code", "merged", null, "#477 Postcode service client", null, "github", null, "2026-11-11", "15:05"),
        new("a-10", "api", "daniel-kim", "comment", "commented on", "API-320", null, null, null, "Limits per app are live in staging. Burst is 50 requests, then 10 per second.", "2026-11-11", "14:30"),
        new("a-11", "checkout", "marcus-johnson", "comment", "commented on", "CHK-135", null, null, null, "Lookup is debounced at 150ms. Screen reader announces the result count now.", "2026-11-11", "12:10"),
        new("a-12", "mobile", "olivia-bennett", "status", "moved", "MOB-224", null, "to In progress", null, null, "2026-11-11", "11:40"),
        new("a-13", "checkout", "hannah-walsh", "task", "created", "CHK-155", null, null, null, null, "2026-11-11", "10:02"),
        new("a-14", "checkout", "jasmine-brooks", "task", "assigned you", "CHK-141", null, null, null, null, "2026-11-10", "16:45", true, true),
        new("a-15", "checkout", "marcus-johnson", "status", "completed", "CHK-138", null, null, null, null, "2026-11-10", "15:12"),
        new("a-16", "checkout", "daniel-kim", "comment", "commented on", "CHK-132", null, null, null, "Provider keys are in the vault. Flag is off for everyone but the team.", "2026-11-10", "11:31"),
        new("a-17", "brand", "ava-mitchell", "design", "updated", null, "Brand directions", null, "figma", null, "2026-11-10", "10:20"),
        new("a-18", "checkout", "jasmine-brooks", "comment", "commented on", "CHK-137", null, null, null, "Partial matches look great. Can we try the correction inline instead of a sheet?", "2026-11-10", "9:48"),
    ];
}
