using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// An infrastructure status view drawn as a rack of brushed metal 1U and 2U units: servers with vents or spinning fans
/// behind hex grilles, a top-of-rack switch with 24 RJ45 port lights, and a storage shelf with 12 hot-swap drive bays.
/// Ported 1:1 from official <c>TKCode.Arc.ServerRack</c> onto retained <see cref="DrawingSurface"/> surfaces with
/// pre-baked procedural hardware textures, cached static <see cref="DisplayList"/> layers, and zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ServerRack : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly ServerRackStageEngine _stage;
    private readonly ServerRackStatusChipEngine _chip = new();
    private readonly List<ServerRackUnit> _activeUnits = [];
    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _chipSurfaceRef = new();
    private readonly Ref<Element> _stageSurfaceRef = new();

    private IReadOnlyList<ServerRackUnit>? _defaultUnits;
    private INotifyCollectionChanged? _observedSource;
    private bool _updatingModelStatus;
    private bool _readyFired;
    private bool _hasLastOpenProp;
    private string? _lastOpenProp;
    private string? _currentOpenUnitId;
    private string? _announcement;

    private Action<DrawingSurfacePaintContext>? _chipDrawDelegate;
    private Action<DrawingSurfacePaintContext>? _stageDrawDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _stageMeasureDelegate;
    private Action? _tickDelegate;

    private IDisposable? _timer;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;
    private int _paintVersion;
    private ArcDesignTokens? _lastTokens;
    private Color? _lastAccent;

    public ServerRack()
    {
        _stage = new ServerRackStageEngine(this);
    }

    // ------------------------------------------------------------------ Public Properties (1:1 Official API)

    /// <summary>Devices from top of the rack to bottom. When null/empty and <see cref="ItemsSource"/> is null, eight default units are shown.</summary>
    public IReadOnlyList<ServerRackUnit>? Units { get; set; }

    /// <summary>Optional enumerable source of rack units (alias matching <c>TKCode.Arc.ServerRack.ItemsSource</c>).</summary>
    public IEnumerable<ServerRackUnit>? ItemsSource { get; set; }

    /// <summary>Rack name shown as the card heading. Default <c>"Rack B4"</c>.</summary>
    public string Title { get; set; } = "Rack B4";

    /// <summary>Site line shown under <see cref="Title"/>; the total rack height in U is appended automatically. Set empty or null to hide.</summary>
    public string? Location { get; set; } = "Frankfurt, hall 2, row C";

    /// <summary>Optional controlled identifier of the currently open drawer, or null when all units are closed.</summary>
    public string? OpenUnitId { get; set; }

    /// <summary>
    /// Identifier of the unit that slides out automatically shortly after the rack enters view when <see cref="OpenUnitId"/>
    /// has not been set. When null and <see cref="AutoOpenFault"/> is true, the first unit in error opens automatically.
    /// </summary>
    public string? DefaultOpenUnitId { get; set; }

    /// <summary>When true and neither <see cref="OpenUnitId"/> nor <see cref="DefaultOpenUnitId"/> is set, automatically opens the first faulty unit on entrance. Default true.</summary>
    public bool AutoOpenFault { get; set; } = true;

    /// <summary>Length of the simulated power cycle: shutdown, off, lamp test and boot. Minimum 800 ms; default 2800 ms.</summary>
    public TimeSpan RestartDuration { get; set; } = TimeSpan.FromMilliseconds(2800);

    /// <summary>Multiplies the simulated telemetry: blink rates, fan speed and sparkline scroll. Drawers and restarts keep their own pace. Default 1.</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Freezes the telemetry on its current frame while drawers, drags and power cycles remain interactive. Default false.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional color overriding activity lights, LCD readouts and sparklines. Defaults to the theme's <c>Series1</c> color.</summary>
    public Color? Accent { get; set; }

    /// <summary>Accessible name of the rack group. Defaults to <see cref="Title"/>.</summary>
    public string? Label { get; set; }

    /// <summary>Instructional caption shown below the rack stage. Set empty or null to hide.</summary>
    public string? HintText { get; set; } = "Click a unit or drag it down to slide it out. Its power button restarts it.";

    /// <summary>Optional motion level override (used by Reduced/Off motion showcases and tests).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional width hint in logical pixels for responsive narrow/compact containers.</summary>
    public float? WidthHint { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root card container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS style declarations merged onto the root card container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Callbacks & Events

    /// <summary>Callback raised when a unit drawer opens, switches, or closes.</summary>
    public Action<ServerRackOpenUnitChangedEventArgs>? OnOpenUnitChanged { get; set; }

    /// <summary>Event raised when a unit drawer opens, switches, or closes.</summary>
    public event EventHandler<ServerRackOpenUnitChangedEventArgs>? OpenUnitChanged;

    /// <summary>Callback raised when a power cycle starts from a faceplate button, lid button, or <see cref="PowerCycle(string)"/>.</summary>
    public Action<ServerRackPowerCycleEventArgs>? OnPowerCycleRequested { get; set; }

    /// <summary>Event raised when a power cycle starts.</summary>
    public event EventHandler<ServerRackPowerCycleEventArgs>? PowerCycleRequested;

    /// <summary>Callback raised when a unit starts restarting or comes back online.</summary>
    public Action<ServerRackUnitStatusChangedEventArgs>? OnUnitStatusChanged { get; set; }

    /// <summary>Event raised when a unit starts restarting or comes back online.</summary>
    public event EventHandler<ServerRackUnitStatusChangedEventArgs>? UnitStatusChanged;

    /// <summary>Callback raised once mounted so demos and tests can inspect or drive the rack imperatively.</summary>
    public Action<ServerRack>? OnReady { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Commands

    /// <summary>Identifier of the currently open drawer, or null if all drawers are closed.</summary>
    public string? CurrentOpenUnitId => _currentOpenUnitId;

    /// <summary>Current smoothed rack power draw in kW.</summary>
    public double CurrentPowerDraw => _stage.CurrentPowerDraw;

    /// <summary>Latest polite live announcement (fault, restart, or recovery summary).</summary>
    public string? Announcement => _announcement;

    /// <summary>Currently active list of units rendered by the rack.</summary>
    public IReadOnlyList<ServerRackUnit> ActiveUnits => _activeUnits;

    internal ServerRackStageEngine Stage => _stage;
    internal ServerRackStatusChipEngine Chip => _chip;
    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    internal bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;
    internal bool IsTimerActive => _timer is not null;
    internal int BuildCount { get; private set; }

    /// <summary>Creates a fresh copy of the eight default rack units (with <c>api-03</c> in error).</summary>
    public static IReadOnlyList<ServerRackUnit> CreateDefaultUnits() =>
    [
        new() { Id = "tor-01", Name = "tor-01", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Size = 1, Load = 0.34, Memory = 0.31, Network = 18.4, UptimeDays = 212, Issue = "Uplink 2 flapping, 14 link resets in 5 min" },
        new() { Id = "web-01", Name = "web-01", Role = "Web frontend", Size = 1, Load = 0.38, Memory = 0.52, Network = 2.1, UptimeDays = 41, Issue = "Disk latency above 400 ms on /var" },
        new() { Id = "web-02", Name = "web-02", Role = "Web frontend", Size = 1, Load = 0.47, Memory = 0.56, Network = 2.4, UptimeDays = 41, Issue = "Worker pool exhausted, 502s on 12% of requests" },
        new() { Id = "api-03", Name = "api-03", Role = "API server", Size = 1, Load = 0.44, Memory = 0.48, Network = 1.6, UptimeDays = 9, Status = ServerRackUnitStatus.Error, Issue = "Health check failing, 5xx rate at 38%" },
        new() { Id = "db-01", Name = "db-01", Role = "Postgres primary", Size = 2, Load = 0.63, Memory = 0.78, Network = 3.8, UptimeDays = 118, Issue = "Checkpoint stalled, WAL at 91% of disk" },
        new() { Id = "db-02", Name = "db-02", Role = "Postgres replica", Size = 2, Load = 0.29, Memory = 0.74, Network = 2.2, UptimeDays = 118, Issue = "Replication lag at 42 s and climbing" },
        new() { Id = "cache-01", Name = "cache-01", Role = "Redis cache", Size = 1, Load = 0.21, Memory = 0.83, Network = 4.6, UptimeDays = 63, Issue = "Evictions spiking, memory at 98%" },
        new() { Id = "nas-01", Name = "nas-01", Role = "Backup storage", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.14, Memory = 0.41, Network = 1.1, UptimeDays = 305, Issue = "Drive 7 degraded, array rebuilding" },
    ];

    /// <summary>Slides open the unit with <paramref name="unitId"/>, or closes all units when null.</summary>
    public void OpenUnit(string? unitId) => RequestOpenUnit(unitId);

    /// <summary>Slides any open unit back into the rack.</summary>
    public void CloseUnit() => RequestOpenUnit(null);

    /// <summary>Starts a full power cycle on the unit with <paramref name="unitId"/>.</summary>
    public bool PowerCycle(string unitId)
    {
        ArgumentException.ThrowIfNullOrEmpty(unitId);
        var started = _stage.StartPowerCycle(unitId);
        if (started)
        {
            InvalidateSurfaces();
            EnsureLoop();
        }
        return started;
    }

    /// <summary>Programmatically updates a unit's operational status (and optional fault message).</summary>
    public bool SetUnitStatus(string unitId, ServerRackUnitStatus status, string? issue = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(unitId);
        for (var i = 0; i < _activeUnits.Count; i++)
        {
            var unit = _activeUnits[i];
            if (string.Equals(unit.EffectiveId, unitId, StringComparison.Ordinal))
            {
                if (issue is not null)
                {
                    unit.Issue = issue;
                }
                unit.Status = status;
                return true;
            }
        }
        return false;
    }

    /// <summary>Advances the hardware simulation deterministically by <paramref name="dt"/> seconds (useful for tests).</summary>
    public void StepSimulation(double dt)
    {
        _stage.StepSimulation(dt);
        _chip.Step(dt, IsFullMotion);
        InvalidateSurfaces();
    }

    // ------------------------------------------------------------------ Lifecycle & Animation Loop

    protected override void OnMount()
    {
        base.OnMount();
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
        EnsureLoop();
    }

    protected override void OnUnmount()
    {
        StopLoop();
        UnsubscribeUnits();
        ObserveItemsSource(null);
        _stage.ClearCaches();
        base.OnUnmount();
    }

    internal void EnsureLoop()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }
        bool shouldRun = _stage.ShouldRunLoop(IsPaused) || _chip.NeedsAnimation(IsFullMotion);
        if (!shouldRun)
        {
            StopLoop();
            return;
        }
        if (_timer is null)
        {
            _hasClockNow = false;
            _tickDelegate ??= OnTick;
            _timer = Root.Clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClockNow = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClockNow)
            {
                var delta = (now - _lastClockNow).TotalSeconds;
                if (delta > 0.0)
                {
                    dt = Math.Clamp(delta, 0.001, 0.05);
                }
            }
            _lastClockNow = now;
            _hasClockNow = true;
        }

        // Skip off-screen repaints when scrolled out of the viewport (avoids 3x simultaneous GPU passes on demo pages).
        bool visible = true;
        if (_stageSurfaceRef.Current is { } stageEl && stageEl.BoundingRect.IsFinite && Root?.ViewportSize is { Height: > 0f } vp)
        {
            var r = stageEl.BoundingRect;
            if (r.Bottom < -80f || r.Y > vp.Height + 80f)
            {
                visible = false;
            }
        }

        if (visible)
        {
            bool stagePainted = _stage.TickFrame(dt, IsPaused);
            bool chipPainted = _chip.Step(dt, IsFullMotion);

            if (stagePainted)
            {
                (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (chipPainted)
            {
                (_chipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }

        EnsureLoop();
    }

    private void InvalidateSurfaces()
    {
        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Internal Engine Callbacks

    internal void RequestOpenUnit(string? unitId)
    {
        if (string.Equals(_currentOpenUnitId, unitId, StringComparison.Ordinal))
        {
            _stage.SetOpenTarget(unitId, markInteracted: true);
            InvalidateSurfaces();
            EnsureLoop();
            return;
        }

        var oldId = _currentOpenUnitId;
        _currentOpenUnitId = unitId;
        _stage.SetOpenTarget(unitId, markInteracted: true);
        InvalidateSurfaces();
        EnsureLoop();

        var args = new ServerRackOpenUnitChangedEventArgs(oldId, unitId);
        OnOpenUnitChanged?.Invoke(args);
        OpenUnitChanged?.Invoke(this, args);
    }

    internal void OnStageEntranceReady()
    {
        if (_currentOpenUnitId is not null)
        {
            return;
        }
        if (DefaultOpenUnitId is not null)
        {
            if (!string.IsNullOrEmpty(DefaultOpenUnitId))
            {
                RequestOpenUnit(DefaultOpenUnitId);
            }
            return;
        }
        if (AutoOpenFault)
        {
            for (var i = 0; i < _activeUnits.Count; i++)
            {
                if (_activeUnits[i].Status == ServerRackUnitStatus.Error)
                {
                    RequestOpenUnit(_activeUnits[i].EffectiveId);
                    return;
                }
            }
        }
    }

    internal void OnStageRestartStarted(ServerRackUnit unit, ServerRackUnitStatus oldStatus)
    {
        _updatingModelStatus = true;
        try
        {
            unit.SetStatusQuietly(ServerRackUnitStatus.Restarting);
        }
        finally
        {
            _updatingModelStatus = false;
        }

        _announcement = $"Restarting {unit.Name}.";
        ConfigureChip(ArcThemeManager.PeekTokens(), animate: true);
        InvalidateSurfaces();

        var powerArgs = new ServerRackPowerCycleEventArgs(unit);
        OnPowerCycleRequested?.Invoke(powerArgs);
        PowerCycleRequested?.Invoke(this, powerArgs);

        var statusArgs = new ServerRackUnitStatusChangedEventArgs(
            unit.EffectiveId,
            unit,
            oldStatus,
            ServerRackUnitStatus.Restarting);
        OnUnitStatusChanged?.Invoke(statusArgs);
        UnitStatusChanged?.Invoke(this, statusArgs);
    }

    internal void OnStageRestartCompleted(ServerRackUnit unit)
    {
        _updatingModelStatus = true;
        try
        {
            unit.SetStatusQuietly(ServerRackUnitStatus.Healthy);
        }
        finally
        {
            _updatingModelStatus = false;
        }

        var total = _activeUnits.Count;
        var healthy = 0;
        for (var i = 0; i < total; i++)
        {
            if (_activeUnits[i].Status == ServerRackUnitStatus.Healthy)
            {
                healthy++;
            }
        }
        var summary = healthy == total ? $"All {total} healthy." : $"{healthy} of {total} healthy.";
        _announcement = $"{unit.Name} is back online. {summary}";

        ConfigureChip(ArcThemeManager.PeekTokens(), animate: true);
        InvalidateSurfaces();

        var statusArgs = new ServerRackUnitStatusChangedEventArgs(
            unit.EffectiveId,
            unit,
            ServerRackUnitStatus.Restarting,
            ServerRackUnitStatus.Healthy);
        OnUnitStatusChanged?.Invoke(statusArgs);
        UnitStatusChanged?.Invoke(this, statusArgs);
    }

    internal void UpdatePowerDraw(double kw)
    {
        if (_chip.UpdatePowerDraw(kw))
        {
            (_chipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    // ------------------------------------------------------------------ Unit Observation

    private void ObserveItemsSource(IEnumerable<ServerRackUnit>? source)
    {
        if (_observedSource is not null)
        {
            _observedSource.CollectionChanged -= OnUnitsCollectionChanged;
            _observedSource = null;
        }
        if (source is INotifyCollectionChanged notify)
        {
            _observedSource = notify;
            _observedSource.CollectionChanged += OnUnitsCollectionChanged;
        }
    }

    private void OnUnitsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildActiveUnits();
        ConfigureChip(ArcThemeManager.PeekTokens(), animate: true);
        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        InvalidateSurfaces();
        EnsureLoop();
    }

    private void UnsubscribeUnits()
    {
        for (var i = 0; i < _activeUnits.Count; i++)
        {
            _activeUnits[i].PropertyChanged -= OnUnitPropertyChanged;
        }
        _activeUnits.Clear();
    }

    private void RebuildActiveUnits()
    {
        UnsubscribeUnits();

        IEnumerable<ServerRackUnit> source;
        if (ItemsSource is not null)
        {
            source = ItemsSource;
        }
        else if (Units is { Count: > 0 })
        {
            source = Units;
        }
        else
        {
            _defaultUnits ??= CreateDefaultUnits();
            source = _defaultUnits;
        }

        ObserveItemsSource(source);

        foreach (var unit in source)
        {
            if (unit is null)
            {
                continue;
            }
            unit.PropertyChanged += OnUnitPropertyChanged;
            _activeUnits.Add(unit);
        }

        _stage.SyncUnits(_activeUnits);
    }

    private void OnUnitPropertyChanged(ServerRackUnit unit, string propertyName, ServerRackUnitStatus previousStatus)
    {
        if (string.Equals(propertyName, nameof(ServerRackUnit.Status), StringComparison.Ordinal))
        {
            if (_updatingModelStatus)
            {
                return;
            }
            var newStatus = unit.Status;
            _stage.SyncUnitStatus(unit.EffectiveId, newStatus);
            if (newStatus == ServerRackUnitStatus.Error && previousStatus != ServerRackUnitStatus.Error)
            {
                var issueText = string.IsNullOrWhiteSpace(unit.Issue) ? string.Empty : $" {unit.Issue}";
                _announcement = $"{unit.Name} reports a fault.{issueText}";
            }
            ConfigureChip(ArcThemeManager.PeekTokens(), animate: true);
            InvalidateSurfaces();
            EnsureLoop();
        }
        else
        {
            _stage.SyncUnits(_activeUnits);
            ConfigureChip(ArcThemeManager.PeekTokens(), animate: false);
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            InvalidateSurfaces();
            EnsureLoop();
        }
    }

    private void ConfigureChip(ArcDesignTokens tokens, bool animate)
    {
        var total = _activeUnits.Count;
        var errCount = 0;
        var busyCount = 0;
        for (var i = 0; i < total; i++)
        {
            var st = _activeUnits[i].Status;
            if (st == ServerRackUnitStatus.Error)
            {
                errCount++;
            }
            else if (st == ServerRackUnitStatus.Restarting)
            {
                busyCount++;
            }
        }

        var healthy = Math.Max(0, total - errCount - busyCount);
        var tone = errCount > 0
            ? ServerRackChipTone.Warn
            : busyCount > 0
                ? ServerRackChipTone.Busy
                : ServerRackChipTone.Ok;
        var label = healthy == total
            ? string.Create(CultureInfo.InvariantCulture, $"All {total} healthy")
            : string.Create(CultureInfo.InvariantCulture, $"{healthy} of {total} healthy");

        _chip.Configure(
            tone,
            label,
            tokens.Success,
            tokens.Warning,
            Accent ?? tokens.Series1,
            tokens.Foreground,
            tokens.TextMuted,
            (float)tokens.TypeSM,
            (float)tokens.TypeXS,
            animate,
            IsFullMotion);
    }

    // ------------------------------------------------------------------ Stage Surface Measure / Paint / Input

    private Size MeasureStageSurface(DrawingSurfaceMeasureContext ctx)
    {
        float availW = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
            ? ctx.AvailableWidth
            : (WidthHint ?? 640f);
        _stage.SetContainerWidth(availW);
        _stage.UpdateRackHorizontalBounds(availW);
        return new Size(availW, (float)_stage.StageHeight);
    }

    private void PaintChipSurface(DrawingSurfacePaintContext ctx)
    {
        _chip.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, IsFullMotion);
    }

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        _stage.Paint(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine);
    }

    private Point ToLocalStagePoint(PointerEvent e)
    {
        if (_stageSurfaceRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            return new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        }
        return e.Position;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var local = ToLocalStagePoint(e);
        double w = _stageSurfaceRef.Current is { } el ? el.GetBoundingClientRect().Width : _stage.ContainerWidth;
        if (_stage.OnPointerMove(local, e.PointerType, e.PointerId, w))
        {
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        if (_stage.OnPointerLeave())
        {
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var local = ToLocalStagePoint(e);
        if (_stage.OnPointerDown(local, e.Button, e.PointerId, out bool capture))
        {
            if (capture)
            {
                _stageSurfaceRef.Current?.SetPointerCapture(e.PointerId);
            }
            e.PreventDefault();
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (_stage.OnPointerUp(e.PointerId, cancelled: false, out bool release))
        {
            if (release)
            {
                _stageSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            }
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStagePointerCancel(PointerEvent e)
    {
        if (_stage.OnPointerUp(e.PointerId, cancelled: true, out bool release))
        {
            if (release)
            {
                _stageSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            }
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStageFocus(FocusEvent e)
    {
        if (_stage.OnFocus(e.Origin))
        {
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStageBlur(FocusEvent e)
    {
        if (_stage.OnBlur())
        {
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        if (_stage.OnKeyDown(e))
        {
            (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            EnsureLoop();
        }
    }

    // ------------------------------------------------------------------ Build (Zero Per-Frame DOM Rebuilds)

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var palette = ServerRackPalette.Resolve(tokens, Accent);
        _stage.UpdatePalette(palette, tokens.TypeXS, tokens.TypeSM, tokens.TypeBase);

        if (WidthHint is { } wh && wh > 0f)
        {
            _stage.SetContainerWidth(wh);
        }

        RebuildActiveUnits();

        // Sync externally controlled OpenUnitId prop when it changes
        if (!_hasLastOpenProp)
        {
            _hasLastOpenProp = true;
            _lastOpenProp = OpenUnitId;
            if (OpenUnitId is not null)
            {
                _currentOpenUnitId = OpenUnitId;
                _stage.SetOpenTarget(OpenUnitId, markInteracted: true);
            }
        }
        else if (!string.Equals(_lastOpenProp, OpenUnitId, StringComparison.Ordinal))
        {
            var oldId = _currentOpenUnitId;
            _lastOpenProp = OpenUnitId;
            _currentOpenUnitId = OpenUnitId;
            _stage.SetOpenTarget(OpenUnitId, markInteracted: true);
            var args = new ServerRackOpenUnitChangedEventArgs(oldId, OpenUnitId);
            OnOpenUnitChanged?.Invoke(args);
            OpenUnitChanged?.Invoke(this, args);
        }

        ConfigureChip(tokens, animate: false);

        if (!ReferenceEquals(_lastTokens, tokens) || _lastAccent != Accent)
        {
            _lastTokens = tokens;
            _lastAccent = Accent;
            _paintVersion++;
        }

        // Compute total rack height in U for the subtitle
        int totalU = 0;
        for (int i = 0; i < _activeUnits.Count; i++)
        {
            totalU += _activeUnits[i].Size == 2 ? 2 : 1;
        }

        bool isPaused = IsPaused;
        var motionLevel = EffectiveMotionLevel;
        UseEffect(() =>
        {
            EnsureLoop();
            return null;
        }, isPaused, motionLevel, _paintVersion);

        // Responsive card padding & spacing matching official ServerRack.UpdateResponsiveCard
        double estW = WidthHint ?? _stage.ContainerWidth;
        double pad = estW >= 640.0 ? 32.0 : estW <= 480.0 ? 16.0 : 24.0;
        double gap = estW >= 640.0 ? 20.0 : 16.0;

        var titleColChildren = new NodeList(2)
        {
            new UIText(Title)
            {
                Class = "text-base font-medium text-foreground",
            },
        };
        if (!string.IsNullOrWhiteSpace(Location))
        {
            var locNode = new UIText(string.Create(CultureInfo.InvariantCulture, $"{Location}, {totalU}U"))
            {
                Class = "text-sm text-secondary",
            };
            locNode.Attributes["data-slot"] = "arc-server-rack-location";
            titleColChildren.Add(locNode);
        }

        var titleCol = new Div
        {
            Class = "min-w-0 flex-1 flex flex-col gap-0.5",
            Children = titleColChildren,
        };

        _chipDrawDelegate ??= PaintChipSurface;
        var chipSurface = new DrawingSurface(_chipDrawDelegate)
        {
            Ref = _chipSurfaceRef,
            Width = 176f,
            Height = _chip.Height,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "block shrink-0 select-none pointer-events-none",
            Style = FormattableString.Invariant($"width:176px;height:{_chip.Height:0}px;"),
        };
        chipSurface.Attributes["data-slot"] = "arc-server-rack-chip";

        var header = new Div
        {
            Class = "flex w-full flex-row items-start justify-between gap-4",
            Children = [titleCol, chipSurface],
        };
        header.Attributes["data-slot"] = "arc-server-rack-header";

        _stageDrawDelegate ??= PaintStageSurface;
        _stageMeasureDelegate ??= MeasureStageSurface;
        var stageSurface = new DrawingSurface(_stageDrawDelegate)
        {
            Ref = _stageSurfaceRef,
            Measure = _stageMeasureDelegate,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            TabIndex = 0,
            AriaLabel = string.IsNullOrWhiteSpace(Label) ? Title : Label,
            Class = "block w-full select-none outline-none cursor-pointer",
            Style = "width:calc(100% + 24px);margin-left:-12px;margin-right:-12px;",
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = OnStagePointerLeave,
            OnPointerDown = OnStagePointerDown,
            OnPointerUp = OnStagePointerUp,
            OnPointerCancel = OnStagePointerCancel,
            OnFocus = OnStageFocus,
            OnBlur = OnStageBlur,
            OnKeyDown = OnStageKeyDown,
        };
        stageSurface.Attributes["data-slot"] = "arc-server-rack-stage";
        stageSurface.Attributes["role"] = "group";

        var cardChildren = new NodeList(4) { header, stageSurface };

        if (!string.IsNullOrWhiteSpace(HintText))
        {
            var hintNode = new UIText(HintText)
            {
                Class = "text-sm text-muted",
            };
            hintNode.Attributes["data-slot"] = "arc-server-rack-hint";
            cardChildren.Add(hintNode);
        }

        // Polite live region for fault, restart and recovery announcements
        var liveRegion = new Span
        {
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_announcement) ? [] : [new UIText(_announcement)],
        };
        liveRegion.Attributes["data-slot"] = "arc-server-rack-live";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["role"] = "status";
        cardChildren.Add(liveRegion);

        var cardStyle = FormattableString.Invariant($"padding:{pad:0}px;gap:{gap:0}px;");
        if (!string.IsNullOrWhiteSpace(Style))
        {
            cardStyle = cardStyle + " " + Style;
        }

        var card = new Div
        {
            Ref = _cardRef,
            Style = cardStyle,
            Children = cardChildren,
        };
        card.Attributes["role"] = "group";
        card.Attributes["aria-label"] = string.IsNullOrWhiteSpace(Label) ? Title : Label;

        return ArcSpecialParts.Style(
            card,
            "arc-server-rack",
            "flex w-full flex-col rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }
}
