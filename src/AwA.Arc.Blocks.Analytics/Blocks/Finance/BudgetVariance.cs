using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Reporting period descriptor for <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetPeriod(string Id, string Label, string Description, string Phrase);

/// <summary>Department owner identity shown on each department row in <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetOwner(string Name, string? Avatar = null);

/// <summary>Sub-line budget item revealed when expanding a department row in <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetLineItem(
    string Id,
    string Name,
    IReadOnlyDictionary<string, double> Budget,
    IReadOnlyDictionary<string, double> Actual);

/// <summary>Department budget vs actual spend record in <see cref="BudgetVariance"/>.</summary>
public sealed record BudgetDepartment(
    string Id,
    string Name,
    BudgetOwner Owner,
    IReadOnlyList<BudgetLineItem> Lines);

/// <summary>Semantic variance classification relative to the on-plan tolerance threshold.</summary>
public enum BudgetVarianceTone
{
    Plan,
    Over,
    Under,
}

/// <summary>
/// Finance budget vs actual variance block (1:1 port of official <c>uiarc.dev/components/blocks/budget-variance</c>):
/// <para>
/// Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands,
/// split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances,
/// Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row,
/// 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items,
/// keyboard navigation, responsive wide/narrow container layout, and a single retained <see cref="DrawingSurface"/>
/// delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.
/// </para>
/// </summary>
public sealed partial class BudgetVariance : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_chevronStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly double[] s_axisTickStops = [0.0, 0.5, 1.0];

    private const float WideBreakpoint = 720f;
    private const float CompactBreakpoint = 528f;
    private const float RowPadX = 12f;
    private const float AvatarDiameter = 28f;
    private const float AvatarGap = 12f;
    private const float LineNameIndent = AvatarDiameter + AvatarGap; // 40px
    private const float ColGap = 20f;
    private const float ActualColW = 84f;
    private const float BudgetColW = 84f;
    private const float VarianceColW = 112f;
    private const float ChevronColW = 16f;
    private const float WideHeadH = 22f;
    private const float NarrowHeadH = 22f;
    private const float WideTotalH = 66f;
    private const float NarrowTotalH = 92f;
    private const float TotalDividerGap = 7f; // 1px divider + 6px margin
    private const float WideDeptH = 60f;
    private const float NarrowDeptH = 86f;
    private const float WideLineH = 48f;
    private const float NarrowLineH = 68f;
    private const float PanelTopPad = 5f;    // 1px border + 4px pad
    private const float PanelBottomPad = 8f;
    private const float GroupGap = 2f;
    private const float LegendTopPad = 14f;
    private const float CloseDurationSec = 0.20f;
    private const double HoverRatePerSec = 14.0;

    /// <summary>Default reporting periods matching official Arc UI.</summary>
    public static IReadOnlyList<BudgetPeriod> DefaultPeriods { get; } =
    [
        new("month", "Month", "September 2026", "in September"),
        new("quarter", "Quarter", "Q3 2026, July to September", "in the third quarter"),
        new("ytd", "Year to date", "January to September 2026", "so far this year"),
    ];

    /// <summary>Default 7-department operating spend dataset matching official Arc UI.</summary>
    public static IReadOnlyList<BudgetDepartment> DefaultDepartments { get; } = CreateDefaultDepartments();

    private readonly State<string> _periodState = new("month");
    private readonly State<string> _periodDescription = new("September 2026");
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    private IReadOnlyList<BudgetDepartment>? _syncedDepartments;
    private IReadOnlyList<BudgetPeriod>? _syncedPeriods;
    private SegmentedOption[] _periodOptions = Array.Empty<SegmentedOption>();
    private (double Lower, double Upper) _syncedRanges;
    private double _syncedThreshold;
    private string _syncedCurrency = "$";

    private string _activePeriod = "month";
    private string? _expandedId;
    private double _scaleMax = 1.4;
    private RowAnim _totalAnim = new();
    private DeptAnim[] _deptAnims = Array.Empty<DeptAnim>();
    private Rect[] _deptHeaderRects = Array.Empty<Rect>();

    private int _hoveredDept = -1;
    private int _focusedDept = -1;
    private bool _surfaceFocused;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private bool _avatarPaletteDark;
    private bool _avatarPaletteInitialized;

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private float _lastLayoutWidth = -1f;
    private float _lastMeasuredHeight = -1f;
    private float _cachedNameColW = -1f;
    private bool _cachedWide;

    // Static label layout cache (shared across frames, zero per-frame shaping)
    private TextEngine? _lastTextEngine;
    private TextLayout? _lblDepartment;
    private TextLayout? _lblActual;
    private TextLayout? _lblBudget;
    private TextLayout? _lblVariance;
    private TextLayout? _lblTotalTitle;
    private TextLayout? _lblTotalDeptCount;
    private int _lblTotalDeptCountValue = -1;
    private TextLayout? _lblTick0;
    private TextLayout? _lblTick50;
    private TextLayout? _lblTick100;
    private TextLayout? _lblLegendActual;
    private TextLayout? _lblLegendBudget;
    private TextLayout? _lblLegendOver;
    private TextLayout? _lblLegendBand;
    private string? _lblLegendBandText;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int HoveredDepartmentIndex => _hoveredDept;
    internal int FocusedDepartmentIndex => _focusedDept;

    public BudgetVariance()
    {
        _paintDelegate = PaintTable;
        _measureDelegate = MeasureTable;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = _ => ClearHover();
        _pointerDownDelegate = HandlePointerDown;
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    /// <summary>Departments and their nested budget line items.</summary>
    public IReadOnlyList<BudgetDepartment> Departments { get; set; } = DefaultDepartments;

    /// <summary>Selectable reporting periods rendered in the header segmented switch.</summary>
    public IReadOnlyList<BudgetPeriod> Periods { get; set; } = DefaultPeriods;

    /// <summary>Initial reporting period ID. Falls back to the first item in <see cref="Periods"/>.</summary>
    public string? DefaultPeriod { get; set; }

    /// <summary>Initial expanded department ID (single-open accordion). Defaults to <c>"engineering"</c>.</summary>
    public string? DefaultExpanded { get; set; } = "engineering";

    /// <summary>Qualitative band boundaries as fractions of budget (default 0.90 and 1.10).</summary>
    public (double Lower, double Upper) Ranges { get; set; } = (0.9, 1.1);

    /// <summary>Absolute fractional variance below which a row is classified as on plan (default 0.005 = 0.5%).</summary>
    public double OnPlanThreshold { get; set; } = 0.005;

    /// <summary>Currency symbol prefix (default <c>"$"</c>).</summary>
    public string Currency { get; set; } = "$";

    /// <summary>Block heading title.</summary>
    public string Title { get; set; } = "Budget vs actual";

    /// <summary>Optional subtitle override; when null, shows the active period's description.</summary>
    public string? Description { get; set; }

    /// <summary>Invoked when the active reporting period changes.</summary>
    public Action<string>? OnPeriodChange { get; set; }

    /// <summary>Invoked when a department row expands or collapses (<c>(departmentId, isOpen)</c>).</summary>
    public Action<string, bool>? OnDepartmentToggle { get; set; }

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<BudgetVariance>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer card root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently active reporting period ID.</summary>
    public string ActivePeriod => _activePeriod;

    /// <summary>Currently expanded department ID, or null if all departments are collapsed.</summary>
    public string? ExpandedDepartmentId => _expandedId;

    /// <summary>Shared upper ratio bound used across all bullet charts and periods.</summary>
    public double ScaleMax => _scaleMax;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Switches the active reporting period and springs all bullet bars and numbers without rebuilding the block.</summary>
    public void SetPeriod(string periodId)
    {
        var periods = Periods ?? Array.Empty<BudgetPeriod>();
        BudgetPeriod? match = FindPeriod(periods, periodId);
        if (match is null || string.Equals(match.Id, _activePeriod, StringComparison.Ordinal))
        {
            return;
        }

        _activePeriod = match.Id;
        _periodState.Value = match.Id;
        _periodDescription.Value = match.Description;
        OnPeriodChange?.Invoke(match.Id);

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        UpdatePeriodTargets(animate);

        var totalMetrics = ComputeMetrics(_totalAnim.TargetBudget, _totalAnim.TargetActual, OnPlanThreshold);
        _announcement.Value = string.Concat(
            "Showing ",
            match.Description,
            ". ",
            BuildRowSummary("Total operating spend", totalMetrics, Currency, match.Phrase));

        if (animate)
        {
            EnsureLoop();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Toggles a department's expanded line items (single-open accordion) with zero VDOM rebuilds.</summary>
    public void ToggleDepartment(string departmentId)
    {
        int idx = FindDepartmentIndex(departmentId);
        if (idx < 0) return;

        string? prev = _expandedId;
        string? next = string.Equals(prev, departmentId, StringComparison.Ordinal) ? null : departmentId;
        _expandedId = next;

        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var anim = _deptAnims[i];
            bool shouldOpen = string.Equals(anim.Department.Id, next, StringComparison.Ordinal);
            double newTarget = shouldOpen ? 1.0 : 0.0;
            if (Math.Abs(anim.OpenTarget - newTarget) < 1e-6) continue;

            anim.OpenTarget = newTarget;
            if (!animate)
            {
                anim.OpenProgress = newTarget;
                anim.OpenVel = 0.0;
                anim.IsClosing = false;
            }
            else if (shouldOpen)
            {
                anim.IsClosing = false;
            }
            else
            {
                anim.IsClosing = true;
                anim.CloseStart = anim.OpenProgress;
                anim.CloseElapsed = 0.0;
                anim.OpenVel = 0.0;
            }
        }

        if (prev is not null && !string.Equals(prev, departmentId, StringComparison.Ordinal))
        {
            OnDepartmentToggle?.Invoke(prev, false);
        }
        bool isNowOpen = string.Equals(next, departmentId, StringComparison.Ordinal);
        OnDepartmentToggle?.Invoke(departmentId, isNowOpen);

        var dept = _deptAnims[idx].Department;
        _announcement.Value = (isNowOpen ? "Expanded " : "Collapsed ") + dept.Name + " budget lines.";

        if (animate)
        {
            EnsureLoop();
        }
        else
        {
            InvalidateSurfaceLayout();
        }
    }

    /// <summary>Returns the currently rendered bounding rectangle of a department row relative to the table surface (for testing/inspection).</summary>
    internal bool TryGetDepartmentRowRect(string departmentId, out Rect rect)
    {
        int idx = FindDepartmentIndex(departmentId);
        if (idx >= 0 && idx < _deptHeaderRects.Length)
        {
            rect = _deptHeaderRects[idx];
            return true;
        }
        rect = default;
        return false;
    }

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
        SyncInputs();

        var departments = _syncedDepartments ?? Array.Empty<BudgetDepartment>();
        string? customDesc = Description;

        var headingChildren = new NodeList(2)
        {
            new UIText(Title)
            {
                Class = "text-base font-medium text-foreground leading-snug tracking-tight",
            },
            UIText.Bind(() => customDesc ?? _periodDescription.Value)
                .WithClass("mt-0.5 text-sm text-muted tabular-nums"),
        };

        var headerChildren = new NodeList(2)
        {
            new Div
            {
                Class = "flex flex-col min-w-0 flex-1 basis-[240px]",
                Children = headingChildren,
            },
        };

        if (_periodOptions.Length > 1)
        {
            headerChildren.Add(new PeriodSwitchLeaf
            {
                Options = _periodOptions,
                PeriodState = _periodState,
                OnSelect = SetPeriod,
            });
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-start justify-between gap-x-6 gap-y-3",
            Children = headerChildren,
        };
        header.Attributes["data-slot"] = "arc-budget-variance-header";

        Node body;
        if (departments.Count == 0)
        {
            body = new UIText("No departments have a budget for this period yet. Add a budget line to compare it with actual spend.")
            {
                Class = "text-sm text-secondary",
            };
        }
        else
        {
            var surface = new DrawingSurface(_paintDelegate)
            {
                Ref = _surfaceRef,
                Measure = _measureDelegate,
                ClipToBounds = false,
                Class = "block w-full select-none outline-none",
                Style = "width: 100%;",
                TabIndex = 0,
                Role = Role.Region,
                AriaLabel = Title,
                OnPointerMove = _pointerMoveDelegate,
                OnPointerLeave = _pointerLeaveDelegate,
                OnPointerDown = _pointerDownDelegate,
                OnKeyDown = _keyDownDelegate,
                OnFocus = _focusDelegate,
                OnBlur = _blurDelegate,
            };
            surface.Attributes["data-slot"] = "arc-budget-variance-table";
            body = surface;
        }

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var inner = new Div
        {
            Class = "flex flex-col gap-5 px-5 pt-4 pb-5 min-w-0",
            Children = [header, body, announcer],
        };

        var root = new Div
        {
            Children = [inner],
        };
        return BlockParts.Style(
            root,
            "arc-block-budget-variance",
            "mx-auto w-full max-w-[1100px] min-w-0 rounded-[16px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Input sync & math

    private void SyncInputs()
    {
        var departments = Departments ?? Array.Empty<BudgetDepartment>();
        var periods = Periods ?? Array.Empty<BudgetPeriod>();
        var ranges = Ranges;
        double threshold = OnPlanThreshold;
        string currency = string.IsNullOrEmpty(Currency) ? "$" : Currency;

        bool dataChanged = !ReferenceEquals(_syncedDepartments, departments)
            || !ReferenceEquals(_syncedPeriods, periods)
            || _syncedRanges != ranges
            || Math.Abs(_syncedThreshold - threshold) > 1e-12
            || !string.Equals(_syncedCurrency, currency, StringComparison.Ordinal);

        if (_initialized && !dataChanged)
        {
            return;
        }

        _syncedDepartments = departments;
        _syncedPeriods = periods;
        _syncedRanges = ranges;
        _syncedThreshold = threshold;
        _syncedCurrency = currency;

        _periodOptions = new SegmentedOption[periods.Count];
        for (int i = 0; i < periods.Count; i++)
        {
            _periodOptions[i] = new SegmentedOption(periods[i].Id, periods[i].Label);
        }

        if (!_initialized)
        {
            var initialPeriod = (DefaultPeriod is not null ? FindPeriod(periods, DefaultPeriod) : null)
                ?? (periods.Count > 0 ? periods[0] : null);
            _activePeriod = initialPeriod?.Id ?? "";
            _periodState.Value = _activePeriod;
            _periodDescription.Value = initialPeriod?.Description ?? "";

            _expandedId = null;
            if (!string.IsNullOrEmpty(DefaultExpanded))
            {
                for (int i = 0; i < departments.Count; i++)
                {
                    if (string.Equals(departments[i].Id, DefaultExpanded, StringComparison.Ordinal))
                    {
                        _expandedId = departments[i].Id;
                        break;
                    }
                }
            }
        }
        else
        {
            if (FindPeriod(periods, _activePeriod) is null && periods.Count > 0)
            {
                _activePeriod = periods[0].Id;
                _periodState.Value = _activePeriod;
                _periodDescription.Value = periods[0].Description;
            }
            if (_expandedId is not null)
            {
                bool found = false;
                for (int i = 0; i < departments.Count; i++)
                {
                    if (string.Equals(departments[i].Id, _expandedId, StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) _expandedId = null;
            }
        }

        // Compute shared cross-period scaleMax (identical formula to official uiarc.dev)
        double maxRatio = Math.Max(1.2, ranges.Upper + 0.1);
        for (int d = 0; d < departments.Count; d++)
        {
            var lines = departments[d].Lines;
            for (int l = 0; l < lines.Count; l++)
            {
                var line = lines[l];
                for (int p = 0; p < periods.Count; p++)
                {
                    string pid = periods[p].Id;
                    double b = GetAmount(line.Budget, pid);
                    if (b > 0)
                    {
                        double a = GetAmount(line.Actual, pid);
                        double ratio = a / b;
                        if (ratio > maxRatio) maxRatio = ratio;
                    }
                }
            }
        }
        _scaleMax = Math.Ceiling(10.0 * maxRatio - 1e-9) / 10.0;

        // Allocate/rebuild animation slots
        _totalAnim = new RowAnim();
        _deptAnims = new DeptAnim[departments.Count];
        _deptHeaderRects = new Rect[departments.Count];
        for (int i = 0; i < departments.Count; i++)
        {
            var dept = departments[i];
            bool isOpen = string.Equals(dept.Id, _expandedId, StringComparison.Ordinal);
            var lineAnims = new RowAnim[dept.Lines.Count];
            for (int j = 0; j < lineAnims.Length; j++)
            {
                lineAnims[j] = new RowAnim();
            }
            _deptAnims[i] = new DeptAnim
            {
                Department = dept,
                Initials = ResolveInitials(dept.Owner.Name),
                Hue = ComputeDeterministicHue(dept.Owner.Name),
                Summary = new RowAnim(),
                Lines = lineAnims,
                OpenProgress = isOpen ? 1.0 : 0.0,
                OpenTarget = isOpen ? 1.0 : 0.0,
            };
        }

        _avatarPaletteInitialized = false;
        _cachedNameColW = -1f;
        _hoveredDept = -1;
        _focusedDept = -1;
        _initialized = true;

        UpdatePeriodTargets(animate: false);
    }

    private void UpdatePeriodTargets(bool animate)
    {
        string period = _activePeriod;
        double threshold = _syncedThreshold;
        double grandBudget = 0.0;
        double grandActual = 0.0;

        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var deptAnim = _deptAnims[i];
            var lines = deptAnim.Department.Lines;
            double deptBudget = 0.0;
            double deptActual = 0.0;

            for (int j = 0; j < lines.Count; j++)
            {
                double b = GetAmount(lines[j].Budget, period);
                double a = GetAmount(lines[j].Actual, period);
                deptBudget += b;
                deptActual += a;
                SetRowTarget(deptAnim.Lines[j], ComputeMetrics(b, a, threshold), animate);
            }

            grandBudget += deptBudget;
            grandActual += deptActual;
            SetRowTarget(deptAnim.Summary, ComputeMetrics(deptBudget, deptActual, threshold), animate);
        }

        SetRowTarget(_totalAnim, ComputeMetrics(grandBudget, grandActual, threshold), animate);
    }

    private static void SetRowTarget(RowAnim row, in VarianceMetrics m, bool animate)
    {
        row.TargetBudget = m.Budget;
        row.TargetActual = m.Actual;
        row.TargetVariance = m.Variance;
        row.TargetShare = m.Share;
        row.TargetRatio = m.Ratio;
        row.Tone = m.Tone;
        row.TargetDanger = m.Tone == BudgetVarianceTone.Over ? 1.0 : 0.0;
        row.TargetSuccess = m.Tone == BudgetVarianceTone.Under ? 1.0 : 0.0;

        if (!animate)
        {
            row.Budget = m.Budget;
            row.BudgetVel = 0;
            row.Actual = m.Actual;
            row.ActualVel = 0;
            row.Variance = m.Variance;
            row.VarianceVel = 0;
            row.Share = m.Share;
            row.ShareVel = 0;
            row.Ratio = m.Ratio;
            row.RatioVel = 0;
            row.DangerMix = row.TargetDanger;
            row.SuccessMix = row.TargetSuccess;
        }
    }

    private static VarianceMetrics ComputeMetrics(double budget, double actual, double threshold)
    {
        double variance = actual - budget;
        double share = budget > 0 ? variance / budget : 0.0;
        double ratio = budget > 0 ? actual / budget : 0.0;
        BudgetVarianceTone tone = Math.Abs(share) < threshold
            ? BudgetVarianceTone.Plan
            : share > 0
                ? BudgetVarianceTone.Over
                : BudgetVarianceTone.Under;
        return new VarianceMetrics(budget, actual, variance, share, ratio, tone);
    }

    // ----------------------------------------------------------------- 60Hz zero-rebuild animation loop

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock)
        {
            return;
        }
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
        if (dt <= 0.0005 || dt > 0.05) dt = 0.016;

        FrameTickCount++;
        bool anyMoving = false;
        bool heightChanged = false;

        anyMoving |= StepRow(_totalAnim, dt);

        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var dept = _deptAnims[i];
            anyMoving |= StepRow(dept.Summary, dt);

            // Step expanded or closing line items (skip invisible collapsed lines!)
            if (dept.OpenProgress > 0.001 || dept.OpenTarget > 0.5)
            {
                var lines = dept.Lines;
                for (int j = 0; j < lines.Length; j++)
                {
                    anyMoving |= StepRow(lines[j], dt);
                }
            }
            else
            {
                // Snap hidden collapsed lines straight to targets so they never waste frames
                var lines = dept.Lines;
                for (int j = 0; j < lines.Length; j++)
                {
                    SnapRowToTarget(lines[j]);
                }
            }

            // Step accordion open/close
            double prevOpen = dept.OpenProgress;
            if (dept.IsClosing)
            {
                dept.CloseElapsed += dt;
                double t = Math.Clamp(dept.CloseElapsed / CloseDurationSec, 0.0, 1.0);
                // Standard ease-out cubic matching official exit transition
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                dept.OpenProgress = dept.CloseStart * (1.0 - eased);
                if (t >= 1.0 || dept.OpenProgress <= 0.001)
                {
                    dept.OpenProgress = 0.0;
                    dept.IsClosing = false;
                }
                else
                {
                    anyMoving = true;
                }
            }
            else if (StepSpring(ref dept.OpenProgress, ref dept.OpenVel, dept.OpenTarget, dt, ArcMotionPresets.Smooth, 0.001, 0.005))
            {
                dept.OpenProgress = Math.Clamp(dept.OpenProgress, 0.0, 1.02);
                anyMoving = true;
            }
            else
            {
                dept.OpenProgress = dept.OpenTarget;
            }

            if (Math.Abs(dept.OpenProgress - prevOpen) > 0.0005)
            {
                heightChanged = true;
            }

            // Step hover background mix
            double hoverTarget = (i == _hoveredDept || (_surfaceFocused && i == _focusedDept)) ? 1.0 : 0.0;
            if (Math.Abs(dept.HoverProgress - hoverTarget) > 0.005)
            {
                double blend = 1.0 - Math.Exp(-HoverRatePerSec * dt);
                dept.HoverProgress += (hoverTarget - dept.HoverProgress) * blend;
                if (Math.Abs(dept.HoverProgress - hoverTarget) <= 0.005)
                {
                    dept.HoverProgress = hoverTarget;
                }
                else
                {
                    anyMoving = true;
                }
            }
            else
            {
                dept.HoverProgress = hoverTarget;
            }
        }

        if (heightChanged)
        {
            float width = _lastLayoutWidth > 0f ? _lastLayoutWidth : 900f;
            float nextH = ComputeTotalHeight(width);
            if (MathF.Abs(nextH - _lastMeasuredHeight) >= 0.5f)
            {
                InvalidateSurfaceLayout();
            }
            else
            {
                InvalidateSurfacePaint();
            }
        }
        else
        {
            InvalidateSurfacePaint();
        }

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private static bool StepRow(RowAnim row, double dt)
    {
        bool moving = false;
        var spec = ArcMotionPresets.Smooth;

        double moneyEps = Math.Max(0.5, Math.Abs(row.TargetBudget) * 1e-4);
        moving |= StepSpring(ref row.Actual, ref row.ActualVel, row.TargetActual, dt, spec, moneyEps, moneyEps * 4.0);
        moving |= StepSpring(ref row.Budget, ref row.BudgetVel, row.TargetBudget, dt, spec, moneyEps, moneyEps * 4.0);
        moving |= StepSpring(ref row.Variance, ref row.VarianceVel, row.TargetVariance, dt, spec, moneyEps, moneyEps * 4.0);
        moving |= StepSpring(ref row.Share, ref row.ShareVel, row.TargetShare, dt, spec, 0.00015, 0.0008);
        moving |= StepSpring(ref row.Ratio, ref row.RatioVel, row.TargetRatio, dt, spec, 0.0004, 0.002);

        double colorBlend = 1.0 - Math.Exp(-10.0 * dt);
        if (Math.Abs(row.DangerMix - row.TargetDanger) > 0.005)
        {
            row.DangerMix += (row.TargetDanger - row.DangerMix) * colorBlend;
            if (Math.Abs(row.DangerMix - row.TargetDanger) <= 0.005) row.DangerMix = row.TargetDanger;
            else moving = true;
        }
        if (Math.Abs(row.SuccessMix - row.TargetSuccess) > 0.005)
        {
            row.SuccessMix += (row.TargetSuccess - row.SuccessMix) * colorBlend;
            if (Math.Abs(row.SuccessMix - row.TargetSuccess) <= 0.005) row.SuccessMix = row.TargetSuccess;
            else moving = true;
        }

        return moving;
    }

    private static void SnapRowToTarget(RowAnim row)
    {
        row.Actual = row.TargetActual;
        row.ActualVel = 0;
        row.Budget = row.TargetBudget;
        row.BudgetVel = 0;
        row.Variance = row.TargetVariance;
        row.VarianceVel = 0;
        row.Share = row.TargetShare;
        row.ShareVel = 0;
        row.Ratio = row.TargetRatio;
        row.RatioVel = 0;
        row.DangerMix = row.TargetDanger;
        row.SuccessMix = row.TargetSuccess;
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

    // ----------------------------------------------------------------- Layout & Painting

    private Size MeasureTable(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 960f;
        _lastLayoutWidth = w;
        float h = ComputeTotalHeight(w);
        _lastMeasuredHeight = h;
        return new Size(w, h);
    }

    private float ComputeTotalHeight(float width)
    {
        bool wide = width >= WideBreakpoint;
        float y = wide ? WideHeadH : NarrowHeadH;
        y += (wide ? WideTotalH : NarrowTotalH) + TotalDividerGap;

        float deptH = wide ? WideDeptH : NarrowDeptH;
        float lineH = wide ? WideLineH : NarrowLineH;

        for (int i = 0; i < _deptAnims.Length; i++)
        {
            if (i > 0) y += GroupGap;
            y += deptH;

            double open = Math.Clamp(_deptAnims[i].OpenProgress, 0.0, 1.0);
            if (open > 0.001 && _deptAnims[i].Lines.Length > 0)
            {
                float fullPanelH = PanelTopPad + _deptAnims[i].Lines.Length * lineH + PanelBottomPad;
                y += fullPanelH * (float)open;
            }
        }

        // Legend height (1 row wide, up to 2 rows on very narrow containers)
        float legendRows = width < 420f ? 2f : 1f;
        y += LegendTopPad + legendRows * 20f;
        return MathF.Ceiling(y);
    }

    private void PaintTable(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        if (w <= 20f || _deptAnims.Length == 0) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureStaticLayouts(engine);
        EnsureAvatarPalettes(isDark);

        bool wide = w >= WideBreakpoint;
        float padX = w <= CompactBreakpoint ? 8f : RowPadX;
        float innerW = MathF.Max(120f, w - padX * 2f);
        float leftX = bounds.Left + padX;
        float rightX = bounds.Right - padX;

        // Compute wide 6-column geometry matching official CSS:
        // minmax(170px, 1.1fr) minmax(200px, 2.4fr) 84px 84px 112px 16px, gap: 20px
        float nameX = leftX;
        float nameW;
        float chartX;
        float chartW;
        float actualRightX;
        float budgetRightX;
        float varRightX;
        float chevronCenterX = rightX - ChevronColW * 0.5f;

        if (wide)
        {
            const float fixedTotal = ActualColW + BudgetColW + VarianceColW + ChevronColW + ColGap * 5f;
            float flexPool = MathF.Max(370f, innerW - fixedTotal);
            nameW = MathF.Max(170f, flexPool * (1.1f / 3.5f));
            chartW = MathF.Max(200f, flexPool - nameW);
            chartX = nameX + nameW + ColGap;
            actualRightX = chartX + chartW + ColGap + ActualColW;
            budgetRightX = actualRightX + ColGap + BudgetColW;
            varRightX = budgetRightX + ColGap + VarianceColW;
        }
        else
        {
            nameW = MathF.Max(100f, innerW - VarianceColW - ChevronColW - 24f);
            chartX = leftX;
            chartW = innerW;
            actualRightX = rightX;
            budgetRightX = rightX;
            varRightX = rightX - ChevronColW - 12f;
        }

        // Invalidate name/owner static truncation layouts only when column width changes meaningfully
        if (MathF.Abs(_cachedNameColW - nameW) > 1f || _cachedWide != wide)
        {
            _cachedNameColW = nameW;
            _cachedWide = wide;
            InvalidateDepartmentNameLayouts();
        }

        // Compute bullet band colors (exact match to official CSS color-mix in oklab)
        Color bandUnder = ArcColor.WithOpacity(tokens.Foreground, 0.06);
        Color bandTolerance = ArcColor.WithOpacity(tokens.Foreground, 0.11);
        Color bandOver = ArcColor.WithOpacity(tokens.Foreground, 0.17);
        Color openHoverBg = ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Foreground, 0.05);

        var paintForeground = new Paint(tokens.Foreground);
        var paintSecondary = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        float y = bounds.Top;
        double scaleMax = _scaleMax;
        double r0 = _syncedRanges.Lower;
        double r1 = _syncedRanges.Upper;

        // 1. Axis & Column Header
        float headH = wide ? WideHeadH : NarrowHeadH;
        float headTextY = y;
        if (wide)
        {
            _lblDepartment!.Paint(dc, new Point(nameX, headTextY), paintMuted);
            _lblActual!.Paint(dc, new Point(actualRightX - _lblActual.Width, headTextY), paintMuted);
            _lblBudget!.Paint(dc, new Point(budgetRightX - _lblBudget.Width, headTextY), paintMuted);
            _lblVariance!.Paint(dc, new Point(varRightX - _lblVariance.Width, headTextY), paintMuted);
        }
        PaintAxisTicks(dc, chartX, headTextY, chartW, scaleMax, paintMuted);
        y += headH;

        // 2. Total Operating Spend Row (top summary row, matching official uiarc.dev)
        float totalH = wide ? WideTotalH : NarrowTotalH;
        PaintTotalRow(
            dc, engine, tokens,
            y, totalH, wide,
            nameX, nameW, chartX, chartW, actualRightX, budgetRightX, varRightX,
            scaleMax, r0, r1, bandUnder, bandTolerance, bandOver,
            paintForeground, paintSecondary, paintMuted);
        y += totalH;

        // Subtle divider under total row
        dc.FillRect(new Rect(bounds.Left, y, w, 1f), tokens.BorderSubtle);
        y += TotalDividerGap;

        // 3. Department Rows + Smooth Accordion Line Items
        float deptH = wide ? WideDeptH : NarrowDeptH;
        float lineH = wide ? WideLineH : NarrowLineH;

        for (int i = 0; i < _deptAnims.Length; i++)
        {
            if (i > 0) y += GroupGap;

            var dept = _deptAnims[i];
            double open = Math.Clamp(dept.OpenProgress, 0.0, 1.0);
            float fullPanelH = dept.Lines.Length > 0 ? PanelTopPad + dept.Lines.Length * lineH + PanelBottomPad : 0f;
            float curPanelH = fullPanelH * (float)open;
            float groupH = deptH + curPanelH;

            // Record hit-test rect in surface-local coordinates
            _deptHeaderRects[i] = new Rect(0f, y - bounds.Top, w, deptH);

            // Group background (surface-muted when open, blended smoothly with OpenProgress)
            if (open > 0.005)
            {
                Color grpBg = ArcColor.WithOpacity(tokens.SurfaceMuted, open);
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, w, groupH), 12f), grpBg);
            }

            // Row hover/focus background
            if (dept.HoverProgress > 0.005)
            {
                Color targetHover = open > 0.5 ? openHoverBg : tokens.SurfaceMuted;
                Color rowBg = ArcColor.WithOpacity(targetHover, dept.HoverProgress);
                dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, w, deptH), 12f), rowBg);
            }

            // Keyboard focus ring (only when keyboard-focused)
            if (_surfaceFocused && i == _focusedDept && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
            {
                var focusRr = new RoundRect(new Rect(bounds.Left + 1f, y + 1f, w - 2f, deptH - 2f), 11f);
                dc.StrokePath(VectorPath.FromRoundRect(focusRr), tokens.FocusRing, s_focusStroke);
            }

            // Paint department header row
            PaintDepartmentRow(
                dc, engine, tokens, dept, open,
                y, deptH, wide,
                nameX, nameW, chartX, chartW, actualRightX, budgetRightX, varRightX, chevronCenterX,
                scaleMax, r0, r1, bandUnder, bandTolerance, bandOver,
                paintForeground, paintSecondary, paintMuted);

            // Paint expandable line items panel (clipped to animated height, alpha-faded cleanly without FBO layers)
            if (curPanelH > 0.5f && dept.Lines.Length > 0)
            {
                float panelTop = y + deptH;
                float panelOpacity = MathF.Min(1f, (float)(open * 1.15));

                dc.Save();
                dc.ClipRect(new Rect(bounds.Left, panelTop, w, curPanelH), antiAlias: false);

                // Top hairline inset by padX
                dc.FillRect(
                    new Rect(leftX, panelTop, innerW, 1f),
                    ArcColor.WithOpacity(tokens.BorderSubtle, panelOpacity));

                float ly = panelTop + PanelTopPad;
                var lineFgPaint = panelOpacity >= 0.99f ? paintForeground : new Paint(ArcColor.WithOpacity(tokens.Foreground, panelOpacity));
                var lineSecPaint = panelOpacity >= 0.99f ? paintSecondary : new Paint(ArcColor.WithOpacity(tokens.TextSecondary, panelOpacity));
                var lineMutedPaint = panelOpacity >= 0.99f ? paintMuted : new Paint(ArcColor.WithOpacity(tokens.TextMuted, panelOpacity));

                for (int j = 0; j < dept.Lines.Length; j++)
                {
                    if (ly > panelTop + curPanelH) break;
                    PaintLineItemRow(
                        dc, engine, tokens, dept, j, panelOpacity,
                        ly, lineH, wide,
                        nameX, nameW, chartX, chartW, actualRightX, budgetRightX, varRightX,
                        scaleMax, r0, r1, bandUnder, bandTolerance, bandOver,
                        lineFgPaint, lineSecPaint, lineMutedPaint);
                    ly += lineH;
                }

                dc.Restore();
            }

            y += groupH;
        }

        // 4. Bottom Legend
        PaintLegend(dc, tokens, leftX, y + LegendTopPad, innerW, bandTolerance, paintMuted);
    }

    private void PaintAxisTicks(DrawingContext dc, float chartX, float y, float chartW, double scaleMax, Paint paintMuted)
    {
        for (int i = 0; i < s_axisTickStops.Length; i++)
        {
            double stop = s_axisTickStops[i];
            if (stop > scaleMax) continue;
            TextLayout lbl = i == 0 ? _lblTick0! : i == 1 ? _lblTick50! : _lblTick100!;
            float tx = chartX + (float)(stop / scaleMax) * chartW;
            float drawX = i == 0 ? tx : tx - lbl.Width * 0.5f;
            lbl.Paint(dc, new Point(drawX, y), paintMuted);
        }
    }

    private void PaintTotalRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        float rowTop,
        float rowH,
        bool wide,
        float nameX,
        float nameW,
        float chartX,
        float chartW,
        float actualRightX,
        float budgetRightX,
        float varRightX,
        double scaleMax,
        double r0,
        double r1,
        Color bandUnder,
        Color bandTolerance,
        Color bandOver,
        Paint paintForeground,
        Paint paintSecondary,
        Paint paintMuted)
    {
        var row = _totalAnim;
        float topBlockCenterY = wide ? rowTop + rowH * 0.5f : rowTop + 31f;

        // Left title + subtitle
        var titleLayout = _lblTotalTitle ??= CreateLayout(engine, "Total operating spend", 14f, FontWeight.Medium, tabular: false, maxWidth: nameW, ellipsis: true);
        var subLayout = wide
            ? _lblTotalDeptCount!
            : GetOrUpdateNarrowSub(engine, row, nameW);

        float textStackH = titleLayout.Height + 2f + subLayout.Height;
        float textTop = topBlockCenterY - textStackH * 0.5f;
        titleLayout.Paint(dc, new Point(nameX, textTop), paintForeground);
        subLayout.Paint(dc, new Point(nameX, textTop + titleLayout.Height + 2f), paintMuted);

        // Bullet chart (size = total: track 18, bar 8, tick protrude 3)
        float bulletY = wide
            ? rowTop + (rowH - 18f) * 0.5f
            : rowTop + 56f;
        PaintBullet(
            dc, tokens,
            chartX, bulletY, chartW, 18f, 8f, 3f,
            row.Ratio, scaleMax, r0, r1,
            bandUnder, bandTolerance, bandOver, 1f);

        // Numeric Actual & Budget (wide only)
        if (wide)
        {
            var actualLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedActualText, ref row.CachedActualLayout, row.Actual, signed: false, large: true);
            actualLayout.Paint(dc, new Point(actualRightX - actualLayout.Width, topBlockCenterY - actualLayout.Height * 0.5f), paintForeground);

            var budgetLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedBudgetText, ref row.CachedBudgetLayout, row.Budget, signed: false, large: false);
            budgetLayout.Paint(dc, new Point(budgetRightX - budgetLayout.Width, topBlockCenterY - budgetLayout.Height * 0.5f), paintSecondary);
        }

        // Variance (amount + share stack, large)
        PaintVarianceCell(dc, engine, tokens, row, varRightX, topBlockCenterY, large: true, opacity: 1f, paintMuted);
    }

    private void PaintDepartmentRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DeptAnim dept,
        double open,
        float rowTop,
        float rowH,
        bool wide,
        float nameX,
        float nameW,
        float chartX,
        float chartW,
        float actualRightX,
        float budgetRightX,
        float varRightX,
        float chevronCenterX,
        double scaleMax,
        double r0,
        double r1,
        Color bandUnder,
        Color bandTolerance,
        Color bandOver,
        Paint paintForeground,
        Paint paintSecondary,
        Paint paintMuted)
    {
        var row = dept.Summary;
        float topBlockCenterY = wide ? rowTop + rowH * 0.5f : rowTop + 29f;

        // Owner circular avatar (28px, deterministic OKLCH pastel tint)
        float avatarR = AvatarDiameter * 0.5f;
        var avatarCenter = new Point(nameX + avatarR, topBlockCenterY);
        dc.FillCircle(avatarCenter, avatarR, dept.AvatarBg);

        var initialsLayout = EnsureInitialsLayout(engine, dept);
        initialsLayout.Paint(
            dc,
            new Point(avatarCenter.X - initialsLayout.Width * 0.5f, avatarCenter.Y - initialsLayout.Height * 0.5f),
            dept.AvatarFgPaint);

        // Department Name + Owner / Narrow subtitle
        float textX = nameX + AvatarDiameter + AvatarGap;
        float textAvailW = MathF.Max(40f, nameW - AvatarDiameter - AvatarGap);
        var nameLayout = EnsureDeptNameLayout(engine, dept, textAvailW);
        var subLayout = wide
            ? EnsureDeptOwnerLayout(engine, dept, textAvailW)
            : GetOrUpdateNarrowSub(engine, row, textAvailW);

        float textStackH = nameLayout.Height + 1.5f + subLayout.Height;
        float textTop = topBlockCenterY - textStackH * 0.5f;
        nameLayout.Paint(dc, new Point(textX, textTop), paintForeground);
        subLayout.Paint(dc, new Point(textX, textTop + nameLayout.Height + 1.5f), paintMuted);

        // Bullet chart (size = department: track 14, bar 6, tick protrude 3)
        float bulletY = wide
            ? rowTop + (rowH - 14f) * 0.5f
            : rowTop + 56f;
        PaintBullet(
            dc, tokens,
            chartX, bulletY, chartW, 14f, 6f, 3f,
            row.Ratio, scaleMax, r0, r1,
            bandUnder, bandTolerance, bandOver, 1f);

        // Actual & Budget columns (wide only)
        if (wide)
        {
            var actualLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedActualText, ref row.CachedActualLayout, row.Actual, signed: false, large: false);
            actualLayout.Paint(dc, new Point(actualRightX - actualLayout.Width, topBlockCenterY - actualLayout.Height * 0.5f), paintForeground);

            var budgetLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedBudgetText, ref row.CachedBudgetLayout, row.Budget, signed: false, large: false);
            budgetLayout.Paint(dc, new Point(budgetRightX - budgetLayout.Width, topBlockCenterY - budgetLayout.Height * 0.5f), paintSecondary);
        }

        // Variance cell
        PaintVarianceCell(dc, engine, tokens, row, varRightX, topBlockCenterY, large: false, opacity: 1f, paintMuted);

        // Rotating ChevronDown (0 -> 180 deg, muted -> accent when open)
        Color chevColor = open > 0.005
            ? ArcColor.Lerp(tokens.TextMuted, tokens.Accent, open)
            : tokens.TextMuted;
        PaintRotatedChevron(dc, chevronCenterX, topBlockCenterY, (float)(open * Math.PI), chevColor);
    }

    private void PaintLineItemRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DeptAnim dept,
        int lineIndex,
        float opacity,
        float rowTop,
        float rowH,
        bool wide,
        float nameX,
        float nameW,
        float chartX,
        float chartW,
        float actualRightX,
        float budgetRightX,
        float varRightX,
        double scaleMax,
        double r0,
        double r1,
        Color bandUnder,
        Color bandTolerance,
        Color bandOver,
        Paint paintForeground,
        Paint paintSecondary,
        Paint paintMuted)
    {
        var row = dept.Lines[lineIndex];
        float topBlockCenterY = wide ? rowTop + rowH * 0.5f : rowTop + 24f;

        // Indented line name (40px indent aligns directly beneath department name!)
        float textX = nameX + LineNameIndent;
        float textAvailW = MathF.Max(40f, nameW - LineNameIndent);
        var nameLayout = EnsureLineNameLayout(engine, dept, lineIndex, textAvailW);

        if (wide)
        {
            nameLayout.Paint(dc, new Point(textX, topBlockCenterY - nameLayout.Height * 0.5f), paintSecondary);
        }
        else
        {
            var subLayout = GetOrUpdateNarrowSub(engine, row, textAvailW);
            float stackH = nameLayout.Height + 1.5f + subLayout.Height;
            float stackTop = topBlockCenterY - stackH * 0.5f;
            nameLayout.Paint(dc, new Point(textX, stackTop), paintSecondary);
            subLayout.Paint(dc, new Point(textX, stackTop + nameLayout.Height + 1.5f), paintMuted);
        }

        // Bullet chart (size = line: track 8, bar 4, tick protrude 2)
        float bulletY = wide
            ? rowTop + (rowH - 8f) * 0.5f
            : rowTop + 49f;
        PaintBullet(
            dc, tokens,
            chartX, bulletY, chartW, 8f, 4f, 2f,
            row.Ratio, scaleMax, r0, r1,
            bandUnder, bandTolerance, bandOver, opacity);

        if (wide)
        {
            var actualLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedActualText, ref row.CachedActualLayout, row.Actual, signed: false, large: false);
            actualLayout.Paint(dc, new Point(actualRightX - actualLayout.Width, topBlockCenterY - actualLayout.Height * 0.5f), paintForeground);

            var budgetLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedBudgetText, ref row.CachedBudgetLayout, row.Budget, signed: false, large: false);
            budgetLayout.Paint(dc, new Point(budgetRightX - budgetLayout.Width, topBlockCenterY - budgetLayout.Height * 0.5f), paintSecondary);
        }

        PaintVarianceCell(dc, engine, tokens, row, varRightX, topBlockCenterY, large: false, opacity: opacity, paintMuted);
    }

    private static void PaintBullet(
        DrawingContext dc,
        ArcDesignTokens tokens,
        float x,
        float y,
        float width,
        float trackH,
        float barH,
        float tickProtrude,
        double ratio,
        double scaleMax,
        double r0,
        double r1,
        Color bandUnder,
        Color bandTolerance,
        Color bandOver,
        float opacity)
    {
        if (width <= 4f || scaleMax <= 0) return;

        float xR0 = (float)(Math.Clamp(r0, 0, scaleMax) / scaleMax) * width;
        float xR1 = (float)(Math.Clamp(r1, 0, scaleMax) / scaleMax) * width;
        float xTarget = (float)(Math.Min(1.0, scaleMax) / scaleMax) * width;
        float actualW = (float)(Math.Clamp(ratio, 0, scaleMax) / scaleMax) * width;

        Color cUnder = opacity >= 0.99f ? bandUnder : ArcColor.WithOpacity(bandUnder, opacity);
        Color cTol = opacity >= 0.99f ? bandTolerance : ArcColor.WithOpacity(bandTolerance, opacity);
        Color cOver = opacity >= 0.99f ? bandOver : ArcColor.WithOpacity(bandOver, opacity);
        Color cFg = opacity >= 0.99f ? tokens.Foreground : ArcColor.WithOpacity(tokens.Foreground, opacity);
        Color cDanger = opacity >= 0.99f ? tokens.Danger : ArcColor.WithOpacity(tokens.Danger, opacity);

        // Clip rounded track (border-radius: 3px) containing 3 qualitative range bands + split actual/over bar
        var trackRect = new Rect(x, y, width, trackH);
        dc.Save();
        dc.ClipRoundRect(new RoundRect(trackRect, 3f));

        if (xR0 > 0.5f)
        {
            dc.FillRect(new Rect(x, y, xR0, trackH), cUnder);
        }
        if (xR1 > xR0 + 0.5f)
        {
            dc.FillRect(new Rect(x + xR0, y, xR1 - xR0, trackH), cTol);
        }
        if (width > xR1 + 0.5f)
        {
            dc.FillRect(new Rect(x + xR1, y, width - xR1, trackH), cOver);
        }

        // Actual spend bar centered vertically; portion past 100% target tick is painted in danger color
        float barY = y + (trackH - barH) * 0.5f;
        if (actualW > 0.5f)
        {
            float baseW = MathF.Min(actualW, xTarget);
            if (baseW > 0.5f)
            {
                dc.FillRect(new Rect(x, barY, baseW, barH), cFg);
            }
            if (actualW > xTarget + 0.25f)
            {
                dc.FillRect(new Rect(x + xTarget, barY, actualW - xTarget, barH), cDanger);
            }
        }

        dc.Restore();

        // Protruding 100% budget target tick (2px wide, 1px radius, foreground)
        float tickX = x + xTarget - 1f;
        dc.FillRoundRect(
            new RoundRect(new Rect(tickX, y - tickProtrude, 2f, trackH + tickProtrude * 2f), 1f),
            cFg);
    }

    private void PaintVarianceCell(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        RowAnim row,
        float rightX,
        float centerY,
        bool large,
        float opacity,
        Paint paintMuted)
    {
        var amountLayout = GetOrUpdateMoneyLayout(engine, ref row.CachedVarText, ref row.CachedVarLayout, row.Variance, signed: true, large: large);
        var shareLayout = GetOrUpdateShareLayout(engine, row);

        Color amtColor = tokens.TextSecondary;
        if (row.DangerMix > 0.005)
        {
            amtColor = ArcColor.Lerp(amtColor, tokens.Danger, row.DangerMix);
        }
        if (row.SuccessMix > 0.005)
        {
            amtColor = ArcColor.Lerp(amtColor, tokens.Success, row.SuccessMix);
        }
        if (opacity < 0.99f)
        {
            amtColor = ArcColor.WithOpacity(amtColor, opacity);
        }

        float stackH = amountLayout.Height + 1.5f + shareLayout.Height;
        float topY = centerY - stackH * 0.5f;
        amountLayout.Paint(dc, new Point(rightX - amountLayout.Width, topY), new Paint(amtColor));
        shareLayout.Paint(dc, new Point(rightX - shareLayout.Width, topY + amountLayout.Height + 1.5f), paintMuted);
    }

    private static void PaintRotatedChevron(DrawingContext dc, float cx, float cy, float angleRad, Color color)
    {
        // Lucide ChevronDown geometry scaled cleanly into a 16x16 box, rotated around center
        float cos = MathF.Cos(angleRad);
        float sin = MathF.Sin(angleRad);

        const float x0 = -4f, y0 = -2f;
        const float x1 = 0f, y1 = 2f;
        const float x2 = 4f, y2 = -2f;

        var p0 = new Point(cx + x0 * cos - y0 * sin, cy + x0 * sin + y0 * cos);
        var p1 = new Point(cx + x1 * cos - y1 * sin, cy + x1 * sin + y1 * cos);
        var p2 = new Point(cx + x2 * cos - y2 * sin, cy + x2 * sin + y2 * cos);

        dc.DrawLine(p0, p1, color, s_chevronStroke);
        dc.DrawLine(p1, p2, color, s_chevronStroke);
    }

    private void PaintLegend(
        DrawingContext dc,
        ArcDesignTokens tokens,
        float startX,
        float startY,
        float maxW,
        Color bandTolerance,
        Paint paintMuted)
    {
        float x = startX;
        float y = startY;
        const float itemGap = 20f;
        const float swatchGap = 8f;
        const float rowH = 18f;

        PaintLegendItem(dc, ref x, ref y, startX, maxW, rowH, swatchGap, itemGap, 14f, _lblLegendActual!, paintMuted,
            (c, sx, cy) => c.FillRect(new Rect(sx, cy - 2f, 14f, 4f), tokens.Foreground));

        PaintLegendItem(dc, ref x, ref y, startX, maxW, rowH, swatchGap, itemGap, 2f, _lblLegendBudget!, paintMuted,
            (c, sx, cy) => c.FillRoundRect(new RoundRect(new Rect(sx, cy - 6f, 2f, 12f), 1f), tokens.Foreground));

        PaintLegendItem(dc, ref x, ref y, startX, maxW, rowH, swatchGap, itemGap, 14f, _lblLegendOver!, paintMuted,
            (c, sx, cy) => c.FillRect(new Rect(sx, cy - 2f, 14f, 4f), tokens.Danger));

        PaintLegendItem(dc, ref x, ref y, startX, maxW, rowH, swatchGap, itemGap, 14f, _lblLegendBand!, paintMuted,
            (c, sx, cy) => c.FillRoundRect(new RoundRect(new Rect(sx, cy - 5f, 14f, 10f), 2f), bandTolerance));
    }

    private static void PaintLegendItem(
        DrawingContext dc,
        ref float x,
        ref float y,
        float startX,
        float maxW,
        float rowH,
        float swatchGap,
        float itemGap,
        float swatchW,
        TextLayout label,
        Paint textPaint,
        Action<DrawingContext, float, float> drawSwatch)
    {
        float itemW = swatchW + swatchGap + label.Width;
        if (x > startX + 0.5f && x + itemW > startX + maxW + 0.5f)
        {
            x = startX;
            y += rowH + 4f;
        }
        float cy = y + rowH * 0.5f;
        drawSwatch(dc, x, cy);
        label.Paint(dc, new Point(x + swatchW + swatchGap, cy - label.Height * 0.5f), textPaint);
        x += itemW + itemGap;
    }

    // ----------------------------------------------------------------- Input & Accessibility

    private void HandlePointerMove(PointerEvent e)
    {
        int hit = HitTestDepartment(e.Position);
        if (hit == _hoveredDept) return;

        _hoveredDept = hit;
        _surfaceRef.Current?.SetStyleOverride("cursor", hit >= 0 ? "pointer" : "default");
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            SnapHoverImmediate();
            InvalidateSurfacePaint();
        }
    }

    private void ClearHover()
    {
        if (_hoveredDept == -1) return;
        _hoveredDept = -1;
        _surfaceRef.Current?.SetStyleOverride("cursor", "default");
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            SnapHoverImmediate();
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        int hit = HitTestDepartment(e.Position);
        if (hit >= 0 && hit < _deptAnims.Length)
        {
            _focusedDept = hit;
            ToggleDepartment(_deptAnims[hit].Department.Id);
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        if (_focusedDept < 0 && _deptAnims.Length > 0)
        {
            _focusedDept = 0;
        }
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureLoop();
        }
        else
        {
            SnapHoverImmediate();
            InvalidateSurfacePaint();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        int count = _deptAnims.Length;
        if (count == 0) return;

        BlockFocusModality.MarkKeyboard();
        int cur = _focusedDept < 0 ? 0 : Math.Clamp(_focusedDept, 0, count - 1);
        int next = -1;

        switch (e.Key)
        {
            case "ArrowDown":
                next = Math.Min(count - 1, cur + 1);
                break;
            case "ArrowUp":
                next = Math.Max(0, cur - 1);
                break;
            case "Home":
                next = 0;
                break;
            case "End":
                next = count - 1;
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                _focusedDept = cur;
                ToggleDepartment(_deptAnims[cur].Department.Id);
                return;
            default:
                return;
        }

        e.PreventDefault();
        if (next != _focusedDept || !_surfaceFocused)
        {
            _focusedDept = next;
            _surfaceFocused = true;
            if (EffectiveMotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            else
            {
                SnapHoverImmediate();
                InvalidateSurfacePaint();
            }
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarPaletteInitialized = false;
        InvalidateSurfacePaint();
    }

    private int HitTestDepartment(Point clientPos)
    {
        if (_surfaceRef.Current is not { } surfEl) return -1;
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite) return -1;

        float lx = clientPos.X - rect.X;
        float ly = clientPos.Y - rect.Y;
        var pt = new Point(lx, ly);

        for (int i = 0; i < _deptHeaderRects.Length; i++)
        {
            if (_deptHeaderRects[i].Contains(pt))
            {
                return i;
            }
        }
        return -1;
    }

    private void SnapHoverImmediate()
    {
        for (int i = 0; i < _deptAnims.Length; i++)
        {
            _deptAnims[i].HoverProgress = (i == _hoveredDept || (_surfaceFocused && i == _focusedDept)) ? 1.0 : 0.0;
        }
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- Cached TextLayout & Formatting Helpers

    private void EnsureStaticLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _lblDepartment = null;
            InvalidateAllRowTextLayouts();
        }

        if (_lblDepartment is null)
        {
            _lblDepartment = CreateLayout(engine, "Department", 12f, FontWeight.Normal, tabular: false, maxWidth: 200f);
            _lblActual = CreateLayout(engine, "Actual", 12f, FontWeight.Normal, tabular: false, maxWidth: 100f);
            _lblBudget = CreateLayout(engine, "Budget", 12f, FontWeight.Normal, tabular: false, maxWidth: 100f);
            _lblVariance = CreateLayout(engine, "Variance", 12f, FontWeight.Normal, tabular: false, maxWidth: 120f);
            _lblTick0 = CreateLayout(engine, "0%", 12f, FontWeight.Normal, tabular: true, maxWidth: 48f);
            _lblTick50 = CreateLayout(engine, "50%", 12f, FontWeight.Normal, tabular: true, maxWidth: 48f);
            _lblTick100 = CreateLayout(engine, "100%", 12f, FontWeight.Normal, tabular: true, maxWidth: 56f);
            _lblLegendActual = CreateLayout(engine, "Actual", 12f, FontWeight.Normal, tabular: false, maxWidth: 100f);
            _lblLegendBudget = CreateLayout(engine, "Budget", 12f, FontWeight.Normal, tabular: false, maxWidth: 100f);
            _lblLegendOver = CreateLayout(engine, "Over budget", 12f, FontWeight.Normal, tabular: false, maxWidth: 120f);
        }

        if (_lblTotalDeptCount is null || _lblTotalDeptCountValue != _deptAnims.Length)
        {
            _lblTotalDeptCountValue = _deptAnims.Length;
            string label = _deptAnims.Length == 1
                ? "1 department"
                : _deptAnims.Length.ToString(CultureInfo.InvariantCulture) + " departments";
            _lblTotalDeptCount = CreateLayout(engine, label, 12f, FontWeight.Normal, tabular: true, maxWidth: 200f);
        }

        string bandText = string.Format(
            CultureInfo.InvariantCulture,
            "{0} to {1}% of budget",
            Math.Round(100.0 * _syncedRanges.Lower),
            Math.Round(100.0 * _syncedRanges.Upper));
        if (!string.Equals(_lblLegendBandText, bandText, StringComparison.Ordinal) || _lblLegendBand is null)
        {
            _lblLegendBandText = bandText;
            _lblLegendBand = CreateLayout(engine, bandText, 12f, FontWeight.Normal, tabular: true, maxWidth: 240f);
        }
    }

    private void EnsureAvatarPalettes(bool isDark)
    {
        if (_avatarPaletteInitialized && _avatarPaletteDark == isDark)
        {
            return;
        }
        _avatarPaletteInitialized = true;
        _avatarPaletteDark = isDark;

        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var dept = _deptAnims[i];
            dept.AvatarBg = isDark
                ? Oklch.ToColor(0.30, 0.075, dept.Hue)
                : Oklch.ToColor(0.92, 0.055, dept.Hue);
            var fg = isDark
                ? Oklch.ToColor(0.88, 0.08, dept.Hue)
                : Oklch.ToColor(0.35, 0.12, dept.Hue);
            dept.AvatarFgPaint = new Paint(fg);
        }
    }

    private void InvalidateDepartmentNameLayouts()
    {
        _lblTotalTitle = null;
        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var d = _deptAnims[i];
            d.NameLayout = null;
            d.OwnerLayout = null;
            d.LineNameLayouts = null;
            d.Summary.CachedNarrowSubLayout = null;
            for (int j = 0; j < d.Lines.Length; j++)
            {
                d.Lines[j].CachedNarrowSubLayout = null;
            }
        }
        _totalAnim.CachedNarrowSubLayout = null;
    }

    private void InvalidateAllRowTextLayouts()
    {
        InvalidateRowLayouts(_totalAnim);
        for (int i = 0; i < _deptAnims.Length; i++)
        {
            var d = _deptAnims[i];
            d.InitialsLayout = null;
            d.NameLayout = null;
            d.OwnerLayout = null;
            d.LineNameLayouts = null;
            InvalidateRowLayouts(d.Summary);
            for (int j = 0; j < d.Lines.Length; j++)
            {
                InvalidateRowLayouts(d.Lines[j]);
            }
        }
    }

    private static void InvalidateRowLayouts(RowAnim row)
    {
        row.CachedActualLayout = null;
        row.CachedBudgetLayout = null;
        row.CachedVarLayout = null;
        row.CachedShareLayout = null;
        row.CachedNarrowSubLayout = null;
    }

    private static TextLayout EnsureInitialsLayout(TextEngine engine, DeptAnim dept)
    {
        return dept.InitialsLayout ??= CreateLayout(engine, dept.Initials, 11f, FontWeight.SemiBold, tabular: false, maxWidth: 28f);
    }

    private static TextLayout EnsureDeptNameLayout(TextEngine engine, DeptAnim dept, float maxW)
    {
        return dept.NameLayout ??= CreateLayout(engine, dept.Department.Name, 14f, FontWeight.Medium, tabular: false, maxWidth: maxW, ellipsis: true);
    }

    private static TextLayout EnsureDeptOwnerLayout(TextEngine engine, DeptAnim dept, float maxW)
    {
        return dept.OwnerLayout ??= CreateLayout(engine, dept.Department.Owner.Name, 12f, FontWeight.Normal, tabular: false, maxWidth: maxW, ellipsis: true);
    }

    private static TextLayout EnsureLineNameLayout(TextEngine engine, DeptAnim dept, int index, float maxW)
    {
        dept.LineNameLayouts ??= new TextLayout?[dept.Lines.Length];
        return dept.LineNameLayouts[index] ??= CreateLayout(engine, dept.Department.Lines[index].Name, 14f, FontWeight.Normal, tabular: false, maxWidth: maxW, ellipsis: true);
    }

    private TextLayout GetOrUpdateMoneyLayout(
        TextEngine engine,
        ref string? cachedText,
        ref TextLayout? cachedLayout,
        double value,
        bool signed,
        bool large)
    {
        string text = FormatCompactMoney(value, _syncedCurrency, signed);
        if (cachedLayout is not null && string.Equals(cachedText, text, StringComparison.Ordinal))
        {
            return cachedLayout;
        }
        cachedText = text;
        cachedLayout = CreateLayout(engine, text, large ? 16f : 14f, FontWeight.Normal, tabular: true, maxWidth: 140f);
        return cachedLayout;
    }

    private TextLayout GetOrUpdateShareLayout(TextEngine engine, RowAnim row)
    {
        string text = FormatVarianceShare(row.Share, _syncedThreshold);
        if (row.CachedShareLayout is not null && string.Equals(row.CachedShareText, text, StringComparison.Ordinal))
        {
            return row.CachedShareLayout;
        }
        row.CachedShareText = text;
        row.CachedShareLayout = CreateLayout(engine, text, 12f, FontWeight.Normal, tabular: true, maxWidth: 140f);
        return row.CachedShareLayout;
    }

    private TextLayout GetOrUpdateNarrowSub(TextEngine engine, RowAnim row, float maxW)
    {
        string text = FormatCompactMoney(row.Actual, _syncedCurrency, false) + " of " + FormatCompactMoney(row.Budget, _syncedCurrency, false);
        if (row.CachedNarrowSubLayout is not null && string.Equals(row.CachedNarrowSubText, text, StringComparison.Ordinal))
        {
            return row.CachedNarrowSubLayout;
        }
        row.CachedNarrowSubText = text;
        row.CachedNarrowSubLayout = CreateLayout(engine, text, 12f, FontWeight.Normal, tabular: true, maxWidth: maxW, ellipsis: true);
        return row.CachedNarrowSubLayout;
    }

    private static TextLayout CreateLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis = false)
    {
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
            MaxLines = 1,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        return engine.CreateLayout(text, para, MathF.Max(20f, maxWidth));
    }

    /// <summary>Formats currency compactly matching official Arc UI (<c>$1.35M</c>, <c>$240.0k</c>, <c>$840</c>, Unicode minus <c>−</c>).</summary>
    public static string FormatCompactMoney(double value, string currency = "$", bool signed = false)
    {
        double abs = Math.Abs(value);
        string sign = signed && Math.Round(abs) != 0
            ? (value > 0 ? "+" : "\u2212")
            : "";
        string body = abs >= 999_500.0
            ? (abs / 1_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M"
            : abs >= 1_000.0
                ? (abs / 1_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k"
                : Math.Round(abs).ToString("0", CultureInfo.InvariantCulture);
        return string.Concat(sign, currency, body);
    }

    /// <summary>Formats signed variance share matching official Arc UI (e.g. <c>+2.4% over</c>, <c>−4.1% under</c>, <c>0.2% on plan</c>).</summary>
    public static string FormatVarianceShare(double share, double onPlanThreshold = 0.005)
    {
        double pct = Math.Round(1000.0 * share) / 10.0;
        string sign = pct > 0 ? "+" : pct < 0 ? "\u2212" : "";
        string word = Math.Abs(share) < onPlanThreshold
            ? "on plan"
            : share > 0
                ? "over"
                : "under";
        return string.Concat(sign, Math.Abs(pct).ToString("0.0", CultureInfo.InvariantCulture), "% ", word);
    }

    private static string BuildRowSummary(string name, in VarianceMetrics m, string currency, string phrase)
    {
        string absVar = FormatCompactMoney(Math.Abs(m.Variance), currency, false);
        string status = m.Tone == BudgetVarianceTone.Plan
            ? "on plan"
            : string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1} budget, {2:0.0}%{3}",
                absVar,
                m.Tone == BudgetVarianceTone.Over ? "over" : "under",
                Math.Abs(Math.Round(1000.0 * m.Share) / 10.0),
                m.Tone == BudgetVarianceTone.Over ? ", unfavorable" : ", favorable");
        return string.Concat(
            name, ": ",
            FormatCompactMoney(m.Actual, currency, false),
            " spent of ",
            FormatCompactMoney(m.Budget, currency, false),
            string.IsNullOrEmpty(phrase) ? "" : " " + phrase,
            ", ", status, ".");
    }

    private static double GetAmount(IReadOnlyDictionary<string, double> map, string periodId)
        => map.TryGetValue(periodId, out double v) ? v : 0.0;

    private static BudgetPeriod? FindPeriod(IReadOnlyList<BudgetPeriod> periods, string id)
    {
        for (int i = 0; i < periods.Count; i++)
        {
            if (string.Equals(periods[i].Id, id, StringComparison.Ordinal))
            {
                return periods[i];
            }
        }
        return null;
    }

    private int FindDepartmentIndex(string id)
    {
        for (int i = 0; i < _deptAnims.Length; i++)
        {
            if (string.Equals(_deptAnims[i].Department.Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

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

    private static string ResolveInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return "?";
        if (parts.Length == 1)
        {
            return (parts[0].Length >= 2 ? parts[0][..2] : parts[0]).ToUpperInvariant();
        }
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    // ----------------------------------------------------------------- Official Default Dataset

    private static BudgetLineItem BuildLine(string id, string name, double monthlyBudget, double[] ratios)
    {
        double[] budgets = new double[9];
        Array.Fill(budgets, monthlyBudget);
        return BuildLine(id, name, budgets, ratios);
    }

    private static BudgetLineItem BuildLine(string id, string name, double[] monthlyBudgets, double[] ratios)
    {
        double[] actuals = new double[9];
        for (int i = 0; i < 9; i++)
        {
            actuals[i] = 10.0 * Math.Round(monthlyBudgets[i] * ratios[i] / 10.0);
        }

        double bQ = monthlyBudgets[6] + monthlyBudgets[7] + monthlyBudgets[8];
        double aQ = actuals[6] + actuals[7] + actuals[8];
        double bYtd = 0, aYtd = 0;
        for (int i = 0; i < 9; i++)
        {
            bYtd += monthlyBudgets[i];
            aYtd += actuals[i];
        }

        return new BudgetLineItem(
            id,
            name,
            new Dictionary<string, double>(3, StringComparer.Ordinal)
            {
                ["month"] = monthlyBudgets[8],
                ["quarter"] = bQ,
                ["ytd"] = bYtd,
            },
            new Dictionary<string, double>(3, StringComparer.Ordinal)
            {
                ["month"] = actuals[8],
                ["quarter"] = aQ,
                ["ytd"] = aYtd,
            });
    }

    private static BudgetDepartment[] CreateDefaultDepartments() =>
    [
        new("engineering", "Engineering", new("Nathan Cole"),
        [
            BuildLine("eng-salaries", "Salaries and benefits", [980_000, 980_000, 995_000, 1_005_000, 1_005_000, 1_020_000, 1_020_000, 1_035_000, 1_035_000], [0.98, 0.97, 0.99, 0.98, 0.96, 0.97, 0.96, 0.95, 0.96]),
            BuildLine("eng-cloud", "Cloud infrastructure", 182_000, [1.01, 1.03, 1.04, 1.06, 1.08, 1.11, 1.13, 1.16, 1.19]),
            BuildLine("eng-contractors", "Contractors", 96_000, [0.92, 1.08, 1.12, 0.88, 0.94, 1.02, 1.06, 1.10, 0.97]),
            BuildLine("eng-tools", "Software and tools", 48_000, [1.00, 1.00, 1.02, 1.02, 1.03, 1.03, 1.05, 1.05, 1.06]),
            BuildLine("eng-travel", "Travel", 12_000, [0.62, 0.80, 0.74, 1.10, 0.70, 0.66, 0.58, 0.90, 1.24]),
        ]),
        new("sales", "Sales", new("Tyler Hayes"),
        [
            BuildLine("sales-comp", "Salaries and commissions", 612_000, [0.94, 0.97, 1.04, 0.96, 1.00, 1.07, 0.98, 1.02, 1.09]),
            BuildLine("sales-events", "Travel and client events", 64_000, [0.78, 0.90, 1.12, 1.05, 1.14, 0.96, 0.84, 0.88, 1.18]),
            BuildLine("sales-tools", "Sales tools", 38_000, [1.00, 1.00, 1.01, 1.01, 1.01, 1.01, 1.01, 1.01, 1.01]),
            BuildLine("sales-referrals", "Partner referrals", 42_000, [0.60, 0.72, 0.81, 0.90, 0.77, 0.95, 0.88, 1.14, 1.26]),
        ]),
        new("marketing", "Marketing", new("Ava Mitchell"),
        [
            BuildLine("mkt-paid", "Paid acquisition", 240_000, [0.86, 0.90, 0.95, 0.92, 0.97, 1.01, 0.88, 0.84, 0.90]),
            BuildLine("mkt-salaries", "Salaries and benefits", 186_000, [0.99, 0.99, 1.00, 1.00, 0.98, 0.98, 0.97, 0.97, 0.97]),
            BuildLine("mkt-events", "Events and sponsorships", [60_000, 60_000, 90_000, 60_000, 60_000, 110_000, 60_000, 60_000, 140_000], [0.70, 0.82, 1.06, 0.74, 0.90, 1.02, 0.80, 0.96, 0.93]),
            BuildLine("mkt-content", "Content and design", 58_000, [0.90, 0.94, 0.88, 1.02, 0.97, 0.91, 0.95, 0.92, 0.89]),
            BuildLine("mkt-tools", "Marketing tools", 22_000, [1.00, 1.00, 1.00, 1.00, 1.04, 1.04, 1.04, 1.04, 1.04]),
        ]),
        new("customer-success", "Customer success", new("Hannah Walsh"),
        [
            BuildLine("cs-salaries", "Salaries and benefits", 292_000, [0.99, 1.00, 1.00, 1.01, 1.02, 1.02, 1.03, 1.03, 1.04]),
            BuildLine("cs-onboarding", "Onboarding services", 44_000, [1.10, 1.14, 1.08, 1.20, 1.16, 1.22, 1.18, 1.24, 1.29]),
            BuildLine("cs-tools", "Support tooling", 26_000, [1.00, 1.00, 1.00, 1.00, 1.00, 1.08, 1.08, 1.08, 1.08]),
            BuildLine("cs-training", "Training", 9_000, [0.40, 0.66, 0.90, 0.52, 0.70, 1.10, 0.44, 0.60, 0.82]),
        ]),
        new("product", "Product and design", new("Jasmine Brooks"),
        [
            BuildLine("pd-salaries", "Salaries and benefits", 342_000, [0.97, 0.98, 0.98, 0.99, 0.99, 1.00, 1.00, 1.01, 1.01]),
            BuildLine("pd-research", "Research panels", 18_000, [0.70, 1.20, 0.85, 0.90, 1.30, 0.60, 0.75, 1.10, 0.88]),
            BuildLine("pd-tools", "Design tools", 11_000, [1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 0.96, 0.96, 0.96]),
        ]),
        new("finance-legal", "Finance and legal", new("Andre Williams"),
        [
            BuildLine("fl-salaries", "Salaries and benefits", 152_000, [1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 1.01, 1.01, 1.01]),
            BuildLine("fl-legal", "Legal counsel", 55_000, [0.80, 0.90, 1.60, 1.20, 0.85, 0.90, 1.40, 1.10, 1.36]),
            BuildLine("fl-audit", "Audit and tax", [30_000, 30_000, 90_000, 30_000, 30_000, 30_000, 30_000, 30_000, 30_000], [0.90, 0.95, 1.12, 0.80, 0.85, 0.90, 0.92, 0.86, 0.90]),
            BuildLine("fl-insurance", "Insurance", 31_000, [1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 1.03, 1.03, 1.03]),
        ]),
        new("people", "People", new("Sofia Ramirez"),
        [
            BuildLine("ppl-recruiting", "Recruiting", 68_000, [0.90, 0.82, 0.76, 0.88, 0.70, 0.64, 0.72, 0.60, 0.58]),
            BuildLine("ppl-offsites", "Offsites and culture", [18_000, 18_000, 18_000, 18_000, 70_000, 18_000, 18_000, 18_000, 70_000], [0.60, 0.70, 0.80, 0.50, 1.04, 0.70, 0.66, 0.80, 1.08]),
            BuildLine("ppl-benefits", "Benefits administration", 21_000, [1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 1.00, 1.00]),
            BuildLine("ppl-learning", "Learning budget", 14_000, [0.50, 0.62, 0.80, 0.70, 0.74, 0.90, 0.66, 0.78, 0.84]),
        ]),
    ];

    // ----------------------------------------------------------------- Internal types

    private readonly record struct VarianceMetrics(
        double Budget,
        double Actual,
        double Variance,
        double Share,
        double Ratio,
        BudgetVarianceTone Tone);

    private sealed class RowAnim
    {
        public double Budget, BudgetVel, TargetBudget;
        public double Actual, ActualVel, TargetActual;
        public double Variance, VarianceVel, TargetVariance;
        public double Share, ShareVel, TargetShare;
        public double Ratio, RatioVel, TargetRatio;
        public double DangerMix, TargetDanger;
        public double SuccessMix, TargetSuccess;
        public BudgetVarianceTone Tone;

        public string? CachedActualText;
        public TextLayout? CachedActualLayout;
        public string? CachedBudgetText;
        public TextLayout? CachedBudgetLayout;
        public string? CachedVarText;
        public TextLayout? CachedVarLayout;
        public string? CachedShareText;
        public TextLayout? CachedShareLayout;
        public string? CachedNarrowSubText;
        public TextLayout? CachedNarrowSubLayout;
    }

    private sealed class DeptAnim
    {
        public BudgetDepartment Department = null!;
        public string Initials = "";
        public double Hue;
        public Color AvatarBg;
        public Paint AvatarFgPaint = new(Color.Black);
        public RowAnim Summary = null!;
        public RowAnim[] Lines = Array.Empty<RowAnim>();

        public double OpenProgress;
        public double OpenVel;
        public double OpenTarget;
        public bool IsClosing;
        public double CloseStart;
        public double CloseElapsed;
        public double HoverProgress;

        public TextLayout? InitialsLayout;
        public TextLayout? NameLayout;
        public TextLayout? OwnerLayout;
        public TextLayout?[]? LineNameLayouts;
    }

    /// <summary>Tiny leaf component so period selection updates only the SegmentedControl without rebuilding <see cref="BudgetVariance"/>.</summary>
    private sealed partial class PeriodSwitchLeaf : Component
    {
        public IReadOnlyList<SegmentedOption> Options { get; set; } = Array.Empty<SegmentedOption>();
        public State<string> PeriodState { get; set; } = null!;
        public Action<string>? OnSelect { get; set; }

        protected override Node Build()
        {
            return new SegmentedControl
            {
                Options = Options,
                Value = PeriodState.Value,
                Size = ControlSize.Small,
                OnValueChange = v => OnSelect?.Invoke(v),
                Rest = new AttributeDictionary { ["aria-label"] = "Reporting period" },
            };
        }
    }
}

file static class BudgetVarianceNodeExtensions
{
    public static UIText WithClass(this UIText text, string className)
    {
        text.Class = className;
        return text;
    }
}
