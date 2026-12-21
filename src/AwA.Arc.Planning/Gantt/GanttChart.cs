using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies,
/// zoom levels (<c>Hour</c>/<c>Day</c>/<c>Week</c>/<c>Month</c>/<c>Quarter</c>), drag move/resize/progress,
/// milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison,
/// today line, custom working calendars/holidays, and true row &amp; column viewport virtualization.
/// </summary>
public sealed partial class GanttChart : Component
{
    private const float HeaderH = 48f;
    private const float DefaultRowH = 34f;
    private const float DefaultTreeW = 248f;
    private const float EdgeHandlePx = 8f;
    private const float PortRadiusPx = 5.5f;

    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_arrowStroke = new(1.35f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_criticalStroke = new(2.1f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round, dashes: [4f, 3f]);
    private static readonly Stroke s_focusStroke = new(2f);

    private static readonly SegmentedOption[] s_zoomOptions =
    [
        new("Hour", "Hour"),
        new("Day", "Day"),
        new("Week", "Week"),
        new("Month", "Month"),
        new("Quarter", "Quarter"),
    ];

    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<WheelEvent> _wheelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;

    private readonly HashSet<string> _collapsedIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rect> _barRects = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rect> _portRects = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rect> _progressRects = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rect> _toggleRects = new(StringComparer.Ordinal);
    private readonly Dictionary<PlanningParts.TextCacheKey, TextLayout> _textCache = new();
    private readonly PathBuilder _pathBuilder = new();

    private TextEngine? _lastTextEngine;
    private IReadOnlyList<GanttTask> _tasks = Array.Empty<GanttTask>();
    private IReadOnlyList<GanttDependency> _dependencies = Array.Empty<GanttDependency>();
    private List<GanttRow> _rows = [];
    private Dictionary<string, int> _rowIndexById = new(StringComparer.Ordinal);
    private GanttCriticalPathResult? _cpm;
    private DateTimeOffset _origin;
    private DateTimeOffset _timelineEnd;
    private double _totalTimelineW;
    private GanttZoomLevel _zoom = GanttZoomLevel.Week;
    private GanttZoomLevel? _syncedPropZoom;
    private bool _showCriticalPath = true;
    private bool _showBaseline = true;
    private bool _showTodayLine = true;
    private bool _initialized;
    private bool _themeSubscribed;

    private double _scrollX;
    private double _scrollY;
    private float _surfaceW = 920f;
    private float _surfaceH = 440f;
    private string? _selectedTaskId;
    private string? _hoveredTaskId;
    private DragState? _drag;
    private int _paintedRowCount;
    private int _paintedColumnCount;
    private int _nextDepSeq = 1;

    // Diagnostics for virtualization tests
    internal int LastPaintedRowCount => _paintedRowCount;
    internal int LastPaintedColumnCount => _paintedColumnCount;
    internal int TotalRowCount => _rows.Count;
    internal GanttCriticalPathResult? CriticalPath => _cpm;
    internal bool TryGetBarRect(string taskId, out Rect rect) => _barRects.TryGetValue(taskId, out rect);
    internal bool TryGetLinkPortRect(string taskId, out Rect rect) => _portRects.TryGetValue(taskId, out rect);

    public GanttChart()
    {
        _paintDelegate = Paint;
        _measureDelegate = Measure;
        _pointerDownDelegate = OnPointerDown;
        _pointerMoveDelegate = OnPointerMove;
        _pointerUpDelegate = OnPointerUp;
        _pointerCancelDelegate = OnPointerCancel;
        _wheelDelegate = OnWheel;
        _keyDownDelegate = OnKeyDown;
        _themeChangedDelegate = _ => InvalidatePaint();
    }

    // ---- Public Controlled API ----
    public IReadOnlyList<GanttTask>? Tasks { get; set; }
    public IReadOnlyList<GanttDependency>? Dependencies { get; set; }
    public GanttZoomLevel Zoom { get; set; } = GanttZoomLevel.Week;
    public GanttWorkingCalendar? Calendar { get; set; }
    public DateTimeOffset? Today { get; set; }
    public bool ShowBaseline { get; set; } = true;
    public bool ShowCriticalPath { get; set; } = true;
    public bool ShowTodayLine { get; set; } = true;
    public bool ShowProgressHandles { get; set; } = true;
    public bool ReadOnly { get; set; }
    public double RowHeight { get; set; } = DefaultRowH;
    public double TreeColumnWidth { get; set; } = DefaultTreeW;
    public double Height { get; set; } = 460.0;
    public string? SelectedTaskId { get; set; }
    public string AriaLabel { get; set; } = "Gantt chart";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<GanttTaskChangeEvent>? OnTaskChange { get; set; }
    public Action<GanttDependencyCreateEvent>? OnDependencyCreate { get; set; }
    public Action<GanttTask?>? OnTaskSelect { get; set; }
    public Action<string, bool>? OnToggleCollapse { get; set; }
    public Action<GanttZoomLevel>? OnZoomChange { get; set; }

    public GanttZoomLevel ActiveZoom => _zoom;
    public double ScrollX => _scrollX;
    public double ScrollY => _scrollY;
    public IReadOnlyList<GanttRow> VisibleRows => _rows;

    // ---- Public Programmatic Commands ----

    public void SetZoom(GanttZoomLevel zoom)
    {
        if (_zoom == zoom) return;
        double centerHours = (_scrollX + Math.Max(120, _surfaceW - (float)TreeColumnWidth) * 0.5)
            / Math.Max(0.001, GanttEngine.PixelsPerHour(_zoom));
        _zoom = zoom;
        RecomputeTimelineBounds();
        double halfVp = Math.Max(120, _surfaceW - (float)TreeColumnWidth) * 0.5;
        _scrollX = ClampScrollX(centerHours * GanttEngine.PixelsPerHour(_zoom) - halfVp);
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _announcement.Value = "Zoomed Gantt chart to " + zoom;
        OnZoomChange?.Invoke(zoom);
        InvalidatePaint();
    }

    public void SetScroll(double scrollX, double scrollY)
    {
        _scrollX = ClampScrollX(scrollX);
        _scrollY = ClampScrollY(scrollY);
        InvalidatePaint();
    }

    public void ScrollToToday()
    {
        var today = Today ?? DateTimeOffset.UtcNow;
        double tx = GanttEngine.TimeToX(today, _origin, _zoom);
        double chartW = Math.Max(100.0, _surfaceW - TreeColumnWidth);
        _scrollX = ClampScrollX(tx - chartW * 0.3);
        _announcement.Value = "Scrolled to today";
        InvalidatePaint();
    }

    public void ToggleCollapse(string taskId)
    {
        bool collapsedNow = _collapsedIds.Add(taskId);
        if (!collapsedNow) _collapsedIds.Remove(taskId);
        RebuildModel();
        OnToggleCollapse?.Invoke(taskId, collapsedNow);
        _announcement.Value = (collapsedNow ? "Collapsed " : "Expanded ") + taskId;
        InvalidatePaint();
    }

    public void ExpandAll()
    {
        _collapsedIds.Clear();
        RebuildModel();
        _announcement.Value = "Expanded all WBS groups";
        InvalidatePaint();
    }

    public void CollapseAll()
    {
        _collapsedIds.Clear();
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (_tasks[i].ParentId is { Length: > 0 } pid)
            {
                _collapsedIds.Add(pid);
            }
        }
        RebuildModel();
        _announcement.Value = "Collapsed all WBS groups";
        InvalidatePaint();
    }

    public void ToggleCriticalPath()
    {
        _showCriticalPath = !_showCriticalPath;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidatePaint();
    }

    public void ToggleBaseline()
    {
        _showBaseline = !_showBaseline;
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        InvalidatePaint();
    }

    /// <summary>Moves or resizes a task programmatically respecting the configured working calendar.</summary>
    public GanttTaskChangeEvent? UpdateTaskDates(string taskId, DateTimeOffset newStart, DateTimeOffset newEnd, string kind = "move")
    {
        var task = FindTask(taskId);
        if (task is null || task.ReadOnly || ReadOnly) return null;
        var cal = Calendar ?? GanttWorkingCalendar.Default;
        DateTimeOffset finalStart = newStart;
        DateTimeOffset finalEnd = task.IsMilestone ? newStart : (newEnd < newStart ? newStart : newEnd);
        if (kind == "move" && cal.SkipNonWorkingDays && !task.IsMilestone)
        {
            var effDur = cal.EffectiveDuration(task.Start, task.End);
            (finalStart, finalEnd) = cal.SnapRange(newStart, effDur);
        }
        else if (cal.SkipNonWorkingDays && !task.IsMilestone && !cal.IsWorkingDay(finalEnd))
        {
            var d = cal.NextWorkingDay(DateOnly.FromDateTime(finalEnd.Date));
            finalEnd = new DateTimeOffset(d.ToDateTime(TimeOnly.FromTimeSpan(finalEnd.TimeOfDay)), finalEnd.Offset);
        }

        var updated = task with { Start = finalStart, End = finalEnd };
        ReplaceTaskInLocalCopy(updated);
        var evt = new GanttTaskChangeEvent(updated, task.Start, task.End, task.Progress, kind);
        OnTaskChange?.Invoke(evt);
        _announcement.Value = string.Concat("Updated ", task.Title);
        InvalidatePaint();
        return evt;
    }

    /// <summary>Updates a task's completion progress (clamped 0..1) and emits <see cref="OnTaskChange"/>.</summary>
    public GanttTaskChangeEvent? UpdateTaskProgress(string taskId, double progress)
    {
        var task = FindTask(taskId);
        if (task is null || task.ReadOnly || ReadOnly) return null;
        double clamped = Math.Clamp(progress, 0.0, 1.0);
        var updated = task with { Progress = clamped };
        ReplaceTaskInLocalCopy(updated);
        var evt = new GanttTaskChangeEvent(updated, task.Start, task.End, task.Progress, "progress");
        OnTaskChange?.Invoke(evt);
        _announcement.Value = string.Concat("Progress ", Math.Round(clamped * 100).ToString(CultureInfo.InvariantCulture), "% for ", task.Title);
        InvalidatePaint();
        return evt;
    }

    /// <summary>Validates and creates a dependency if non-cyclic, returning true when accepted.</summary>
    public bool TryCreateDependency(string fromTaskId, string toTaskId, GanttDependencyType type = GanttDependencyType.FinishToStart)
    {
        if (ReadOnly || string.Equals(fromTaskId, toTaskId, StringComparison.Ordinal)) return false;
        if (FindTask(fromTaskId) is null || FindTask(toTaskId) is null) return false;
        if (GanttEngine.WouldCreateCycle(_dependencies, fromTaskId, toTaskId))
        {
            _announcement.Value = "Dependency rejected: would create a cycle";
            return false;
        }
        for (int i = 0; i < _dependencies.Count; i++)
        {
            if (string.Equals(_dependencies[i].FromTaskId, fromTaskId, StringComparison.Ordinal)
                && string.Equals(_dependencies[i].ToTaskId, toTaskId, StringComparison.Ordinal))
            {
                return false;
            }
        }
        var next = new List<GanttDependency>(_dependencies.Count + 1);
        next.AddRange(_dependencies);
        next.Add(new GanttDependency("dep-gen-" + (_nextDepSeq++).ToString(CultureInfo.InvariantCulture), fromTaskId, toTaskId, type));
        _dependencies = next;
        RebuildModel();
        OnDependencyCreate?.Invoke(new GanttDependencyCreateEvent(fromTaskId, toTaskId, type));
        _announcement.Value = "Created dependency from " + fromTaskId + " to " + toTaskId;
        InvalidatePaint();
        return true;
    }

    // ---- Lifecycle ----
    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    protected override Node Build()
    {
        SyncProps();

        var toolbar = new GanttToolbarLeaf
        {
            Owner = this,
            Version = _toolbarVersion,
        };

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full flex-1 min-h-0 select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = AriaLabel,
            OnPointerDown = _pointerDownDelegate,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
        };
        surface.Attributes["data-slot"] = "arc-gantt-surface";

        var body = new Div
        {
            Class = "relative flex flex-1 min-h-0 min-w-0 flex-col overflow-hidden bg-surface",
            Style = string.Create(CultureInfo.InvariantCulture, $"height: {Math.Max(180, Height):0}px;"),
            Children = [surface],
        };

        var root = new Div
        {
            Children = [toolbar, body, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-gantt-chart",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private void SyncProps()
    {
        var tasks = Tasks ?? Array.Empty<GanttTask>();
        var deps = Dependencies ?? Array.Empty<GanttDependency>();
        bool dataChanged = !ReferenceEquals(_tasks, tasks) || !ReferenceEquals(_dependencies, deps);

        if (!_initialized)
        {
            _initialized = true;
            _zoom = Zoom;
            _syncedPropZoom = Zoom;
            _showCriticalPath = ShowCriticalPath;
            _showBaseline = ShowBaseline;
            _showTodayLine = ShowTodayLine;
        }
        else if (_syncedPropZoom != Zoom)
        {
            _syncedPropZoom = Zoom;
            _zoom = Zoom;
        }

        _selectedTaskId = SelectedTaskId ?? _selectedTaskId;

        if (dataChanged)
        {
            _tasks = tasks;
            _dependencies = deps;
            RebuildModel();
        }
    }

    private void RebuildModel()
    {
        var cal = Calendar ?? GanttWorkingCalendar.Default;
        _cpm = GanttEngine.ComputeCriticalPath(_tasks, _dependencies, cal);
        _rows = GanttEngine.BuildRows(_tasks, _collapsedIds, _cpm);
        _rowIndexById = new Dictionary<string, int>(_rows.Count, StringComparer.Ordinal);
        for (int i = 0; i < _rows.Count; i++)
        {
            _rowIndexById[_rows[i].Task.Id] = i;
        }
        RecomputeTimelineBounds();
    }

    private void RecomputeTimelineBounds()
    {
        var today = Today ?? DateTimeOffset.UtcNow;
        (_origin, _timelineEnd) = GanttEngine.ComputeTimelineBounds(_tasks, today, _zoom);
        _totalTimelineW = Math.Max(400.0, GanttEngine.TimeToX(_timelineEnd, _origin, _zoom));
    }

    private GanttTask? FindTask(string id)
    {
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (string.Equals(_tasks[i].Id, id, StringComparison.Ordinal)) return _tasks[i];
        }
        return null;
    }

    private void ReplaceTaskInLocalCopy(GanttTask updated)
    {
        var next = new List<GanttTask>(_tasks.Count);
        for (int i = 0; i < _tasks.Count; i++)
        {
            next.Add(string.Equals(_tasks[i].Id, updated.Id, StringComparison.Ordinal) ? updated : _tasks[i]);
        }
        _tasks = next;
        RebuildModel();
    }

    private Size Measure(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 920f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0 ? ctx.AvailableHeight : (float)Math.Max(180, Height);
        _surfaceW = w;
        _surfaceH = h;
        return new Size(w, h);
    }

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }

        _surfaceW = MathF.Max(120f, bounds.Width);
        _surfaceH = MathF.Max(120f, bounds.Height);
        float treeW = MathF.Min(_surfaceW * 0.48f, MathF.Max(120f, (float)TreeColumnWidth));
        float rowH = MathF.Max(22f, (float)RowHeight);
        float chartX0 = bounds.Left + treeW;
        float chartW = MathF.Max(60f, bounds.Width - treeW);
        float bodyTop = bounds.Top + HeaderH;
        float bodyH = MathF.Max(40f, bounds.Height - HeaderH);

        var tokens = ArcThemeManager.PeekTokens();
        var cal = Calendar ?? GanttWorkingCalendar.Default;
        var today = Today ?? DateTimeOffset.UtcNow;

        dc.FillRect(bounds, tokens.Surface);

        _barRects.Clear();
        _portRects.Clear();
        _progressRects.Clear();
        _toggleRects.Clear();

        // Virtualized row & column ranges
        var rowRange = GanttEngine.ComputeVisibleRowRange(_rows.Count, _scrollY, bodyH, rowH, overscan: 2);
        var colRange = GanttEngine.ComputeVisibleColumnRange(_origin, _totalTimelineW, _scrollX, chartW, _zoom, overscan: 1);
        _paintedRowCount = rowRange.Count;
        _paintedColumnCount = colRange.Count;

        double stepHours = GanttEngine.ColumnStepHours(_zoom);
        double pph = GanttEngine.PixelsPerHour(_zoom);
        float colW = (float)(stepHours * pph);

        // 1. Timeline Header (virtualized columns only)
        dc.Save();
        dc.ClipRect(new Rect(chartX0, bounds.Top, chartW, HeaderH), antiAlias: false);
        dc.FillRect(new Rect(chartX0, bounds.Top, chartW, HeaderH), tokens.SurfaceMuted);
        var mutedPaint = new Paint(tokens.TextMuted);
        var fgPaint = new Paint(tokens.Foreground);
        var secondaryPaint = new Paint(tokens.TextSecondary);

        for (int c = colRange.StartIndex; c < colRange.EndIndexExclusive; c++)
        {
            var colStart = _origin + TimeSpan.FromHours(c * stepHours);
            float cx = chartX0 + (float)(c * colW - _scrollX);
            if (_zoom == GanttZoomLevel.Day || _zoom == GanttZoomLevel.Hour)
            {
                if (!cal.IsWorkingDay(colStart))
                {
                    dc.FillRect(new Rect(cx, bounds.Top, colW, HeaderH), ArcColor.WithOpacity(tokens.Border, 0.35));
                }
            }
            dc.DrawLine(new Point(cx, bounds.Top), new Point(cx, bounds.Top + HeaderH), tokens.BorderSubtle, s_gridStroke);
            string label = FormatColumnHeader(colStart, _zoom);
            var tl = PlanningParts.GetText(_textCache, engine, label, 11f, FontWeight.Medium, tabular: true, MathF.Max(28f, colW - 6f), ellipsis: true);
            tl.Paint(dc, new Point(cx + 6f, bounds.Top + (HeaderH - tl.Height) * 0.5f), secondaryPaint);
        }
        dc.Restore();

        // 2. Chart Body (virtualized columns + virtualized rows)
        dc.Save();
        dc.ClipRect(new Rect(chartX0, bodyTop, chartW, bodyH), antiAlias: false);

        for (int c = colRange.StartIndex; c < colRange.EndIndexExclusive; c++)
        {
            var colStart = _origin + TimeSpan.FromHours(c * stepHours);
            float cx = chartX0 + (float)(c * colW - _scrollX);
            if ((_zoom == GanttZoomLevel.Day || _zoom == GanttZoomLevel.Hour) && !cal.IsWorkingDay(colStart))
            {
                dc.FillRect(new Rect(cx, bodyTop, colW, bodyH), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.85));
            }
            dc.DrawLine(new Point(cx, bodyTop), new Point(cx, bounds.Bottom), tokens.BorderSubtle, s_gridStroke);
        }

        // Row gridlines & hover/selection stripes
        for (int r = rowRange.StartIndex; r < rowRange.EndIndexExclusive; r++)
        {
            var row = _rows[r];
            float ry = bodyTop + (float)(r * rowH - _scrollY);
            if (string.Equals(_selectedTaskId, row.Task.Id, StringComparison.Ordinal))
            {
                dc.FillRect(new Rect(chartX0, ry, chartW, rowH), ArcColor.WithOpacity(tokens.AccentSubtle, 0.6));
            }
            else if (string.Equals(_hoveredTaskId, row.Task.Id, StringComparison.Ordinal))
            {
                dc.FillRect(new Rect(chartX0, ry, chartW, rowH), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.7));
            }
            dc.DrawLine(new Point(chartX0, ry + rowH), new Point(bounds.Right, ry + rowH), tokens.BorderSubtle, s_gridStroke);
        }

        // Dependency arrows
        for (int i = 0; i < _dependencies.Count; i++)
        {
            var dep = _dependencies[i];
            if (!_rowIndexById.TryGetValue(dep.FromTaskId, out int fromRow) || !_rowIndexById.TryGetValue(dep.ToTaskId, out int toRow)) continue;
            // Skip edges completely outside viewport vertically
            if (Math.Max(fromRow, toRow) < rowRange.StartIndex - 1 || Math.Min(fromRow, toRow) > rowRange.EndIndexExclusive + 1) continue;
            DrawDependencyArrow(dc, dep, _rows[fromRow], _rows[toRow], fromRow, toRow, chartX0, bodyTop, rowH, tokens);
        }

        // Task bars (virtualized rows only)
        for (int r = rowRange.StartIndex; r < rowRange.EndIndexExclusive; r++)
        {
            DrawTaskBar(dc, _rows[r], r, chartX0, bodyTop, rowH, bounds.Left, bounds.Top, tokens);
        }

        // Live drag-to-create dependency wire
        if (_drag is { Mode: DragMode.Link, SourceTaskId: { } srcId } && _portRects.TryGetValue(srcId, out var pr))
        {
            var startPt = new Point(bounds.Left + pr.Left + pr.Width * 0.5f, bounds.Top + pr.Top + pr.Height * 0.5f);
            var endPt = new Point(bounds.Left + (float)_drag.CurrentX, bounds.Top + (float)_drag.CurrentY);
            dc.DrawLine(startPt, endPt, tokens.Accent, s_dashStroke);
            dc.FillCircle(endPt, 4f, tokens.Accent);
        }

        // Today line
        if (_showTodayLine)
        {
            float tx = chartX0 + (float)(GanttEngine.TimeToX(today, _origin, _zoom) - _scrollX);
            if (tx >= chartX0 && tx <= bounds.Right)
            {
                dc.DrawLine(new Point(tx, bounds.Top), new Point(tx, bounds.Bottom), tokens.Danger, new Stroke(1.6f));
                dc.FillRoundRect(new RoundRect(new Rect(tx - 20f, bounds.Top + HeaderH - 16f, 40f, 15f), 4f), tokens.Danger);
                var todayLbl = PlanningParts.GetText(_textCache, engine, "Today", 9.5f, FontWeight.SemiBold, false, 36f);
                todayLbl.Paint(dc, new Point(tx - todayLbl.Width * 0.5f, bounds.Top + HeaderH - 14.5f), new Paint(tokens.Background));
            }
        }

        if (_rows.Count == 0)
        {
            var empty = PlanningParts.GetText(_textCache, engine, "No tasks scheduled", 13f, FontWeight.Medium, false, chartW - 24f);
            empty.Paint(dc, new Point(chartX0 + (chartW - empty.Width) * 0.5f, bodyTop + 40f), mutedPaint);
        }

        dc.Restore();

        // 3. Pinned Left WBS Tree Column
        dc.FillRect(new Rect(bounds.Left, bounds.Top, treeW, HeaderH), tokens.SurfaceMuted);
        var wbsHeader = PlanningParts.GetText(_textCache, engine, "WBS / Task", 11.5f, FontWeight.SemiBold, false, treeW - 20f);
        wbsHeader.Paint(dc, new Point(bounds.Left + 12f, bounds.Top + (HeaderH - wbsHeader.Height) * 0.5f), secondaryPaint);

        dc.Save();
        dc.ClipRect(new Rect(bounds.Left, bodyTop, treeW, bodyH), antiAlias: false);
        for (int r = rowRange.StartIndex; r < rowRange.EndIndexExclusive; r++)
        {
            var row = _rows[r];
            float ry = bodyTop + (float)(r * rowH - _scrollY);
            if (string.Equals(_selectedTaskId, row.Task.Id, StringComparison.Ordinal))
            {
                dc.FillRect(new Rect(bounds.Left, ry, treeW, rowH), ArcColor.WithOpacity(tokens.AccentSubtle, 0.55));
            }
            dc.DrawLine(new Point(bounds.Left, ry + rowH), new Point(bounds.Left + treeW, ry + rowH), tokens.BorderSubtle, s_gridStroke);

            float indent = 10f + row.Depth * 14f;
            float cy = ry + rowH * 0.5f;
            if (row.HasChildren)
            {
                var trLocal = new Rect(indent - 2f, ry - bounds.Top + 6f, 18f, rowH - 12f);
                _toggleRects[row.Task.Id] = trLocal;
                DrawChevron(dc, indent + 6f, cy, row.IsCollapsed, tokens.TextSecondary);
            }
            string labelText = string.Concat(row.WbsCode, " ", row.Task.Title);
            float textX = indent + 18f;
            float avail = MathF.Max(20f, treeW - (textX - bounds.Left) - 8f);
            var tl = PlanningParts.GetText(
                _textCache, engine, labelText, 12f,
                row.HasChildren || row.Task.IsSummary ? FontWeight.SemiBold : FontWeight.Normal,
                tabular: false, avail, ellipsis: true);
            tl.Paint(dc, new Point(bounds.Left + textX, cy - tl.Height * 0.5f), row.IsCritical && _showCriticalPath ? new Paint(tokens.Danger) : fgPaint);
        }
        dc.Restore();

        // Dividers
        dc.DrawLine(new Point(bounds.Left, bodyTop), new Point(bounds.Right, bodyTop), tokens.Border, s_gridStroke);
        dc.DrawLine(new Point(chartX0, bounds.Top), new Point(chartX0, bounds.Bottom), tokens.Border, s_gridStroke);
    }

    private void DrawTaskBar(
        DrawingContext dc,
        GanttRow row,
        int rowIndex,
        float chartX0,
        float bodyTop,
        float rowH,
        float originLeft,
        float originTop,
        ArcDesignTokens tokens)
    {
        float ry = bodyTop + (float)(rowIndex * rowH - _scrollY);
        float barH = MathF.Min(22f, rowH - 10f);
        float barY = ry + (rowH - barH) * 0.5f;

        // Baseline comparison bar
        if (_showBaseline && row.Task.BaselineStart is { } bs && row.Task.BaselineEnd is { } be)
        {
            float bx1 = chartX0 + (float)(GanttEngine.TimeToX(bs, _origin, _zoom) - _scrollX);
            float bx2 = chartX0 + (float)(GanttEngine.TimeToX(be, _origin, _zoom) - _scrollX);
            float bw = MathF.Max(4f, bx2 - bx1);
            dc.FillRoundRect(new RoundRect(new Rect(bx1, barY + barH - 2f, bw, 4f), 2f), ArcColor.WithOpacity(tokens.TextMuted, 0.45));
        }

        bool isCritical = _showCriticalPath && row.IsCritical;
        bool isSelected = string.Equals(_selectedTaskId, row.Task.Id, StringComparison.Ordinal);
        Color baseColor = row.Task.Color ?? (isCritical ? tokens.Danger : (row.HasChildren || row.Task.IsSummary ? tokens.Foreground : tokens.Accent));

        float x1 = chartX0 + (float)(GanttEngine.TimeToX(row.EffectiveStart, _origin, _zoom) - _scrollX);
        float x2 = chartX0 + (float)(GanttEngine.TimeToX(row.EffectiveEnd, _origin, _zoom) - _scrollX);

        if (row.Task.IsMilestone)
        {
            float half = barH * 0.46f;
            float cy = ry + rowH * 0.5f;
            _pathBuilder.Clear();
            _pathBuilder.MoveTo(x1, cy - half).LineTo(x1 + half, cy).LineTo(x1, cy + half).LineTo(x1 - half, cy).Close();
            dc.FillPath(_pathBuilder.ToPath(), baseColor);
            var mRect = new Rect(x1 - half - originLeft, cy - half - originTop, half * 2f, half * 2f);
            _barRects[row.Task.Id] = mRect;
            _portRects[row.Task.Id] = new Rect(mRect.Right + 2f, cy - PortRadiusPx - originTop, PortRadiusPx * 2f, PortRadiusPx * 2f);
            return;
        }

        float barW = MathF.Max(8f, x2 - x1);
        var barRect = new Rect(x1, barY, barW, barH);
        _barRects[row.Task.Id] = new Rect(x1 - originLeft, barY - originTop, barW, barH);

        if (row.HasChildren || row.Task.IsSummary)
        {
            dc.FillRoundRect(new RoundRect(new Rect(x1, barY + barH * 0.35f, barW, 6f), 2f), ArcColor.WithOpacity(baseColor, 0.85));
        }
        else
        {
            dc.FillRoundRect(new RoundRect(barRect, 5f), ArcColor.WithOpacity(baseColor, 0.28));
            float fillW = MathF.Max(0f, MathF.Min(barW, barW * (float)row.EffectiveProgress));
            if (fillW > 1f)
            {
                dc.FillRoundRect(new RoundRect(new Rect(x1, barY, fillW, barH), 5f), baseColor);
            }
            dc.StrokeRoundRect(new RoundRect(barRect, 5f), isSelected ? tokens.FocusRing : baseColor, isSelected ? s_focusStroke : s_gridStroke);

            if (ShowProgressHandles && !ReadOnly && !row.Task.ReadOnly && (isSelected || string.Equals(_hoveredTaskId, row.Task.Id, StringComparison.Ordinal)))
            {
                float px = x1 + fillW;
                float py = barY + barH + 1f;
                dc.FillCircle(new Point(px, py), 4f, tokens.Foreground);
                _progressRects[row.Task.Id] = new Rect(px - 6f - originLeft, py - 6f - originTop, 12f, 12f);
            }
        }

        // Link connector port (for drag-to-create dependencies)
        float portX = x1 + barW + 8f;
        float portY = ry + rowH * 0.5f;
        _portRects[row.Task.Id] = new Rect(portX - PortRadiusPx - originLeft, portY - PortRadiusPx - originTop, PortRadiusPx * 2f, PortRadiusPx * 2f);
        if (!ReadOnly && (isSelected || string.Equals(_hoveredTaskId, row.Task.Id, StringComparison.Ordinal)))
        {
            dc.FillCircle(new Point(portX, portY), PortRadiusPx - 1f, tokens.Surface);
            _pathBuilder.Clear();
            _pathBuilder.AddCircle(new Point(portX, portY), PortRadiusPx - 1f);
            dc.StrokePath(_pathBuilder.ToPath(), tokens.Accent, s_arrowStroke);
        }
    }

    private void DrawDependencyArrow(
        DrawingContext dc,
        GanttDependency dep,
        GanttRow from,
        GanttRow to,
        int fromRow,
        int toRow,
        float chartX0,
        float bodyTop,
        float rowH,
        ArcDesignTokens tokens)
    {
        float fromX = chartX0 + (float)(GanttEngine.TimeToX(
            dep.Type is GanttDependencyType.StartToStart or GanttDependencyType.StartToFinish ? from.EffectiveStart : from.EffectiveEnd,
            _origin, _zoom) - _scrollX);
        float toX = chartX0 + (float)(GanttEngine.TimeToX(
            dep.Type is GanttDependencyType.FinishToFinish or GanttDependencyType.StartToFinish ? to.EffectiveEnd : to.EffectiveStart,
            _origin, _zoom) - _scrollX);
        float fromY = bodyTop + (float)(fromRow * rowH - _scrollY) + rowH * 0.5f;
        float toY = bodyTop + (float)(toRow * rowH - _scrollY) + rowH * 0.5f;

        bool critical = _showCriticalPath && (_cpm?.CriticalDependencyIds.Contains(dep.Id) ?? false);
        var color = critical ? tokens.Danger : tokens.TextMuted;
        var stroke = critical ? s_criticalStroke : s_arrowStroke;
        float midX = MathF.Max(fromX + 10f, toX - 10f);

        _pathBuilder.Clear();
        _pathBuilder.MoveTo(fromX, fromY).LineTo(midX, fromY).LineTo(midX, toY).LineTo(toX, toY);
        dc.StrokePath(_pathBuilder.ToPath(), color, stroke);
        // Arrowhead
        _pathBuilder.Clear();
        _pathBuilder.MoveTo(toX - 5f, toY - 3.5f).LineTo(toX, toY).LineTo(toX - 5f, toY + 3.5f);
        dc.StrokePath(_pathBuilder.ToPath(), color, stroke);
    }

    private static void DrawChevron(DrawingContext dc, float cx, float cy, bool collapsed, Color color)
    {
        var stroke = new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round);
        if (collapsed)
        {
            dc.DrawLine(new Point(cx - 2f, cy - 3.5f), new Point(cx + 2f, cy), color, stroke);
            dc.DrawLine(new Point(cx + 2f, cy), new Point(cx - 2f, cy + 3.5f), color, stroke);
        }
        else
        {
            dc.DrawLine(new Point(cx - 3.5f, cy - 2f), new Point(cx, cy + 2f), color, stroke);
            dc.DrawLine(new Point(cx, cy + 2f), new Point(cx + 3.5f, cy - 2f), color, stroke);
        }
    }

    private static string FormatColumnHeader(DateTimeOffset dt, GanttZoomLevel zoom) => zoom switch
    {
        GanttZoomLevel.Hour => dt.ToString("HH:mm", CultureInfo.InvariantCulture),
        GanttZoomLevel.Day => dt.ToString("MMM d", CultureInfo.InvariantCulture),
        GanttZoomLevel.Week => dt.ToString("MMM d", CultureInfo.InvariantCulture),
        GanttZoomLevel.Month => dt.ToString("MMM yyyy", CultureInfo.InvariantCulture),
        GanttZoomLevel.Quarter => string.Create(CultureInfo.InvariantCulture, $"Q{(dt.Month - 1) / 3 + 1} {dt.Year}"),
        _ => dt.ToString("MMM d", CultureInfo.InvariantCulture),
    };

    // ---- Pointer & Keyboard Interaction ----
    private void OnPointerDown(PointerEvent e)
    {
        var pt = e.Position;
        // 1. Check collapse chevrons
        foreach (var kv in _toggleRects)
        {
            if (kv.Value.Contains(pt))
            {
                ToggleCollapse(kv.Key);
                return;
            }
        }
        // 2. Check link ports (drag-to-create dependency)
        if (!ReadOnly)
        {
            foreach (var kv in _portRects)
            {
                if (kv.Value.Contains(pt))
                {
                    _drag = new DragState(e.PointerId, DragMode.Link, kv.Key, pt.X, pt.Y, default, default, 0);
                    _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                    return;
                }
            }
            // 3. Check progress handles
            foreach (var kv in _progressRects)
            {
                if (kv.Value.Contains(pt))
                {
                    var t = FindTask(kv.Key);
                    if (t is not null && !t.ReadOnly)
                    {
                        _drag = new DragState(e.PointerId, DragMode.Progress, kv.Key, pt.X, pt.Y, t.Start, t.End, t.Progress);
                        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                        return;
                    }
                }
            }
        }
        // 4. Check task bars (move / resize edges)
        foreach (var kv in _barRects)
        {
            if (kv.Value.Contains(pt))
            {
                var task = FindTask(kv.Key);
                if (task is null) break;
                _selectedTaskId = task.Id;
                OnTaskSelect?.Invoke(task);
                InvalidatePaint();
                if (ReadOnly || task.ReadOnly) return;

                DragMode mode = DragMode.Move;
                if (!task.IsMilestone && kv.Value.Width > EdgeHandlePx * 2.5f)
                {
                    if (pt.X <= kv.Value.Left + EdgeHandlePx) mode = DragMode.ResizeLeft;
                    else if (pt.X >= kv.Value.Right - EdgeHandlePx) mode = DragMode.ResizeRight;
                }
                _drag = new DragState(e.PointerId, mode, task.Id, pt.X, pt.Y, task.Start, task.End, task.Progress);
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
                return;
            }
        }
        // 5. Pan empty timeline
        _drag = new DragState(e.PointerId, DragMode.Pan, null, pt.X, pt.Y, default, default, 0)
        {
            OrigScrollX = _scrollX,
            OrigScrollY = _scrollY,
        };
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnPointerMove(PointerEvent e)
    {
        var pt = e.Position;
        if (_drag is not null && _drag.PointerId == e.PointerId)
        {
            _drag.CurrentX = pt.X;
            _drag.CurrentY = pt.Y;
            if (_drag.Mode == DragMode.Pan)
            {
                _scrollX = ClampScrollX(_drag.OrigScrollX - (pt.X - _drag.StartX));
                _scrollY = ClampScrollY(_drag.OrigScrollY - (pt.Y - _drag.StartY));
            }
            InvalidatePaint();
            return;
        }

        string? hovered = null;
        foreach (var kv in _barRects)
        {
            if (kv.Value.Contains(pt)) { hovered = kv.Key; break; }
        }
        if (!string.Equals(_hoveredTaskId, hovered, StringComparison.Ordinal))
        {
            _hoveredTaskId = hovered;
            InvalidatePaint();
        }
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (_drag is null || _drag.PointerId != e.PointerId) return;
        var d = _drag;
        _drag = null;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);

        double dx = e.Position.X - d.StartX;
        if (d.Mode == DragMode.Link && d.SourceTaskId is not null)
        {
            foreach (var kv in _barRects)
            {
                if (kv.Value.Contains(e.Position) && !string.Equals(kv.Key, d.SourceTaskId, StringComparison.Ordinal))
                {
                    TryCreateDependency(d.SourceTaskId, kv.Key);
                    break;
                }
            }
            InvalidatePaint();
            return;
        }

        if (d.SourceTaskId is null || d.Mode == DragMode.Pan || Math.Abs(dx) < 2.0) return;

        double deltaHours = dx / Math.Max(0.001, GanttEngine.PixelsPerHour(_zoom));
        var delta = TimeSpan.FromHours(deltaHours);
        switch (d.Mode)
        {
            case DragMode.Move:
                UpdateTaskDates(d.SourceTaskId, d.OrigStart + delta, d.OrigEnd + delta, "move");
                break;
            case DragMode.ResizeLeft:
                UpdateTaskDates(d.SourceTaskId, d.OrigStart + delta, d.OrigEnd, "resize");
                break;
            case DragMode.ResizeRight:
                UpdateTaskDates(d.SourceTaskId, d.OrigStart, d.OrigEnd + delta, "resize");
                break;
            case DragMode.Progress:
                if (_barRects.TryGetValue(d.SourceTaskId, out var bar) && bar.Width > 1f)
                {
                    double p = (e.Position.X - bar.Left) / bar.Width;
                    UpdateTaskProgress(d.SourceTaskId, p);
                }
                break;
        }
    }

    private void OnPointerCancel(PointerEvent e)
    {
        if (_drag is not null && _drag.PointerId == e.PointerId)
        {
            _drag = null;
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            InvalidatePaint();
        }
    }

    private void OnWheel(WheelEvent e)
    {
        double dx = Math.Abs(e.DeltaX) > 0.01f ? e.DeltaX : ((e.Modifiers & KeyModifiers.Shift) != 0 ? e.DeltaY : 0);
        double dy = Math.Abs(e.DeltaX) > 0.01f || (e.Modifiers & KeyModifiers.Shift) != 0 ? 0 : e.DeltaY;
        _scrollX = ClampScrollX(_scrollX + dx);
        _scrollY = ClampScrollY(_scrollY + dy);
        InvalidatePaint();
    }

    private void OnKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                StepSelectedRow(1);
                break;
            case "ArrowUp":
                StepSelectedRow(-1);
                break;
            case "ArrowRight":
                SetScroll(_scrollX + 60, _scrollY);
                break;
            case "ArrowLeft":
                SetScroll(_scrollX - 60, _scrollY);
                break;
            case "Enter":
            case " ":
            case "Space":
                if (_selectedTaskId is not null) ToggleCollapse(_selectedTaskId);
                break;
            case "+":
            case "=":
                if (_zoom > GanttZoomLevel.Hour) SetZoom(_zoom - 1);
                break;
            case "-":
                if (_zoom < GanttZoomLevel.Quarter) SetZoom(_zoom + 1);
                break;
        }
    }

    private void StepSelectedRow(int delta)
    {
        if (_rows.Count == 0) return;
        int cur = _selectedTaskId is not null && _rowIndexById.TryGetValue(_selectedTaskId, out int idx) ? idx : 0;
        int next = Math.Clamp(cur + delta, 0, _rows.Count - 1);
        _selectedTaskId = _rows[next].Task.Id;
        OnTaskSelect?.Invoke(_rows[next].Task);
        InvalidatePaint();
    }

    private double ClampScrollX(double v)
    {
        double chartW = Math.Max(80.0, _surfaceW - TreeColumnWidth);
        return Math.Clamp(v, 0.0, Math.Max(0.0, _totalTimelineW - chartW));
    }

    private double ClampScrollY(double v)
    {
        double bodyH = Math.Max(40.0, _surfaceH - HeaderH);
        double totalH = _rows.Count * Math.Max(22.0, RowHeight);
        return Math.Clamp(v, 0.0, Math.Max(0.0, totalH - bodyH));
    }

    private void InvalidatePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private enum DragMode { Pan, Move, ResizeLeft, ResizeRight, Progress, Link }

    private sealed class DragState(
        long pointerId, DragMode mode, string? sourceTaskId, double startX, double startY,
        DateTimeOffset origStart, DateTimeOffset origEnd, double origProgress)
    {
        public long PointerId { get; } = pointerId;
        public DragMode Mode { get; } = mode;
        public string? SourceTaskId { get; } = sourceTaskId;
        public double StartX { get; } = startX;
        public double StartY { get; } = startY;
        public double CurrentX { get; set; } = startX;
        public double CurrentY { get; set; } = startY;
        public DateTimeOffset OrigStart { get; } = origStart;
        public DateTimeOffset OrigEnd { get; } = origEnd;
        public double OrigProgress { get; } = origProgress;
        public double OrigScrollX { get; set; }
        public double OrigScrollY { get; set; }
    }

    private sealed partial class GanttToolbarLeaf : Component
    {
        public required GanttChart Owner { get; set; }
        public required State<int> Version { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var left = new Div
            {
                Class = "flex items-center gap-2 flex-wrap",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_zoomOptions,
                        Value = Owner._zoom.ToString(),
                        Size = ControlSize.Small,
                        OnValueChange = v =>
                        {
                            if (Enum.TryParse<GanttZoomLevel>(v, ignoreCase: true, out var z))
                            {
                                Owner.SetZoom(z);
                            }
                        },
                    },
                    PlanningParts.ToolbarButton("Today", Owner.ScrollToToday, ArcIcons.Calendar),
                ],
            };

            var right = new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap",
                Children =
                [
                    PlanningParts.ToolbarButton("Critical path", Owner.ToggleCriticalPath, active: Owner._showCriticalPath),
                    PlanningParts.ToolbarButton("Baseline", Owner.ToggleBaseline, active: Owner._showBaseline),
                    PlanningParts.ToolbarButton("Expand", Owner.ExpandAll, ariaLabel: "Expand all"),
                    PlanningParts.ToolbarButton("Collapse", Owner.CollapseAll, ariaLabel: "Collapse all"),
                ],
            };

            return new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border bg-surface-raised px-3 py-2 flex-wrap",
                Children = [left, right],
            };
        }
    }
}
