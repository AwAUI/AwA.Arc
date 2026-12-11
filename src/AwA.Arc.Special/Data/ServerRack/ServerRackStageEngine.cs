using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Custom-drawn interactive hardware stage engine of <see cref="ServerRack"/>. Owns the simulation loop state,
/// responsive rack geometry, pointer drag physics, keyboard navigation, and zero-allocation per-frame drawing.
/// </summary>
internal sealed partial class ServerRackStageEngine
{
    internal const double StagePadTop = 18.0;
    internal const double StagePadSide = 12.0;
    internal const double StagePadBottom = 22.0;
    internal const double RackTopPad = 12.0;
    internal const double PlinthMarginTop = 8.0;
    internal const double PlinthHeight = 18.0;
    internal const double LidOverhang = 48.0;
    internal const double IdleFrameInterval = 1.0 / 12.0;
    internal const double RackMaxWidth = 640.0;

    private static readonly string[] s_metricLabels = ["CPU", "Memory", "Network"];
    private static readonly string[] s_cycleLabels = ["Power cycle", "Restarting", "Back online"];

    private readonly ServerRack _owner;
    private readonly List<ServerRackUnitState> _ordered = [];
    private readonly Dictionary<string, ServerRackUnitState> _states = new(StringComparer.Ordinal);
    private readonly ServerRackTextCache _textCache = new();
    private readonly Dictionary<(int W, int H), (VectorPath Holes, VectorPath Edges)> _ventGeoCache = [];
    private readonly Dictionary<(int W, int H), VectorPath> _driveVentGeoCache = [];
    private readonly PathBuilder _sparkLineBuilder = new();
    private readonly PathBuilder _sparkAreaBuilder = new();
    private readonly PathBuilder _geoBuilder = new();
    private readonly PathBuilder _geoBuilder2 = new();

    // Cached layout geometry
    private double _containerWidth = 640.0;
    private double _uHeight = 40.0;
    private double _earWidth = 24.0;
    private double _lidDepth = 168.0;
    private double _colGap = 9.0;
    private double _frameWidth = 11.0;
    private double _screwSize = 11.0;
    private double _handleWidth = 5.0;
    private double _rackLeft;
    private double _rackWidth = 600.0;
    private double _wellLeft;
    private double _wellTop;
    private double _wellWidth = 578.0;
    private double _wellHeight;
    private double _stageHeight = 460.0;
    private double _surfaceWidth = 640.0;

    // Cached static layout vector paths (rebuilt only on resize)
    private bool _layoutGeometriesDirty = true;
    private VectorPath? _topVentDotsPath;
    private VectorPath? _mountHolesPath;
    private VectorPath? _mountHoleRimsPath;
    private VectorPath? _lidVentDotsPath;
    private double _lidVentDotsWidth = -1.0;

    // Retained static DisplayList caches (DPI-independent, crisp at any Retina scale, zero per-frame rebuild!)
    private DisplayList? _chassisDisplayList;
    private ChassisCacheKey _chassisCacheKey;
    private readonly Dictionary<string, CachedUnitFaceplate> _faceplateCache = new(StringComparer.Ordinal);
    private int _paletteVersion;
    private int _fontVersion;

    // Simulation state
    private string? _openTarget;
    private double _simTime;
    private double _clock;
    private double _light = 0.5;
    private double _lightV;
    private double _pointerX = 0.5;
    private bool _pointerIn;
    private double _cam;
    private double _camV;
    private double _camTarget;
    private double _sway;
    private double _swayV;
    private double _bump;
    private double _bumpV;
    private bool _waveActive;
    private double _waveTime;
    private int _waveOrigin;
    private double _powerDraw = -1.0;
    private bool _entered;
    private bool _interacted;
    private bool _dragging;
    private bool _needsRestartLoop;
    private double _idleFrameAccum;

    // Keyboard & focus tracking
    private int _focusedIndex = -1;
    private ServerRackTargetKind _focusedKind = ServerRackTargetKind.Unit;
    private bool _focusedVisible;

    // Active drag tracking
    private DragSession? _drag;
    private double _suppressClickUntil;
    private string _cursor = "default";

    // Theme palette & render cache
    private ServerRackPalette _palette;
    private ServerRackRenderCache? _cache;
    private double _typeXS = 12.0;
    private double _typeSM = 14.0;
    private double _typeBase = 16.0;

    private readonly record struct ChassisCacheKey(
        int PaletteVersion,
        int RackLeftHalf,
        int RackWidthHalf,
        int WellHeightHalf,
        int FrameWidthHalf,
        int UHeightHalf);

    private readonly record struct FaceplateCacheKey(
        int WidthHalf,
        int HeightHalf,
        int PaletteVersion,
        int FontVersion,
        int ReadoutWidthHalf,
        string Name,
        string? Role,
        ServerRackUnitKind Kind,
        int Size,
        bool Compact480,
        bool Compact380,
        int ScrewBaseKey);

    private sealed class CachedUnitFaceplate
    {
        public FaceplateCacheKey Key;
        public required DisplayList List;
    }

    private sealed class DragSession
    {
        public required string UnitId;
        public long PointerId;
        public double StartY;
        public double StartS;
        public double LastY;
        public double LastClock;
        public double Velocity;
        public bool Moved;
        public bool FromFace;
    }

    public ServerRackStageEngine(ServerRack owner)
    {
        _owner = owner;
    }

    internal IReadOnlyList<ServerRackUnitState> UnitStates => _ordered;
    internal double CurrentPowerDraw => _powerDraw;
    internal double LidDepth => _lidDepth;
    internal double RackLeft => _rackLeft;
    internal double RackWidth => _rackWidth;
    internal double WellLeft => _wellLeft;
    internal double WellTop => _wellTop;
    internal double WellWidth => _wellWidth;
    internal double WellHeight => _wellHeight;
    internal double StageHeight => _stageHeight;
    internal double ContainerWidth => _containerWidth;
    internal double Sway => _sway;
    internal double Bump => _bump;
    internal double CameraY => _cam;
    internal bool NeedsRestartLoop => _needsRestartLoop;
    internal string Cursor => _cursor;
    internal string? FocusedUnitId => _focusedIndex >= 0 && _focusedIndex < _ordered.Count ? _ordered[_focusedIndex].Id : null;
    internal ServerRackTargetKind FocusedTargetKind => _focusedKind;
    internal bool IsFocusVisible => _focusedVisible;

    public void UpdatePalette(ServerRackPalette palette, double typeXS, double typeSM, double typeBase)
    {
        var paletteChanged = _cache is null || _palette != palette;
        var fontChanged = Math.Abs(_typeXS - typeXS) > 0.01
            || Math.Abs(_typeSM - typeSM) > 0.01
            || Math.Abs(_typeBase - typeBase) > 0.01;
        _palette = palette;
        _typeXS = typeXS;
        _typeSM = typeSM;
        _typeBase = typeBase;
        if (paletteChanged)
        {
            _cache = ServerRackRenderCache.Build(palette);
            _paletteVersion++;
            InvalidateDisplayListCaches();
        }
        if (fontChanged)
        {
            _textCache.Clear();
            _fontVersion++;
            _faceplateCache.Clear();
        }
    }

    public bool SetContainerWidth(double width)
    {
        if (double.IsNaN(width) || width <= 0)
        {
            return false;
        }
        if (Math.Abs(_containerWidth - width) > 0.5)
        {
            _containerWidth = width;
            RecomputeMetrics();
            return true;
        }
        return false;
    }

    public void SyncUnits(IReadOnlyList<ServerRackUnit> units)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        _ordered.Clear();

        for (var i = 0; i < units.Count; i++)
        {
            var unit = units[i];
            var id = unit.EffectiveId;
            seen.Add(id);

            if (_states.TryGetValue(id, out var existing))
            {
                existing.UpdateFromModel(unit, i);
                _ordered.Add(existing);
            }
            else
            {
                var created = new ServerRackUnitState(unit, i, _openTarget);
                _states[id] = created;
                _ordered.Add(created);
            }
        }

        if (_states.Count != seen.Count)
        {
            var stale = new List<string>();
            foreach (var key in _states.Keys)
            {
                if (!seen.Contains(key))
                {
                    stale.Add(key);
                }
            }
            foreach (var key in stale)
            {
                _states.Remove(key);
                _faceplateCache.Remove(key);
            }
        }

        if (_focusedIndex >= _ordered.Count)
        {
            _focusedIndex = _ordered.Count - 1;
        }

        RecomputeMetrics();
        RefreshPowerDrawSnapshot();
        UpdateRestartLoopRequirement();
    }

    public void SyncUnitStatus(string unitId, ServerRackUnitStatus newStatus)
    {
        if (!_states.TryGetValue(unitId, out var state))
        {
            return;
        }
        if (state.Status == newStatus)
        {
            return;
        }

        var oldStatus = state.Status;
        state.Status = newStatus;
        if (newStatus != ServerRackUnitStatus.Restarting)
        {
            state.IsRestarting = false;
            state.RestartElapsed = 0;
        }
        if (newStatus == ServerRackUnitStatus.Error && oldStatus != ServerRackUnitStatus.Error)
        {
            state.Jolt = 1.0;
        }
        if (newStatus == ServerRackUnitStatus.Healthy && oldStatus == ServerRackUnitStatus.Error)
        {
            state.UpStart = _clock;
        }

        UpdateRestartLoopRequirement();
    }

    public void SetOpenTarget(string? unitId, bool markInteracted)
    {
        if (markInteracted)
        {
            _interacted = true;
        }
        _openTarget = unitId;
        var level = _owner.EffectiveMotionLevel;
        var reduced = level != ArcMotionLevel.Full;

        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            var target = string.Equals(st.Id, unitId, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (Math.Abs(st.Target - target) > 0.001)
            {
                st.Target = target;
                if (reduced)
                {
                    st.S = target;
                    st.V = 0;
                    st.Fade = level == ArcMotionLevel.Off ? 1.0 : 0.0;
                    st.Chart = target > 0.5 ? 1.0 : 0.0;
                    st.ChartV = 0;
                    Array.Fill(st.Dots, target > 0.5 ? 1.0 : 0.0);
                    Array.Fill(st.DotsV, 0.0);
                    st.Screw = target > 0.04 ? -150.0 : 0.0;
                    st.ScrewV = 0;
                }
            }
        }

        if (level == ArcMotionLevel.Off)
        {
            UpdateCameraTarget();
            _cam = _camTarget;
            _camV = 0;
        }
    }

    public bool StartPowerCycle(string unitId)
    {
        if (!_states.TryGetValue(unitId, out var state))
        {
            return false;
        }
        if (state.Status == ServerRackUnitStatus.Restarting || state.IsRestarting)
        {
            return false;
        }

        var oldStatus = state.Status;
        state.IsRestarting = true;
        state.RestartElapsed = 0.0;
        state.RestartWasError = oldStatus == ServerRackUnitStatus.Error;
        state.Status = ServerRackUnitStatus.Restarting;
        state.Ring = 1.0;
        state.Jolt = 0.0;
        state.BackOnlineRemaining = 0.0;
        if (_owner.EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            state.PressV += 4.0;
        }

        _owner.OnStageRestartStarted(state.Unit, oldStatus);
        UpdateRestartLoopRequirement();
        return true;
    }

    public bool ShouldRunLoop(bool isPaused)
    {
        var level = _owner.EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off && !_needsRestartLoop)
        {
            return false;
        }
        if (isPaused && !HasInteractiveMotion() && (_entered || !_owner.AutoOpenFault))
        {
            return false;
        }
        return true;
    }

    public bool TickFrame(double dt, bool isPaused)
    {
        dt = Math.Min(0.05, Math.Max(0.0, dt));
        var interactive = HasInteractiveMotion();

        if (isPaused && !interactive && (_entered || !_owner.AutoOpenFault))
        {
            _idleFrameAccum = 0.0;
            return false;
        }

        // Pace passive idle telemetry to ~24fps while keeping interactions and drawer physics at full 60fps.
        if (!interactive)
        {
            _idleFrameAccum += dt;
            if (_idleFrameAccum < IdleFrameInterval * 0.9)
            {
                return false;
            }
            dt = Math.Min(0.05, _idleFrameAccum);
            _idleFrameAccum = 0.0;
        }
        else
        {
            _idleFrameAccum = 0.0;
        }

        StepSimulation(dt);
        return true;
    }

    public void StepSimulation(double dt)
    {
        var reduced = _owner.EffectiveMotionLevel != ArcMotionLevel.Full;
        var simDt = _owner.IsPaused ? 0.0 : dt * Math.Max(0.0, _owner.Speed);
        _simTime += simDt;
        _clock += dt;

        var restartSec = Math.Max(0.8, _owner.RestartDuration.TotalSeconds);

        var lightTarget = reduced
            ? 0.5
            : _pointerIn
                ? _pointerX
                : 0.5 + 0.3 * Math.Sin(0.42 * _clock) + 0.07 * Math.Sin(1.13 * _clock + 1.7);
        if (reduced)
        {
            _light = 0.5;
            _lightV = 0;
        }
        else
        {
            ServerRackMath.StepSpring(ref _light, ref _lightV, lightTarget, 5.5, 1.0, dt);
        }

        UpdateCameraTarget();
        if (reduced)
        {
            _cam = _camTarget;
            _camV = 0;
        }
        else
        {
            ServerRackMath.StepSpring(ref _cam, ref _camV, _camTarget, 8.0, 1.0, dt);
        }

        ServerRackMath.StepSpring(ref _sway, ref _swayV, 0.0, 21.0, 0.14, dt);
        ServerRackMath.StepSpring(ref _bump, ref _bumpV, 0.0, 34.0, 0.30, dt);
        if (Math.Abs(_sway) < 1e-4 && Math.Abs(_swayV) < 1e-3)
        {
            _sway = _swayV = 0.0;
        }
        if (Math.Abs(_bump) < 1e-3 && Math.Abs(_bumpV) < 1e-2)
        {
            _bump = _bumpV = 0.0;
        }

        if (_waveActive)
        {
            _waveTime += dt;
            if (_waveTime > 2.0)
            {
                _waveActive = false;
            }
        }

        var clickDecay = Math.Exp(-dt / 0.14);
        var ringDecay = Math.Exp(-dt / 0.25);
        var powerUpBlend = 1.0 - Math.Exp(-dt / 0.14);
        var powerDownBlend = 1.0 - Math.Exp(-dt / 0.07);
        var labelBlend = 1.0 - Math.Exp(-dt / 0.08);
        var fadeBlend = 1.0 - Math.Exp(-dt / 0.06);

        var totalDraw = 0.0;
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];

            if (!st.IsDragging)
            {
                if (reduced)
                {
                    st.S = st.Target;
                    st.V = 0;
                }
                else if (Math.Abs(st.S - st.Target) > 1e-5 || Math.Abs(st.V) > 1e-5)
                {
                    var prevS = st.S;
                    var opening = st.Target >= 0.5;
                    var aim = opening
                        ? (st.S > 1.0001 ? 1.0 : 1.09)
                        : (st.S < -0.0001 ? 0.0 : -0.06);
                    ServerRackMath.StepSpring(ref st.S, ref st.V, aim, opening ? 11.5 : 14.0, opening ? 0.62 : 0.70, dt);

                    if (prevS <= 1.0 && st.S > 1.0 && st.V > 0.0)
                    {
                        var impact = st.V;
                        st.S = 1.0;
                        st.V = impact < 0.3 ? 0.0 : -0.34 * impact;
                        if (impact >= 0.3)
                        {
                            ApplyStopHit(st, impact, closing: false);
                        }
                    }
                    else if (prevS >= 0.0 && st.S < 0.0 && st.V < 0.0)
                    {
                        var impact = -st.V;
                        st.S = 0.0;
                        st.V = impact < 0.3 ? 0.0 : 0.26 * impact;
                        if (impact >= 0.3)
                        {
                            ApplyStopHit(st, impact, closing: true);
                        }
                    }
                }
            }

            if (reduced)
            {
                st.Hover = st.Press = st.Pop = 0.0;
                st.HoverV = st.PressV = st.PopV = 0.0;
                st.Screw = st.S > 0.04 ? -150.0 : 0.0;
                st.ScrewV = 0.0;
                if (st.Fade < 1.0)
                {
                    st.Fade += (1.0 - st.Fade) * fadeBlend;
                    if (1.0 - st.Fade < 0.01)
                    {
                        st.Fade = 1.0;
                    }
                }
            }
            else
            {
                st.Fade = 1.0;
                var liftTarget = (st.HoverTarget > 0.5 || st.FocusTarget > 0.5) && !st.IsDragging ? 1.0 : 0.0;
                ServerRackMath.StepSpring(ref st.Hover, ref st.HoverV, liftTarget, 22.0, 0.68, dt);
                ServerRackMath.StepSpring(ref st.Press, ref st.PressV, st.PressTarget, 34.0, 0.60, dt);
                ServerRackMath.StepSpring(ref st.Pop, ref st.PopV, 0.0, 15.0, 0.30, dt);
                ServerRackMath.StepSpring(ref st.Screw, ref st.ScrewV, st.S > 0.04 ? -150.0 : 0.0, 9.0, 0.50, dt);
            }

            var pwScaleTarget = st.PowerPressed ? 0.84 : 1.0;
            var cycScaleTarget = st.CyclePressed && st.Status != ServerRackUnitStatus.Restarting ? 0.96 : 1.0;
            if (reduced)
            {
                st.PowerScale = pwScaleTarget;
                st.CycleScale = cycScaleTarget;
            }
            else
            {
                ServerRackMath.StepSpring(ref st.PowerScale, ref st.PowerScaleV, pwScaleTarget, st.PowerPressed ? 42.0 : 20.0, 0.65, dt);
                ServerRackMath.StepSpring(ref st.CycleScale, ref st.CycleScaleV, cycScaleTarget, st.CyclePressed ? 42.0 : 20.0, 0.65, dt);
            }

            if (st.Click > 1e-4)
            {
                st.Click *= clickDecay;
                if (st.Click < 1e-4)
                {
                    st.Click = 0.0;
                }
            }

            if (st.S < 0.02 && st.Target < 0.5 && !st.IsDragging)
            {
                st.Chart = 0.0;
                st.ChartV = 0.0;
                st.Dots[0] = st.Dots[1] = st.Dots[2] = 0.0;
                st.DotsV[0] = st.DotsV[1] = st.DotsV[2] = 0.0;
            }
            else if (reduced)
            {
                st.Chart = 1.0;
                st.Dots[0] = st.Dots[1] = st.Dots[2] = 1.0;
            }
            else
            {
                var chartTarget = (st.Target >= 0.5 || st.IsDragging) && st.S > 0.5 ? 1.0 : 0.0;
                ServerRackMath.StepSpring(ref st.Chart, ref st.ChartV, chartTarget, 6.5, 1.0, dt);
                for (var m = 0; m < 3; m++)
                {
                    var dotTarget = ServerRackMath.EaseOutCubic((st.Chart - 0.14 * m) / 0.72) > 0.97 ? 1.0 : 0.0;
                    ServerRackMath.StepSpring(ref st.Dots[m], ref st.DotsV[m], dotTarget, 19.0, 0.42, dt);
                }
            }

            if (st.IsRestarting)
            {
                st.RestartElapsed += dt;
                if (st.RestartElapsed >= restartSec)
                {
                    CompletePowerCycle(st);
                }
            }

            if (st.GlintElapsed >= 0.0)
            {
                st.GlintElapsed += dt;
                if (st.GlintElapsed >= 1.0)
                {
                    st.GlintElapsed = -1.0;
                }
            }
            if (st.BloomElapsed >= 0.0)
            {
                st.BloomElapsed += dt;
                if (st.BloomElapsed >= 0.82)
                {
                    st.BloomElapsed = -1.0;
                }
            }
            if (st.BackOnlineRemaining > 0.0)
            {
                st.BackOnlineRemaining = Math.Max(0.0, st.BackOnlineRemaining - dt);
                if (st.BackOnlineRemaining == 0.0)
                {
                    UpdateRestartLoopRequirement();
                }
            }

            var desiredLabel = st.Status == ServerRackUnitStatus.Restarting
                ? 1
                : st.BackOnlineRemaining > 0.0 && st.Status == ServerRackUnitStatus.Healthy
                    ? 2
                    : 0;
            st.ActiveCycleLabel = desiredLabel;
            for (var l = 0; l < 3; l++)
            {
                var target = l == desiredLabel ? 1.0 : 0.0;
                if (reduced)
                {
                    st.CycleLabelProgress[l] = target;
                }
                else if (Math.Abs(st.CycleLabelProgress[l] - target) > 0.005)
                {
                    st.CycleLabelProgress[l] += (target - st.CycleLabelProgress[l]) * labelBlend;
                    if (Math.Abs(st.CycleLabelProgress[l] - target) < 0.005)
                    {
                        st.CycleLabelProgress[l] = target;
                    }
                }
            }

            var phase = st.GetRestartPhase(restartSec);
            var powered = phase is not (ServerRackRestartPhase.Shutdown or ServerRackRestartPhase.Off) ? 1.0 : 0.0;
            if (Math.Abs(powered - st.Power) > 0.002)
            {
                st.Power += (powered - st.Power) * (powered > 0.5 ? powerUpBlend : powerDownBlend);
                if (Math.Abs(powered - st.Power) < 0.002)
                {
                    st.Power = powered;
                }
            }

            if (st.Ring > 1e-4)
            {
                st.Ring *= ringDecay;
                if (st.Ring < 1e-4)
                {
                    st.Ring = 0.0;
                }
            }

            st.Phase += simDt / 0.5;
            while (st.Phase >= 1.0)
            {
                st.Phase -= 1.0;
                st.AdvanceSample(phase);
                st.SparkDirty = true;
            }

            var cpuNow = ServerRackMath.Clamp(ServerRackMath.SampleHead(st.Cpu, st.Phase));
            var blinkRate = phase == ServerRackRestartPhase.Boot
                ? 18.0
                : phase != ServerRackRestartPhase.None
                    ? 0.0
                    : st.Status == ServerRackUnitStatus.Error
                        ? 0.25
                        : 0.5 + 16.0 * Math.Pow(cpuNow, 1.4);

            if (simDt > 0.0 || phase != ServerRackRestartPhase.None)
            {
                var stepDt = simDt > 0.0 ? simDt : dt;
                st.Act *= Math.Exp(-stepDt / 0.045);
                if (st.NextRandom() < 1.0 - Math.Exp(-blinkRate * stepDt))
                {
                    st.Act = 0.6 + 0.4 * st.NextRandom();
                }

                if (st.Leds.Length > 0)
                {
                    var ledDecay = (float)Math.Exp(-stepDt / 0.05);
                    var rateBase = 0.55 * blinkRate * stepDt;
                    for (var k = 0; k < st.Leds.Length; k++)
                    {
                        st.Leds[k] *= ledDecay;
                        if (st.NextRandom() < 1.0 - Math.Exp(-rateBase * st.Weights[k]))
                        {
                            st.Leds[k] = (float)(0.7 + 0.3 * st.NextRandom());
                        }
                    }
                }
            }

            if (st.Kind == ServerRackUnitKind.Server && st.Size == 2)
            {
                var fanTarget = phase is ServerRackRestartPhase.Shutdown or ServerRackRestartPhase.Off
                    ? 0.0
                    : phase == ServerRackRestartPhase.Boot
                        ? 2.6
                        : 0.7 + 1.5 * cpuNow;
                var fanDt = phase != ServerRackRestartPhase.None ? dt : simDt;
                if (fanDt > 0.0)
                {
                    st.Fan += (fanTarget - st.Fan) * (1.0 - Math.Exp(-fanDt / (fanTarget < st.Fan ? 1.3 : 0.6)));
                    if (!reduced)
                    {
                        st.FanAngle = (st.FanAngle + 360.0 * st.Fan * fanDt) % 360.0;
                    }
                }
            }

            if (st.Jolt > 0.0)
            {
                st.Jolt = Math.Max(0.0, st.Jolt - 2.2 * dt);
            }

            totalDraw += st.Power * (st.Base.IdleKw + st.Base.PeakKw * cpuNow);
        }

        _powerDraw = _powerDraw < 0.0
            ? totalDraw
            : _powerDraw + (totalDraw - _powerDraw) * (1.0 - Math.Exp(-dt / 0.35));
        _owner.UpdatePowerDraw(_powerDraw);

        if (!_entered && _clock > 0.7)
        {
            _entered = true;
            if (!_interacted)
            {
                _owner.OnStageEntranceReady();
            }
        }
    }

    public bool HasInteractiveMotion()
    {
        if (_dragging || _pointerIn || _waveActive || _needsRestartLoop
            || Math.Abs(_cam - _camTarget) > 0.05 || Math.Abs(_camV) > 0.05
            || Math.Abs(_sway) > 1e-4 || Math.Abs(_bump) > 1e-3)
        {
            return true;
        }
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            if (st.IsDragging || st.IsRestarting || st.GlintElapsed >= 0 || st.BloomElapsed >= 0
                || Math.Abs(st.V) > 1e-3 || Math.Abs(st.S - st.Target) > 1e-3
                || st.Hover > 1e-3 || Math.Abs(st.HoverV) > 1e-3
                || st.Press > 1e-3 || Math.Abs(st.PressV) > 1e-3
                || Math.Abs(st.Pop) > 1e-3 || Math.Abs(st.PopV) > 1e-3
                || Math.Abs(st.PowerScale - 1.0) > 1e-3 || Math.Abs(st.PowerScaleV) > 1e-3
                || Math.Abs(st.CycleScale - 1.0) > 1e-3 || Math.Abs(st.CycleScaleV) > 1e-3
                || Math.Abs(st.ScrewV) > 0.05 || Math.Abs(st.ChartV) > 1e-3
                || st.Click > 0.01 || st.Ring > 1e-3 || st.Jolt > 1e-3 || st.Fade < 0.995)
            {
                return true;
            }
        }
        return false;
    }

    internal void RecomputeMetrics()
    {
        var cw = Math.Max(240.0, _containerWidth);
        var cqi = cw / 100.0;

        _uHeight = ServerRackMath.Clamp(4.4 * cqi + 12.0, 30.0, 42.0);
        _earWidth = ServerRackMath.Clamp(2.2 * cqi + 10.0, 17.0, 26.0);
        _lidDepth = ServerRackMath.Clamp(6.0 * cqi + 130.0, 152.0, 172.0);
        _colGap = ServerRackMath.Clamp(1.4 * cqi, 6.0, 12.0);
        _frameWidth = ServerRackMath.Clamp(1.2 * cqi + 4.0, 8.0, 12.0);
        _screwSize = ServerRackMath.Clamp(1.1 * cqi + 5.0, 9.0, 12.0);
        _handleWidth = ServerRackMath.Clamp(0.5 * cqi + 2.0, 4.0, 6.0);

        var y = 0.0;
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            st.Top = y;
            st.Height = st.Size == 2 ? _uHeight * 2.0 : _uHeight;
            st.SparkDirty = true;
            y += st.Height;
        }
        _wellHeight = y;
        _stageHeight = StagePadTop + RackTopPad + _wellHeight + PlinthMarginTop + PlinthHeight + StagePadBottom;
        _layoutGeometriesDirty = true;
        _ventGeoCache.Clear();
        _driveVentGeoCache.Clear();
        InvalidateDisplayListCaches();
    }

    internal void UpdateRackHorizontalBounds(double availableWidth)
    {
        if (double.IsNaN(availableWidth) || availableWidth <= 0)
        {
            return;
        }
        _surfaceWidth = availableWidth;
        var inner = Math.Max(0.0, availableWidth - 2.0 * StagePadSide);
        var nextRackW = Math.Min(inner, RackMaxWidth);
        var nextRackL = (availableWidth - nextRackW) * 0.5;
        if (Math.Abs(nextRackW - _rackWidth) > 0.25 || Math.Abs(nextRackL - _rackLeft) > 0.25)
        {
            _layoutGeometriesDirty = true;
            InvalidateDisplayListCaches();
        }
        _rackWidth = nextRackW;
        _rackLeft = nextRackL;
        _wellLeft = _rackLeft + _frameWidth;
        _wellTop = StagePadTop + RackTopPad;
        _wellWidth = Math.Max(0.0, _rackWidth - 2.0 * _frameWidth);
    }

    internal Rect GetUnitFaceRect(ServerRackUnitState st, double camY)
    {
        var u = ServerRackMath.Clamp(st.S, 0.0, 1.4);
        var dy = st.S * _lidDepth + 2.2 * st.Hover * (1.0 - 0.6 * u) + 2.0 * st.Pop;
        return new Rect((float)_wellLeft, (float)(_wellTop + st.Top + camY + dy), (float)_wellWidth, (float)Math.Max(0.0, st.Height - 1.0));
    }

    internal Rect GetPowerButtonRect(ServerRackUnitState st, Rect faceRect)
    {
        var pw = st.Size == 2 ? 20.0 : 16.0;
        var cx = faceRect.X + _earWidth + _colGap + pw * 0.5;
        var cy = faceRect.Y + faceRect.Height * 0.5;
        return new Rect((float)(cx - pw * 0.5), (float)(cy - pw * 0.5), (float)pw, (float)pw);
    }

    internal Rect GetLidCycleButtonRect(ServerRackUnitState st, double camY)
    {
        var u = ServerRackMath.Clamp(st.S, 0.0, 1.4);
        var dy = st.S * _lidDepth + 2.2 * st.Hover * (1.0 - 0.6 * u) + 2.0 * st.Pop;
        var lidTop = _wellTop + st.Top + camY + dy - _lidDepth - LidOverhang;
        var lidH = _lidDepth + LidOverhang;
        var panelH = _lidDepth - 22.0;
        var panelX = _wellLeft + _earWidth + 5.0;
        var panelW = Math.Max(0.0, _wellWidth - 2.0 * _earWidth - 10.0);
        var panelY = lidTop + lidH - 6.0 - panelH;
        var compact = _containerWidth <= 480.0;
        var padX = compact ? 10.0 : 12.0;
        var padY = compact ? 8.0 : 10.0;
        var btnW = compact ? 96.0 : 108.0;
        const double btnH = 28.0;
        return new Rect((float)(panelX + panelW - padX - btnW), (float)(panelY + padY), (float)btnW, (float)btnH);
    }

    private void UpdateCameraTarget()
    {
        ServerRackUnitState? openUnit = null;
        for (var i = 0; i < _ordered.Count; i++)
        {
            if (_ordered[i].Target >= 0.5)
            {
                openUnit = _ordered[i];
            }
        }
        if (!_dragging)
        {
            _camTarget = openUnit is not null
                ? -Math.Max(0.0, _wellTop + openUnit.Top + _lidDepth + 1.026 * openUnit.Height + 22.0 - (_stageHeight - 10.0))
                : 0.0;
        }
    }

    private void UpdateRestartLoopRequirement()
    {
        var any = false;
        for (var i = 0; i < _ordered.Count; i++)
        {
            if (_ordered[i].IsRestarting || _ordered[i].BackOnlineRemaining > 0.0)
            {
                any = true;
                break;
            }
        }
        _needsRestartLoop = any;
    }

    private void ApplyStopHit(ServerRackUnitState st, double impact, bool closing)
    {
        var k = Math.Min(1.0, impact / 3.0);
        _swayV += (st.Index % 2 == 1 ? 1.0 : -1.0) * k * (closing ? 6.0 : 4.0);
        _bumpV += k * (closing ? 70.0 : 40.0);
        st.Click = Math.Min(1.0, st.Click + 2.2 * k);
        if (closing)
        {
            st.Jolt = Math.Max(st.Jolt, 0.22 * k);
        }
    }

    private void CompletePowerCycle(ServerRackUnitState st)
    {
        st.IsRestarting = false;
        st.RestartElapsed = 0.0;
        st.Status = ServerRackUnitStatus.Healthy;
        st.UpStart = _clock;
        st.BackOnlineRemaining = 2.2;

        if (_owner.EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _waveActive = true;
            _waveTime = 0.0;
            _waveOrigin = st.Index;
            st.PopV += 7.0;
            st.GlintElapsed = 0.0;
            st.BloomElapsed = 0.0;
        }

        _owner.OnStageRestartCompleted(st.Unit);
        UpdateRestartLoopRequirement();
    }

    private void RefreshPowerDrawSnapshot()
    {
        var sum = 0.0;
        for (var i = 0; i < _ordered.Count; i++)
        {
            var b = _ordered[i].Base;
            sum += b.IdleKw + b.PeakKw * b.Load;
        }
        if (_powerDraw < 0.0)
        {
            _powerDraw = sum;
        }
        _owner.UpdatePowerDraw(_powerDraw);
    }

    private void InvalidateDisplayListCaches()
    {
        _chassisDisplayList = null;
        _chassisCacheKey = default;
        _faceplateCache.Clear();
    }

    public void ClearCaches()
    {
        InvalidateDisplayListCaches();
        _textCache.Clear();
        _ventGeoCache.Clear();
        _driveVentGeoCache.Clear();
        _layoutGeometriesDirty = true;
    }
}
