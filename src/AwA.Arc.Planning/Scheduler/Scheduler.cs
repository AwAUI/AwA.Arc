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
/// Unified, controlled scheduling control supporting <c>Day</c>, <c>WorkWeek</c>, <c>Week</c>,
/// <c>Month</c>, <c>Agenda</c>, and <c>ResourceTimeline</c> views (with cross-resource drag),
/// drag move and edge-resize (including on Month view), RFC 5545 RRULE recurrence expansion,
/// single-vs-series edit callbacks, overlap clustering layout, and real-time conflict detection badges.
/// </summary>
public sealed partial class Scheduler : Component
{
    private const float HeaderH = 38f;
    private const float TimeGutterW = 58f;
    private const float ResourceGutterW = 148f;
    private const float HourH = 44f;
    private const float ResourceRowH = 54f;
    private const float EdgePx = 7f;

    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_conflictStroke = new(1.6f);

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("Day", "Day"),
        new("WorkWeek", "Work Week"),
        new("Week", "Week"),
        new("Month", "Month"),
        new("Agenda", "Agenda"),
        new("ResourceTimeline", "Resources"),
    ];

    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<PendingRecurringEdit?> _pendingScope = new((PendingRecurringEdit?)null);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _surfaceRef = new();

    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerUpDelegate;
    private readonly Action<PointerEvent> _pointerCancelDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;

    private readonly Dictionary<PlanningParts.TextCacheKey, TextLayout> _textCache = new();
    private readonly List<OccurrenceHit> _hits = [];
    private readonly Dictionary<int, Rect> _monthCellRects = new();
    private readonly Dictionary<string, Rect> _resourceLaneRects = new(StringComparer.Ordinal);
    private TextEngine? _lastTextEngine;

    private IReadOnlyList<SchedulerEvent> _events = Array.Empty<SchedulerEvent>();
    private IReadOnlyList<SchedulerResource> _resources = Array.Empty<SchedulerResource>();
    private List<SchedulerEventOccurrence> _occurrences = [];
    private List<SchedulerConflict> _conflicts = [];
    private List<DateOnly> _visibleDays = [];
    private SchedulerView _view = SchedulerView.Week;
    private SchedulerView? _syncedPropView;
    private DateOnly _date = DateOnly.FromDateTime(DateTime.UtcNow.Date);
    private DateOnly? _syncedPropDate;
    private string? _selectedOccurrenceId;
    private DragSession? _drag;
    private float _surfaceW = 920f;
    private float _surfaceH = 540f;
    private bool _initialized;
    private bool _themeSubscribed;

    internal int ConflictCount => _conflicts.Count;
    internal IReadOnlyList<SchedulerConflict> Conflicts => _conflicts;
    internal IReadOnlyList<SchedulerEventOccurrence> VisibleOccurrences => _occurrences;
    internal bool TryGetOccurrenceRect(string occurrenceId, out Rect rect)
    {
        for (int i = 0; i < _hits.Count; i++)
        {
            if (string.Equals(_hits[i].Occurrence.OccurrenceId, occurrenceId, StringComparison.Ordinal))
            {
                rect = _hits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    public Scheduler()
    {
        _paintDelegate = Paint;
        _measureDelegate = Measure;
        _pointerDownDelegate = OnPointerDown;
        _pointerMoveDelegate = OnPointerMove;
        _pointerUpDelegate = OnPointerUp;
        _pointerCancelDelegate = OnPointerCancel;
        _keyDownDelegate = OnKeyDown;
        _themeChangedDelegate = _ => InvalidatePaint();
    }

    // ---- Public Controlled API ----
    public IReadOnlyList<SchedulerEvent>? Events { get; set; }
    public IReadOnlyList<SchedulerResource>? Resources { get; set; }
    public SchedulerView View { get; set; } = SchedulerView.Week;
    public DateOnly? Date { get; set; }
    public int StartHour { get; set; } = 8;
    public int EndHour { get; set; } = 20;
    public DayOfWeek WeekStart { get; set; } = DayOfWeek.Monday;
    public bool ReadOnly { get; set; }
    public double Height { get; set; } = 560.0;
    public string AriaLabel { get; set; } = "Scheduler";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<SchedulerView>? OnViewChange { get; set; }
    public Action<DateOnly>? OnDateChange { get; set; }
    public Action<SchedulerEventOccurrence?>? OnEventSelect { get; set; }
    public Action<SchedulerEventChangeEvent>? OnEventChange { get; set; }
    public Action<IReadOnlyList<SchedulerConflict>>? OnConflictsChange { get; set; }

    public SchedulerView ActiveView => _view;
    public DateOnly ActiveDate => _date;

    // ---- Public Programmatic Commands ----

    public void SetView(SchedulerView view)
    {
        if (_view == view) return;
        _view = view;
        RebuildModel();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _announcement.Value = "Switched scheduler to " + view;
        OnViewChange?.Invoke(view);
        InvalidatePaint();
    }

    public void SetDate(DateOnly date)
    {
        if (_date == date) return;
        _date = date;
        RebuildModel();
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        OnDateChange?.Invoke(date);
        InvalidatePaint();
    }

    public void Navigate(int direction)
    {
        int sign = Math.Sign(direction);
        if (sign == 0) return;
        var next = _view switch
        {
            SchedulerView.Day or SchedulerView.ResourceTimeline => _date.AddDays(sign),
            SchedulerView.Month => _date.AddMonths(sign),
            SchedulerView.Agenda => _date.AddDays(sign * 14),
            _ => _date.AddDays(sign * 7),
        };
        SetDate(next);
    }

    public void GoToday() => SetDate(DateOnly.FromDateTime(DateTime.UtcNow.Date));

    /// <summary>
    /// Programmatically moves or resizes an occurrence, optionally prompting for Single vs Series
    /// scope when the event is recurring and <paramref name="scope"/> is null.
    /// </summary>
    public void RequestEventChange(
        SchedulerEventOccurrence occ,
        DateTimeOffset newStart,
        DateTimeOffset newEnd,
        string? newResourceId,
        SchedulerEditScope? scope = null,
        string changeKind = "move")
    {
        if (ReadOnly || occ.SourceEvent.ReadOnly) return;
        if (newEnd <= newStart) newEnd = newStart.AddMinutes(30);

        if (occ.IsRecurring && scope is null)
        {
            _pendingScope.Value = new PendingRecurringEdit(occ, newStart, newEnd, newResourceId, changeKind);
            _announcement.Value = "Choose whether to update only this occurrence or the entire series";
            return;
        }

        CommitEventChange(occ, newStart, newEnd, newResourceId, scope ?? SchedulerEditScope.Single, changeKind);
    }

    public void CommitPendingScope(SchedulerEditScope scope)
    {
        var pending = _pendingScope.Peek();
        _pendingScope.Value = null;
        if (pending is null) return;
        CommitEventChange(pending.Occurrence, pending.NewStart, pending.NewEnd, pending.NewResourceId, scope, pending.ChangeKind);
    }

    public void CancelPendingScope() => _pendingScope.Value = null;

    private void CommitEventChange(
        SchedulerEventOccurrence occ,
        DateTimeOffset newStart,
        DateTimeOffset newEnd,
        string? newResourceId,
        SchedulerEditScope scope,
        string changeKind)
    {
        _events = SchedulerEngine.ApplyOccurrenceEdit(_events, occ, newStart, newEnd, newResourceId, scope);
        RebuildModel();
        var evt = new SchedulerEventChangeEvent(occ.SourceEvent, occ, newStart, newEnd, newResourceId, scope, changeKind);
        OnEventChange?.Invoke(evt);
        _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
        _announcement.Value = string.Concat("Updated ", occ.SourceEvent.Title, " (", scope.ToString(), ")");
        InvalidatePaint();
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

        var toolbar = new SchedulerToolbarLeaf { Owner = this, Version = _toolbarVersion };
        var scopeBanner = new ScopePromptLeaf { Owner = this, Pending = _pendingScope };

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
            OnKeyDown = _keyDownDelegate,
        };
        surface.Attributes["data-slot"] = "arc-scheduler-surface";

        var body = new Div
        {
            Class = "relative flex flex-1 min-h-0 min-w-0 flex-col overflow-hidden bg-surface",
            Style = string.Create(CultureInfo.InvariantCulture, $"height: {Math.Max(220, Height):0}px;"),
            Children = [surface],
        };

        var root = new Div
        {
            Children = [toolbar, scopeBanner, body, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-scheduler",
            "flex w-full min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private void SyncProps()
    {
        var events = Events ?? Array.Empty<SchedulerEvent>();
        var resources = Resources ?? Array.Empty<SchedulerResource>();
        bool changed = !ReferenceEquals(_events, events) || !ReferenceEquals(_resources, resources);

        if (!_initialized)
        {
            _initialized = true;
            _view = View;
            _syncedPropView = View;
            _date = Date ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
            _syncedPropDate = Date;
        }
        else
        {
            if (_syncedPropView != View) { _syncedPropView = View; _view = View; changed = true; }
            if (_syncedPropDate != Date && Date is { } d) { _syncedPropDate = Date; _date = d; changed = true; }
        }

        if (changed)
        {
            _events = events;
            _resources = resources;
            RebuildModel();
        }
    }

    private void RebuildModel()
    {
        var (rangeStart, rangeEnd, days) = SchedulerEngine.ComputeVisibleRange(_date, _view, WeekStart);
        _visibleDays = days;
        var expanded = SchedulerEngine.ExpandOccurrences(_events, rangeStart, rangeEnd);
        (_occurrences, _conflicts) = SchedulerEngine.DetectConflicts(expanded, _resources);
        OnConflictsChange?.Invoke(_conflicts);
    }

    private Size Measure(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 920f;
        float h = float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0 ? ctx.AvailableHeight : (float)Math.Max(220, Height);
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

        _surfaceW = MathF.Max(160f, bounds.Width);
        _surfaceH = MathF.Max(160f, bounds.Height);
        var tokens = ArcThemeManager.PeekTokens();

        dc.FillRect(bounds, tokens.Surface);
        _hits.Clear();
        _monthCellRects.Clear();
        _resourceLaneRects.Clear();

        switch (_view)
        {
            case SchedulerView.Month:
                PaintMonth(dc, engine, bounds, tokens);
                break;
            case SchedulerView.Agenda:
                PaintAgenda(dc, engine, bounds, tokens);
                break;
            case SchedulerView.ResourceTimeline:
                PaintResourceTimeline(dc, engine, bounds, tokens);
                break;
            default:
                PaintTimeGrid(dc, engine, bounds, tokens);
                break;
        }
    }

    private void PaintTimeGrid(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        int startH = Math.Clamp(StartHour, 0, 22);
        int endH = Math.Clamp(EndHour, startH + 2, 24);
        int colCount = Math.Max(1, _visibleDays.Count);
        float gridX0 = bounds.Left + TimeGutterW;
        float gridW = MathF.Max(60f, bounds.Width - TimeGutterW);
        float colW = gridW / colCount;
        float bodyTop = bounds.Top + HeaderH;
        float totalH = MathF.Max(100f, bounds.Height - HeaderH);
        float pxPerHour = MathF.Min(HourH, totalH / MathF.Max(1, endH - startH));

        var mutedPaint = new Paint(tokens.TextMuted);
        var secondaryPaint = new Paint(tokens.TextSecondary);

        // Day headers
        dc.FillRect(new Rect(bounds.Left, bounds.Top, bounds.Width, HeaderH), tokens.SurfaceMuted);
        for (int c = 0; c < colCount; c++)
        {
            float cx = gridX0 + c * colW;
            dc.DrawLine(new Point(cx, bounds.Top), new Point(cx, bounds.Bottom), tokens.BorderSubtle, s_gridStroke);
            string label = _visibleDays[c].ToString("ddd MMM d", CultureInfo.InvariantCulture);
            var tl = PlanningParts.GetText(_textCache, engine, label, 11.5f, FontWeight.SemiBold, true, MathF.Max(24f, colW - 8f), ellipsis: true);
            tl.Paint(dc, new Point(cx + 8f, bounds.Top + (HeaderH - tl.Height) * 0.5f), secondaryPaint);
        }

        // Hour lines
        for (int h = startH; h <= endH; h++)
        {
            float y = bodyTop + (h - startH) * pxPerHour;
            dc.DrawLine(new Point(gridX0, y), new Point(bounds.Right, y), tokens.BorderSubtle, s_gridStroke);
            if (h < endH)
            {
                string hl = string.Create(CultureInfo.InvariantCulture, $"{h:00}:00");
                var tl = PlanningParts.GetText(_textCache, engine, hl, 10.5f, FontWeight.Normal, true, TimeGutterW - 12f);
                tl.Paint(dc, new Point(bounds.Left + 8f, y + 2f), mutedPaint);
            }
        }

        // Events per day with overlap cluster packing
        for (int c = 0; c < colCount; c++)
        {
            var day = _visibleDays[c];
            var dayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var dayEnd = dayStart.AddDays(1);
            var dayOccs = new List<SchedulerEventOccurrence>();
            for (int i = 0; i < _occurrences.Count; i++)
            {
                var occ = _occurrences[i];
                if (!occ.SourceEvent.IsAllDay && occ.End > dayStart && occ.Start < dayEnd)
                {
                    dayOccs.Add(occ);
                }
            }
            var slots = SchedulerEngine.LayoutOverlapClusters(dayOccs);
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var occ = slot.Occurrence;
                double sH = Math.Max(startH, (occ.Start - dayStart).TotalHours);
                double eH = Math.Min(endH, (occ.End - dayStart).TotalHours);
                if (eH <= sH) continue;
                float slotW = (colW - 6f) / slot.ColumnCount;
                float x = gridX0 + c * colW + 3f + slot.ColumnIndex * slotW;
                float y = bodyTop + (float)(sH - startH) * pxPerHour;
                float h = MathF.Max(18f, (float)(eH - sH) * pxPerHour);
                DrawOccurrenceCard(dc, engine, occ, new Rect(x, y, MathF.Max(20f, slotW - 2f), h), bounds.Left, bounds.Top, tokens);
            }
        }
        dc.DrawLine(new Point(bounds.Left, bodyTop), new Point(bounds.Right, bodyTop), tokens.Border, s_gridStroke);
    }

    private void PaintMonth(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        float colW = bounds.Width / 7f;
        float bodyTop = bounds.Top + HeaderH;
        float rowH = MathF.Max(40f, (bounds.Height - HeaderH) / 6f);
        var secondaryPaint = new Paint(tokens.TextSecondary);
        var mutedPaint = new Paint(tokens.TextMuted);

        dc.FillRect(new Rect(bounds.Left, bounds.Top, bounds.Width, HeaderH), tokens.SurfaceMuted);
        for (int c = 0; c < 7; c++)
        {
            var dow = (DayOfWeek)(((int)WeekStart + c) % 7);
            var tl = PlanningParts.GetText(_textCache, engine, dow.ToString()[..3], 11f, FontWeight.SemiBold, false, colW - 8f);
            tl.Paint(dc, new Point(bounds.Left + c * colW + 8f, bounds.Top + (HeaderH - tl.Height) * 0.5f), secondaryPaint);
        }

        for (int i = 0; i < _visibleDays.Count && i < 42; i++)
        {
            int row = i / 7;
            int col = i % 7;
            var day = _visibleDays[i];
            var cell = new Rect(bounds.Left + col * colW, bodyTop + row * rowH, colW, rowH);
            _monthCellRects[i] = new Rect(cell.Left - bounds.Left, cell.Top - bounds.Top, cell.Width, cell.Height);
            if (day.Month != _date.Month)
            {
                dc.FillRect(cell, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.55));
            }
            dc.StrokeRect(cell, tokens.BorderSubtle, s_gridStroke);
            var dayLbl = PlanningParts.GetText(_textCache, engine, day.Day.ToString(CultureInfo.InvariantCulture), 11f, FontWeight.Medium, true, 26f);
            dayLbl.Paint(dc, new Point(cell.Left + 6f, cell.Top + 4f), day.Month == _date.Month ? secondaryPaint : mutedPaint);

            float pillY = cell.Top + 20f;
            var dStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var dEnd = dStart.AddDays(1);
            for (int k = 0; k < _occurrences.Count; k++)
            {
                var occ = _occurrences[k];
                if (occ.End <= dStart || occ.Start >= dEnd) continue;
                if (pillY + 18f > cell.Bottom - 2f) break;
                DrawOccurrenceCard(dc, engine, occ, new Rect(cell.Left + 3f, pillY, MathF.Max(16f, cell.Width - 6f), 17f), bounds.Left, bounds.Top, tokens);
                pillY += 19f;
            }
        }
    }

    private void PaintResourceTimeline(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        int startH = Math.Clamp(StartHour, 0, 22);
        int endH = Math.Clamp(EndHour, startH + 2, 24);
        int hourSpan = Math.Max(1, endH - startH);
        float gutterW = MathF.Min(bounds.Width * 0.35f, ResourceGutterW);
        float gridX0 = bounds.Left + gutterW;
        float gridW = MathF.Max(80f, bounds.Width - gutterW);
        float pxPerHour = gridW / hourSpan;
        float bodyTop = bounds.Top + HeaderH;
        var secondaryPaint = new Paint(tokens.TextSecondary);
        var fgPaint = new Paint(tokens.Foreground);

        dc.FillRect(new Rect(bounds.Left, bounds.Top, bounds.Width, HeaderH), tokens.SurfaceMuted);
        var resHeader = PlanningParts.GetText(_textCache, engine, "Resource", 11.5f, FontWeight.SemiBold, false, gutterW - 16f);
        resHeader.Paint(dc, new Point(bounds.Left + 10f, bounds.Top + (HeaderH - resHeader.Height) * 0.5f), secondaryPaint);

        for (int h = startH; h <= endH; h++)
        {
            float hx = gridX0 + (h - startH) * pxPerHour;
            dc.DrawLine(new Point(hx, bounds.Top), new Point(hx, bounds.Bottom), tokens.BorderSubtle, s_gridStroke);
            if (h < endH)
            {
                string hl = string.Create(CultureInfo.InvariantCulture, $"{h:00}:00");
                var tl = PlanningParts.GetText(_textCache, engine, hl, 10.5f, FontWeight.Normal, true, pxPerHour - 4f);
                tl.Paint(dc, new Point(hx + 4f, bounds.Top + (HeaderH - tl.Height) * 0.5f), secondaryPaint);
            }
        }

        var dayStart = new DateTimeOffset(_date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        if (_resources.Count == 0)
        {
            var empty = PlanningParts.GetText(_textCache, engine, "No resources configured", 12.5f, FontWeight.Medium, false, gridW - 20f);
            empty.Paint(dc, new Point(gridX0 + 16f, bodyTop + 24f), new Paint(tokens.TextMuted));
            return;
        }

        for (int r = 0; r < _resources.Count; r++)
        {
            var res = _resources[r];
            float ry = bodyTop + r * ResourceRowH;
            var laneRect = new Rect(bounds.Left, ry, bounds.Width, ResourceRowH);
            _resourceLaneRects[res.Id] = new Rect(0f, ry - bounds.Top, bounds.Width, ResourceRowH);
            dc.DrawLine(new Point(bounds.Left, ry + ResourceRowH), new Point(bounds.Right, ry + ResourceRowH), tokens.BorderSubtle, s_gridStroke);
            if (res.Color is { } rc)
            {
                dc.FillCircle(new Point(bounds.Left + 14f, ry + ResourceRowH * 0.5f), 4f, rc);
            }
            var rn = PlanningParts.GetText(_textCache, engine, res.Name, 12f, FontWeight.SemiBold, false, gutterW - 30f, ellipsis: true);
            rn.Paint(dc, new Point(bounds.Left + 24f, ry + (ResourceRowH - rn.Height) * 0.5f), fgPaint);

            for (int i = 0; i < _occurrences.Count; i++)
            {
                var occ = _occurrences[i];
                if (!string.Equals(occ.SourceEvent.ResourceId, res.Id, StringComparison.Ordinal)) continue;
                double sH = Math.Max(startH, (occ.Start - dayStart).TotalHours);
                double eH = Math.Min(endH, (occ.End - dayStart).TotalHours);
                if (eH <= sH) continue;
                float x = gridX0 + (float)(sH - startH) * pxPerHour;
                float w = MathF.Max(18f, (float)(eH - sH) * pxPerHour);
                DrawOccurrenceCard(dc, engine, occ, new Rect(x, ry + 8f, w, ResourceRowH - 16f), bounds.Left, bounds.Top, tokens);
            }
        }
        dc.DrawLine(new Point(gridX0, bounds.Top), new Point(gridX0, bounds.Bottom), tokens.Border, s_gridStroke);
    }

    private void PaintAgenda(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        float y = bounds.Top + 12f;
        var mutedPaint = new Paint(tokens.TextMuted);
        if (_occurrences.Count == 0)
        {
            var empty = PlanningParts.GetText(_textCache, engine, "No events in this date range", 13f, FontWeight.Medium, false, bounds.Width - 32f);
            empty.Paint(dc, new Point(bounds.Left + 16f, y + 16f), mutedPaint);
            return;
        }
        for (int i = 0; i < _occurrences.Count && y + 38f < bounds.Bottom; i++)
        {
            var occ = _occurrences[i];
            var rowRect = new Rect(bounds.Left + 12f, y, bounds.Width - 24f, 34f);
            DrawOccurrenceCard(dc, engine, occ, rowRect, bounds.Left, bounds.Top, tokens);
            y += 40f;
        }
    }

    private void DrawOccurrenceCard(
        DrawingContext dc,
        TextEngine engine,
        SchedulerEventOccurrence occ,
        Rect rect,
        float originLeft,
        float originTop,
        ArcDesignTokens tokens)
    {
        Color color = occ.SourceEvent.Color ?? tokens.Accent;
        bool selected = string.Equals(_selectedOccurrenceId, occ.OccurrenceId, StringComparison.Ordinal);
        dc.FillRoundRect(new RoundRect(rect, 5f), ArcColor.WithOpacity(color, occ.HasConflict ? 0.24 : 0.16));
        dc.FillRoundRect(new RoundRect(new Rect(rect.Left, rect.Top, 3f, rect.Height), 1.5f), occ.HasConflict ? tokens.Danger : color);
        if (occ.HasConflict)
        {
            dc.StrokeRoundRect(new RoundRect(rect, 5f), tokens.Danger, s_conflictStroke);
        }
        else if (selected)
        {
            dc.StrokeRoundRect(new RoundRect(rect, 5f), tokens.FocusRing, s_conflictStroke);
        }

        string title = occ.IsRecurring ? string.Concat("↻ ", occ.SourceEvent.Title) : occ.SourceEvent.Title;
        float labelAvail = MathF.Max(14f, rect.Width - (occ.HasConflict ? 28f : 12f));
        var tl = PlanningParts.GetText(_textCache, engine, title, 11f, FontWeight.Medium, false, labelAvail, ellipsis: true);
        tl.Paint(dc, new Point(rect.Left + 7f, rect.Top + MathF.Max(1f, (rect.Height - tl.Height) * 0.5f)), new Paint(tokens.Foreground));

        // Conflict warning badge
        if (occ.HasConflict && rect.Width >= 28f)
        {
            float bx = rect.Right - 10f;
            float by = rect.Top + MathF.Min(10f, rect.Height * 0.5f);
            dc.FillCircle(new Point(bx, by), 6.5f, tokens.Danger);
            var excl = PlanningParts.GetText(_textCache, engine, "!", 9.5f, FontWeight.Bold, true, 12f);
            excl.Paint(dc, new Point(bx - excl.Width * 0.5f, by - excl.Height * 0.5f), new Paint(tokens.Background));
        }

        _hits.Add(new OccurrenceHit(occ, new Rect(rect.Left - originLeft, rect.Top - originTop, rect.Width, rect.Height)));
    }

    // ---- Pointer & Keyboard Interaction (includes Month drag/resize + Cross-resource drag!) ----
    private void OnPointerDown(PointerEvent e)
    {
        var pt = e.Position;
        for (int i = _hits.Count - 1; i >= 0; i--)
        {
            var hit = _hits[i];
            if (!hit.Rect.Contains(pt)) continue;

            _selectedOccurrenceId = hit.Occurrence.OccurrenceId;
            OnEventSelect?.Invoke(hit.Occurrence);
            InvalidatePaint();
            if (ReadOnly || hit.Occurrence.SourceEvent.ReadOnly) return;

            DragKind kind = DragKind.Move;
            bool horizontalResize = _view is SchedulerView.Month or SchedulerView.ResourceTimeline;
            if (horizontalResize && hit.Rect.Width > EdgePx * 2.5f)
            {
                if (pt.X <= hit.Rect.Left + EdgePx) kind = DragKind.ResizeStart;
                else if (pt.X >= hit.Rect.Right - EdgePx) kind = DragKind.ResizeEnd;
            }
            else if (!horizontalResize && hit.Rect.Height > EdgePx * 2.5f)
            {
                if (pt.Y <= hit.Rect.Top + EdgePx) kind = DragKind.ResizeStart;
                else if (pt.Y >= hit.Rect.Bottom - EdgePx) kind = DragKind.ResizeEnd;
            }

            _drag = new DragSession(e.PointerId, kind, hit.Occurrence, pt.X, pt.Y);
            _surfaceRef.Current?.SetPointerCapture(e.PointerId);
            return;
        }
    }

    private void OnPointerMove(PointerEvent e)
    {
        // Reserved for visual ghost preview if needed; zero rebuild overhead.
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (_drag is null || _drag.PointerId != e.PointerId) return;
        var d = _drag;
        _drag = null;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);

        double dx = e.Position.X - d.StartX;
        double dy = e.Position.Y - d.StartY;
        if (Math.Abs(dx) < 3 && Math.Abs(dy) < 3) return;

        var occ = d.Occurrence;
        var ns = occ.Start;
        var ne = occ.End;
        string? nRes = occ.SourceEvent.ResourceId;

        if (_view == SchedulerView.Month)
        {
            int targetIdx = FindMonthCellAt(e.Position);
            int startIdx = FindMonthCellAt(new Point((float)d.StartX, (float)d.StartY));
            if (targetIdx >= 0 && startIdx >= 0 && targetIdx < _visibleDays.Count && startIdx < _visibleDays.Count)
            {
                int dayDelta = _visibleDays[targetIdx].DayNumber - _visibleDays[startIdx].DayNumber;
                if (d.Kind == DragKind.Move) { ns = occ.Start.AddDays(dayDelta); ne = occ.End.AddDays(dayDelta); }
                else if (d.Kind == DragKind.ResizeStart) { ns = occ.Start.AddDays(dayDelta); if (ns >= ne) ns = ne.AddDays(-1); }
                else { ne = occ.End.AddDays(dayDelta); if (ne <= ns) ne = ns.AddDays(1); }
            }
        }
        else if (_view == SchedulerView.ResourceTimeline)
        {
            int hourSpan = Math.Max(1, EndHour - StartHour);
            float gridW = MathF.Max(80f, _surfaceW - MathF.Min(_surfaceW * 0.35f, ResourceGutterW));
            double hoursDelta = Math.Round((dx / (gridW / hourSpan)) * 2.0) / 2.0; // snap 30m
            if (d.Kind == DragKind.Move)
            {
                ns = occ.Start.AddHours(hoursDelta);
                ne = occ.End.AddHours(hoursDelta);
                foreach (var kv in _resourceLaneRects)
                {
                    if (kv.Value.Contains(e.Position)) { nRes = kv.Key; break; }
                }
            }
            else if (d.Kind == DragKind.ResizeStart) ns = occ.Start.AddHours(hoursDelta);
            else ne = occ.End.AddHours(hoursDelta);
        }
        else
        {
            int colCount = Math.Max(1, _visibleDays.Count);
            float gridW = MathF.Max(60f, _surfaceW - TimeGutterW);
            int dayDelta = d.Kind == DragKind.Move ? (int)Math.Round(dx / (gridW / colCount)) : 0;
            float pxPerHour = MathF.Min(HourH, MathF.Max(100f, _surfaceH - HeaderH) / MathF.Max(1, EndHour - StartHour));
            double hoursDelta = Math.Round((dy / pxPerHour) * 2.0) / 2.0;
            if (d.Kind == DragKind.Move) { ns = occ.Start.AddDays(dayDelta).AddHours(hoursDelta); ne = occ.End.AddDays(dayDelta).AddHours(hoursDelta); }
            else if (d.Kind == DragKind.ResizeStart) ns = occ.Start.AddHours(hoursDelta);
            else ne = occ.End.AddHours(hoursDelta);
        }

        string kindName = d.Kind == DragKind.Move ? "move" : "resize";
        RequestEventChange(occ, ns, ne, nRes, scope: null, kindName);
    }

    private void OnPointerCancel(PointerEvent e)
    {
        if (_drag is not null && _drag.PointerId == e.PointerId)
        {
            _drag = null;
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        }
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (e.Key == "ArrowLeft") Navigate(-1);
        else if (e.Key == "ArrowRight") Navigate(1);
        else if (string.Equals(e.Key, "t", StringComparison.OrdinalIgnoreCase)) GoToday();
        else if (e.Key == "Escape") CancelPendingScope();
    }

    private int FindMonthCellAt(Point pt)
    {
        foreach (var kv in _monthCellRects)
        {
            if (kv.Value.Contains(pt)) return kv.Key;
        }
        return -1;
    }

    private void InvalidatePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private enum DragKind { Move, ResizeStart, ResizeEnd }
    private readonly record struct OccurrenceHit(SchedulerEventOccurrence Occurrence, Rect Rect);
    private sealed record PendingRecurringEdit(
        SchedulerEventOccurrence Occurrence, DateTimeOffset NewStart, DateTimeOffset NewEnd, string? NewResourceId, string ChangeKind);
    private sealed class DragSession(long pointerId, DragKind kind, SchedulerEventOccurrence occ, double startX, double startY)
    {
        public long PointerId { get; } = pointerId;
        public DragKind Kind { get; } = kind;
        public SchedulerEventOccurrence Occurrence { get; } = occ;
        public double StartX { get; } = startX;
        public double StartY { get; } = startY;
    }

    private sealed partial class SchedulerToolbarLeaf : Component
    {
        public required Scheduler Owner { get; set; }
        public required State<int> Version { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var left = new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap",
                Children =
                [
                    PlanningParts.ToolbarButton("Today", Owner.GoToday),
                    PlanningParts.ToolbarButton(null, () => Owner.Navigate(-1), ArcIcons.ChevronLeft, ariaLabel: "Previous"),
                    PlanningParts.ToolbarButton(null, () => Owner.Navigate(1), ArcIcons.ChevronRight, ariaLabel: "Next"),
                    new UIText(Owner._date.ToString("MMM yyyy", CultureInfo.InvariantCulture))
                    {
                        Class = "ml-1.5 text-sm font-semibold text-foreground tabular-nums whitespace-nowrap",
                    },
                ],
            };
            if (Owner._conflicts.Count > 0)
            {
                var badge = new Badge
                {
                    Variant = BadgeVariant.Danger,
                    ShowDot = true,
                    Rest = new AttributeDictionary { ["data-slot"] = "arc-scheduler-conflict-badge" },
                    Children = [new UIText(string.Create(CultureInfo.InvariantCulture, $"{Owner._conflicts.Count} conflict{(Owner._conflicts.Count == 1 ? "" : "s")}"))],
                };
                left.Children.Add(badge);
            }

            var views = new SegmentedControl
            {
                Options = s_viewOptions,
                Value = Owner._view.ToString(),
                Size = ControlSize.Small,
                OnValueChange = v =>
                {
                    if (Enum.TryParse<SchedulerView>(v, ignoreCase: true, out var parsed)) Owner.SetView(parsed);
                },
            };

            return new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border bg-surface-raised px-3 py-2 flex-wrap",
                Children = [left, views],
            };
        }
    }

    private sealed partial class ScopePromptLeaf : Component
    {
        public required Scheduler Owner { get; set; }
        public required State<PendingRecurringEdit?> Pending { get; set; }

        protected override Node Build()
        {
            var pending = Pending.Value;
            if (pending is null) return new Div { Class = "hidden" };
            var bar = new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border bg-warning-subtle px-3 py-2 text-xs text-foreground flex-wrap",
                Children =
                [
                    new UIText(string.Concat("Update recurring event \"", pending.Occurrence.SourceEvent.Title, "\":")) { Class = "font-medium" },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            PlanningParts.ToolbarButton("Only this occurrence", () => Owner.CommitPendingScope(SchedulerEditScope.Single), slot: "arc-scheduler-scope-single"),
                            PlanningParts.ToolbarButton("Entire series", () => Owner.CommitPendingScope(SchedulerEditScope.Series), active: true, slot: "arc-scheduler-scope-series"),
                            PlanningParts.ToolbarButton("Cancel", Owner.CancelPendingScope),
                        ],
                    },
                ],
            };
            bar.Attributes["data-slot"] = "arc-scheduler-scope-prompt";
            return bar;
        }
    }
}
