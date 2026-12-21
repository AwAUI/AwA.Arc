using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Faithful 3D orthographic globe renderer &amp; physics engine matching official <c>uiarc.dev/components/blocks/revenue-globe</c>:
/// Natural Earth 1:110m Fibonacci dot lattice (8 depth buckets for land circles &amp; sea squares),
/// <see cref="ShowpieceOrbitCamera"/> with great-circle Slerp flights, ±65° pitch rubber-banding &amp; home tilt return (22°),
/// ×0.987 release inertia, optional idle back-and-forth yaw drift (±43° at 4°/s), ground shadow arcs + 4-tier lifted
/// payment arcs with 350ms hold &amp; 435ms tail chase, geodesic launch &amp; HQ arrival rings, still arcs under reduced motion,
/// and hover/selection/region-top-3 rings + haloed labels.
/// </summary>
internal sealed class RevenueGlobeEngine
{
    internal sealed class CityCache
    {
        public required RevenueCityFlow Flow;
        public GlobeVec3 Unit;
        public GlobeVec3 TangentU;
        public GlobeVec3 TangentV;
        public float[] LiftedArc = new float[RevenueGlobeMath.ArcPoints * 3];
        public float[] GroundArc = new float[RevenueGlobeMath.ArcPoints * 3];
        public double Theta;
        public double FlightDuration;
        public double DayUsd;
        public double LiveBonusUsd;
        public bool IsHq;
    }

    private struct FlightArc
    {
        public int CityIndex;
        public double Age;
        public double Duration;
        public double Weight;
        public bool Landed;
    }

    private struct SurfaceRing
    {
        public GlobeVec3 Center;
        public GlobeVec3 U;
        public GlobeVec3 V;
        public double Age;
        public double Duration;
        public double Angle;
        public bool Arrival;
    }

    private const int MaxArcs = 64;
    private const int MaxRings = 40;
    private const int RingSegments = 20;

    private static readonly double[] s_ringCos = BuildRingTrig(cos: true);
    private static readonly double[] s_ringSin = BuildRingTrig(cos: false);
    private static readonly Stroke[] s_arcStrokes = BuildArcStrokes();

    private static double[] BuildRingTrig(bool cos)
    {
        var arr = new double[RingSegments + 1];
        for (int j = 0; j <= RingSegments; j++)
        {
            double phi = j * 2.0 * Math.PI / RingSegments;
            arr[j] = cos ? Math.Cos(phi) : Math.Sin(phi);
        }
        return arr;
    }

    private static Stroke[] BuildArcStrokes()
    {
        var arr = new Stroke[17]; // widths 1.0 .. 2.6 in 0.1 steps
        for (int i = 0; i < arr.Length; i++)
            arr[i] = new Stroke(1.0f + i * 0.1f, StrokeCap.Round, StrokeJoin.Round);
        return arr;
    }

    private static Stroke QuantizedArcStroke(float width)
    {
        int idx = Math.Clamp((int)MathF.Round((width - 1.0f) * 10f), 0, s_arcStrokes.Length - 1);
        return s_arcStrokes[idx];
    }

    private readonly ShowpieceOrbitCamera _camera;
    private readonly ShowpieceCanvasText _text = new();
    private readonly List<CityCache> _cities = new();
    private readonly Dictionary<string, int[]> _top3ByRegion = new(StringComparer.OrdinalIgnoreCase);
    private readonly Point[][] _landPts = CreatePointBuckets();
    private readonly int[] _landCounts = new int[RevenueGlobeMath.Buckets];
    private readonly Rect[][] _oceanRects = CreateRectBuckets();
    private readonly int[] _oceanCounts = new int[RevenueGlobeMath.Buckets];
    private CircleInstance[] _cityDots = new CircleInstance[64];
    private readonly FlightArc[] _arcs = new FlightArc[MaxArcs];
    private int _arcCount;

    // Retained static globe base (disc + outline + 14,850 Fibonacci dots + city dots) when camera is stationary
    private DisplayList? _baseCache;
    private double _baseCacheLon = double.NaN, _baseCacheLat = double.NaN, _baseCacheZoom = double.NaN;
    private float _baseCacheW, _baseCacheH;
    private string _baseCacheRegion = "";
    private int _baseCacheProgBucket = -1;
    private Color _baseCacheFg, _baseCacheBorder;
    private int _dataVersion;
    private int _baseCacheDataVer = -1;

    // Cached hover tooltip string (0 string allocs per frame while hovering)
    private string? _tipCity;
    private int _tipRevBucket = -1;
    private string _tipSub = "";
    private string _tipBadge = "";

    private static Point[][] CreatePointBuckets()
    {
        var arr = new Point[RevenueGlobeMath.Buckets][];
        for (int i = 0; i < arr.Length; i++) arr[i] = new Point[1024];
        return arr;
    }

    private static Rect[][] CreateRectBuckets()
    {
        var arr = new Rect[RevenueGlobeMath.Buckets][];
        for (int i = 0; i < arr.Length; i++) arr[i] = new Rect[256];
        return arr;
    }
    private readonly SurfaceRing[] _rings = new SurfaceRing[MaxRings];
    private int _ringCount;
    private readonly Point[] _run = new Point[RevenueGlobeMath.ArcPoints + 2];
    private readonly Point[] _ringPts = new Point[RingSegments + 1];

    private GlobeVec3 _hqUnit = GlobeVec3.FromLatLonDeg(39.74, -104.99);
    private GlobeVec3 _hqU;
    private GlobeVec3 _hqV;
    private string _hqName = "Denver";
    private double _homeTilt = ShowpieceProjection.Radians(22);

    private bool _dragging;
    private Point _lastPointer;
    private double _velX;
    private double _velY;
    private DateTime _lastMoveUtc;
    private double _spawnAccum;
    private int _nextSpawnCursor;
    private double _maxCityUsd = 1.0;
    private double _progress = 14.5 / 24.0;
    private Rect _lastBounds;

    public string? HoveredCity { get; private set; }
    public string? ListHoveredCity { get; set; }
    public string? SelectedCity { get; set; }
    public string ActiveRegion { get; set; } = "All";
    public bool IsReplaying { get; set; }
    public bool IsDragging => _dragging;
    public double CameraLonDeg => _camera.Yaw * 180.0 / Math.PI;
    public double CameraLatDeg => _camera.Pitch * 180.0 / Math.PI;
    public ArcMotionLevel MotionLevel { get => _camera.MotionLevel; set => _camera.MotionLevel = value; }

    public bool EnableIdleDrift
    {
        get => _camera.IsDriftEnabled;
        set => _camera.IsDriftEnabled = value && SelectedCity is null && ActiveRegion == "All";
    }

    public bool HasActiveMotion =>
        _dragging || _camera.IsMoving || _arcCount > 0 || _ringCount > 0;

    public RevenueGlobeEngine()
    {
        (_hqU, _hqV) = RevenueGlobeMath.Tangents(_hqUnit);
        _camera = new ShowpieceOrbitCamera
        {
            PitchMin = ShowpieceProjection.Radians(-65),
            PitchMax = ShowpieceProjection.Radians(65),
            PitchRubberBandDimension = ShowpieceProjection.Radians(25),
            PitchRubberBandFactor = 0.77,
            PitchReturnSpring = ShowpieceSprings.PitchHome,
            InertiaTimeConstant = ShowpieceInertia.TimeConstantFromFrameFactor(ShowpieceInertia.GlobeFrameFactor),
            ZoomMin = 0.5,
            ZoomMax = 3.0,
            IsDriftEnabled = false,
            DriftCenter = ShowpieceProjection.Radians(-104.99 + 40.0),
            DriftHalfRange = ShowpieceProjection.Radians(43),
            DriftSpeed = ShowpieceProjection.Radians(4),
            DriftTimeConstant = 1.4,
            DriftHandoffSpeed = ShowpieceProjection.Radians(10),
        };
        _camera.JumpTo(new ShowpieceOrbitPose { Yaw = ShowpieceProjection.Radians(-64.99), Pitch = _homeTilt, Zoom = 1 });
        _camera.PitchRest = _homeTilt;
    }

    public void SetHeadquarters(string name, double latDeg, double lonDeg)
    {
        if (string.Equals(_hqName, name, StringComparison.Ordinal)) return;
        _hqName = name;
        _hqUnit = GlobeVec3.FromLatLonDeg(latDeg, lonDeg);
        (_hqU, _hqV) = RevenueGlobeMath.Tangents(_hqUnit);
        _camera.DriftCenter = ShowpieceProjection.Radians(lonDeg + 40.0);
        RebuildArcs();
    }

    public void SetData(IReadOnlyList<RevenueCityFlow> allCities, double progress, string activeRegion)
    {
        _progress = Math.Clamp(progress, 0.0, 1.0);
        ActiveRegion = activeRegion;

        bool dirty = _cities.Count != allCities.Count;
        if (!dirty)
        {
            for (int i = 0; i < allCities.Count; i++)
            {
                if (!string.Equals(_cities[i].Flow.City, allCities[i].City, StringComparison.Ordinal))
                {
                    dirty = true;
                    break;
                }
            }
        }

        if (dirty)
        {
            _cities.Clear();
            _arcCount = 0;
            _ringCount = 0;
            for (int i = 0; i < allCities.Count; i++)
            {
                var flow = allCities[i];
                var unit = GlobeVec3.FromLatLonDeg(flow.LatDeg, flow.LonDeg);
                var (u, v) = RevenueGlobeMath.Tangents(unit);
                bool isHq = string.Equals(flow.City, _hqName, StringComparison.OrdinalIgnoreCase);
                var cache = new CityCache
                {
                    Flow = flow,
                    Unit = unit,
                    TangentU = u,
                    TangentV = v,
                    DayUsd = flow.DayUsd,
                    IsHq = isHq,
                };
                if (!isHq)
                {
                    RevenueGlobeMath.BuildArc(unit, _hqUnit, cache.LiftedArc, cache.GroundArc, out cache.Theta);
                    cache.FlightDuration = RevenueGlobeMath.FlightDuration(cache.Theta);
                }
                _cities.Add(cache);
            }
        }
        else
        {
            for (int i = 0; i < allCities.Count; i++)
            {
                _cities[i].Flow = allCities[i];
                _cities[i].DayUsd = allCities[i].DayUsd;
            }
        }

        double maxUsd = 1.0;
        for (int i = 0; i < _cities.Count; i++)
        {
            double v = _cities[i].DayUsd * _progress + _cities[i].LiveBonusUsd;
            if (v > maxUsd) maxUsd = v;
        }
        _maxCityUsd = maxUsd;

        if (dirty || _top3ByRegion.Count == 0)
        {
            RebuildRegionTop3();
            _dataVersion++;
        }
    }

    private void RebuildRegionTop3()
    {
        _top3ByRegion.Clear();
        var grouped = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < _cities.Count; i++)
        {
            if (_cities[i].IsHq) continue;
            string reg = _cities[i].Flow.Region;
            if (!grouped.TryGetValue(reg, out var list))
            {
                list = [];
                grouped[reg] = list;
            }
            list.Add(i);
        }
        foreach (var (reg, list) in grouped)
        {
            list.Sort((a, b) => _cities[b].DayUsd.CompareTo(_cities[a].DayUsd));
            int take = Math.Min(3, list.Count);
            var top = new int[take];
            for (int k = 0; k < take; k++) top[k] = list[k];
            _top3ByRegion[reg] = top;
        }
    }

    private int FindCityIndex(string cityName)
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            if (string.Equals(_cities[i].Flow.City, cityName, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private void RebuildArcs()
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            var c = _cities[i];
            c.IsHq = string.Equals(c.Flow.City, _hqName, StringComparison.OrdinalIgnoreCase);
            if (!c.IsHq)
            {
                RevenueGlobeMath.BuildArc(c.Unit, _hqUnit, c.LiftedArc, c.GroundArc, out c.Theta);
                c.FlightDuration = RevenueGlobeMath.FlightDuration(c.Theta);
            }
        }
    }

    public void FlyToCity(string cityName, bool instant = false)
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            if (string.Equals(_cities[i].Flow.City, cityName, StringComparison.OrdinalIgnoreCase))
            {
                FlyToUnit(_cities[i].Unit, zoom: 1.24, instant);
                return;
            }
        }
    }

    public void FlyToRegion(string region, bool instant = false)
    {
        if (region == "All")
        {
            ReleaseSelection();
            return;
        }
        Span<GlobeVec3> pts = stackalloc GlobeVec3[Math.Min(_cities.Count, 64)];
        Span<double> weights = stackalloc double[pts.Length];
        int count = 0;
        for (int i = 0; i < _cities.Count && count < pts.Length; i++)
        {
            if (string.Equals(_cities[i].Flow.Region, region, StringComparison.OrdinalIgnoreCase))
            {
                pts[count] = _cities[i].Unit;
                weights[count] = Math.Max(1.0, _cities[i].DayUsd);
                count++;
            }
        }
        if (count > 0 && RevenueGlobeMath.Centroid(pts[..count], weights[..count]) is { } centroid)
        {
            FlyToUnit(centroid, zoom: 1.15, instant);
        }
    }

    public void ReleaseSelection()
    {
        _camera.AnimateTo(new ShowpieceOrbitPose { Zoom = 1.0 }, ShowpieceSprings.ZoomClear);
        _camera.PitchRest = _homeTilt;
    }

    private void FlyToUnit(GlobeVec3 unit, double zoom, bool instant)
    {
        var (lat, lon) = RevenueGlobeMath.ToLatLon(unit);
        double yaw = _camera.Yaw;
        double targetLon = yaw + ShowpieceProjection.WrapAngle(lon - yaw);
        _camera.IsDriftEnabled = false;
        _camera.PitchRest = null;
        if (instant || MotionLevel != ArcMotionLevel.Full)
        {
            _camera.JumpTo(new ShowpieceOrbitPose { Yaw = targetLon, Pitch = lat, Zoom = zoom });
            return;
        }
        _camera.FlyAlong(new RevenueGlobeFlightPath(yaw, _camera.Pitch, _camera.Zoom, targetLon, lat, zoom), ShowpieceSprings.GlobeFly);
    }

    public void LaunchPulseForCity(string cityName, double amount = 320.0)
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            if (string.Equals(_cities[i].Flow.City, cityName, StringComparison.OrdinalIgnoreCase))
            {
                _cities[i].LiveBonusUsd += amount;
                SpawnArc(i, amount);
                return;
            }
        }
    }

    public void SpawnArc(int cityIndex, double amount)
    {
        if ((uint)cityIndex >= (uint)_cities.Count || _cities[cityIndex].IsHq) return;
        if (_arcCount == MaxArcs)
        {
            LandArc(ref _arcs[0]);
            Array.Copy(_arcs, 1, _arcs, 0, _arcCount - 1);
            _arcCount--;
        }
        _arcs[_arcCount++] = new FlightArc
        {
            CityIndex = cityIndex,
            Age = 0,
            Duration = _cities[cityIndex].FlightDuration,
            Weight = RevenueGlobeMath.ArcWeight(amount),
            Landed = false,
        };
        var c = _cities[cityIndex];
        AddRing(c.Unit, c.TangentU, c.TangentV, RevenueGlobeMath.LaunchRingDuration, RevenueGlobeMath.LaunchRingRadius, arrival: false);
    }

    private void AddRing(GlobeVec3 center, GlobeVec3 u, GlobeVec3 v, double duration, double angle, bool arrival)
    {
        if (_ringCount == MaxRings)
        {
            Array.Copy(_rings, 1, _rings, 0, _ringCount - 1);
            _ringCount--;
        }
        _rings[_ringCount++] = new SurfaceRing { Center = center, U = u, V = v, Duration = duration, Angle = angle, Arrival = arrival };
    }

    private void LandArc(ref FlightArc arc)
    {
        if (arc.Landed) return;
        arc.Landed = true;
        AddRing(_hqUnit, _hqU, _hqV,
            IsReplaying ? RevenueGlobeMath.ReplayArrivalRingDuration : RevenueGlobeMath.ArrivalRingDuration,
            RevenueGlobeMath.ArrivalRingRadius, arrival: true);
    }

    public void Impulse(double yawDegPerSec, double pitchDegPerSec = 0)
    {
        _camera.Impulse(ShowpieceProjection.Radians(yawDegPerSec), ShowpieceProjection.Radians(pitchDegPerSec));
    }

    public bool Tick(double dt, bool spawnStream)
    {
        bool moving = _camera.Advance(dt);

        if (spawnStream && MotionLevel == ArcMotionLevel.Full && _cities.Count > 1)
        {
            _spawnAccum += dt;
            double interval = IsReplaying ? 0.14 : 0.45;
            while (_spawnAccum >= interval)
            {
                _spawnAccum -= interval;
                for (int tries = 0; tries < _cities.Count; tries++)
                {
                    int idx = _nextSpawnCursor++ % _cities.Count;
                    var c = _cities[idx];
                    if (c.IsHq) continue;
                    if (ActiveRegion != "All" && !string.Equals(c.Flow.Region, ActiveRegion, StringComparison.OrdinalIgnoreCase)) continue;
                    double amt = 45 + (idx * 73 % 380);
                    SpawnArc(idx, amt);
                    break;
                }
            }
        }

        int write = 0;
        for (int i = 0; i < _arcCount; i++)
        {
            ref var arc = ref _arcs[i];
            arc.Age += dt;
            if (!arc.Landed && arc.Age >= arc.Duration) LandArc(ref arc);
            RevenueGlobeMath.ArcSpan(arc.Age, arc.Duration, out double tail, out double head, out _, out bool flying);
            if (flying || head - tail > 2.0) _arcs[write++] = arc;
        }
        _arcCount = write;

        write = 0;
        for (int i = 0; i < _ringCount; i++)
        {
            ref var r = ref _rings[i];
            r.Age += dt;
            if (r.Age < r.Duration) _rings[write++] = r;
        }
        _ringCount = write;

        return moving || _arcCount > 0 || _ringCount > 0 || spawnStream;
    }

    // ---- Drag & Hit-testing ----

    private ShowpieceSphereView CurrentView(Rect bounds)
    {
        double baseR = RevenueGlobeMath.RadiusFactor * Math.Min(bounds.Width, bounds.Height);
        var center = new ShowpiecePoint(bounds.Left + bounds.Width * 0.5, bounds.Top + bounds.Height * 0.5);
        return _camera.GetSphereView(center, baseR);
    }

    private void UpdateDragScale()
    {
        double r = Math.Max(1.0, RevenueGlobeMath.RadiusFactor * Math.Min(_lastBounds.Width, _lastBounds.Height) * _camera.Zoom);
        _camera.YawPerPixel = -1.0 / r;
        _camera.PitchPerPixel = 1.0 / r;
    }

    public void BeginDrag(Point p)
    {
        _dragging = true;
        _lastPointer = p;
        _velX = 0;
        _velY = 0;
        _lastMoveUtc = DateTime.UtcNow;
        UpdateDragScale();
        _camera.BeginDrag();
    }

    public void DragTo(Point p)
    {
        if (!_dragging) return;
        double dx = p.X - _lastPointer.X;
        double dy = p.Y - _lastPointer.Y;
        var now = DateTime.UtcNow;
        double dt = Math.Max(0.004, (now - _lastMoveUtc).TotalSeconds);
        _lastMoveUtc = now;
        _lastPointer = p;
        _velX = _velX * 0.4 + (dx / dt) * 0.6;
        _velY = _velY * 0.4 + (dy / dt) * 0.6;
        UpdateDragScale();
        _camera.DragBy(new ShowpieceVector(dx, dy));
    }

    public void EndDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        UpdateDragScale();
        _camera.EndDrag(new ShowpieceVector(_velX, _velY));
    }

    public string? HitTestCity(Point localPos)
    {
        if (_lastBounds.Width <= 1 || _cities.Count == 0) return null;
        var view = CurrentView(_lastBounds);
        double scale = view.Radius / RevenueGlobeMath.ReferenceRadius;
        string? best = null;
        double bestDist = double.MaxValue;
        for (int i = 0; i < _cities.Count; i++)
        {
            double depth = view.Project(_cities[i].Unit.ToShowpieceVec3(), out var sp);
            if (depth <= 0) continue;
            double rev = _cities[i].DayUsd * _progress + _cities[i].LiveBonusUsd;
            double rad = RevenueGlobeMath.CityDotRadius(rev, _maxCityUsd) * scale;
            double d = ShowpieceHelpers.Hypot(sp.X - localPos.X, sp.Y - localPos.Y);
            if (d < RevenueGlobeMath.HitSlop + rad && d < bestDist)
            {
                bestDist = d;
                best = _cities[i].Flow.City;
            }
        }
        HoveredCity = best;
        return best;
    }

    public void ClearHover() => HoveredCity = null;

    // ---- Painting ----

    public void Paint(DrawingContext dc, TextEngine? textEngine, Rect bounds, ArcDesignTokens tokens)
    {
        _lastBounds = bounds;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        var view = CurrentView(bounds);
        double r = view.Radius;
        double scale = r / RevenueGlobeMath.ReferenceRadius;
        var center = view.Center.ToPoint();

        _text.BeginFrame();

        // 1-3. Globe disc + 14,850 Natural Earth Fibonacci dots (FillCircles -> Metal CircleRun / FillRects) + city dots.
        // When camera is stationary (e.g. live arcs or hover without drift), replay the retained DisplayList in O(1)!
        // Precompute float orthographic basis ONCE per frame (shared across base, arcs, rings!)
        var (sinLonF, cosLonF) = MathF.SinCos((float)view.CenterLongitude);
        var (sinLatF, cosLatF) = MathF.SinCos((float)view.CenterLatitude);
        var basis = new SphereBasis(cosLonF, sinLonF, cosLatF, sinLatF, (float)view.Center.X, (float)view.Center.Y, (float)r);

        bool cameraMoving = _dragging || _camera.IsMoving;
        int progBucket = (int)Math.Round(_progress * 48.0);
        if (!cameraMoving
            && _baseCache is not null
            && _baseCacheLon == _camera.Yaw && _baseCacheLat == _camera.Pitch && _baseCacheZoom == _camera.Zoom
            && _baseCacheW == bounds.Width && _baseCacheH == bounds.Height
            && _baseCacheProgBucket == progBucket
            && _baseCacheDataVer == _dataVersion
            && string.Equals(_baseCacheRegion, ActiveRegion, StringComparison.Ordinal)
            && _baseCacheFg == tokens.Foreground && _baseCacheBorder == tokens.Border)
        {
            dc.DrawDisplayList(_baseCache);
        }
        else if (!cameraMoving)
        {
            var baseDc = _text.BeginRetained(16384);
            RecordGlobeBase(baseDc, in view, in basis, r, scale, center, tokens);
            _baseCache = _text.EndRetained();
            _baseCacheLon = _camera.Yaw;
            _baseCacheLat = _camera.Pitch;
            _baseCacheZoom = _camera.Zoom;
            _baseCacheW = bounds.Width;
            _baseCacheH = bounds.Height;
            _baseCacheProgBucket = progBucket;
            _baseCacheDataVer = _dataVersion;
            _baseCacheRegion = ActiveRegion;
            _baseCacheFg = tokens.Foreground;
            _baseCacheBorder = tokens.Border;
            dc.DrawDisplayList(_baseCache);
        }
        else
        {
            _baseCache = null;
            RecordGlobeBase(dc, in view, in basis, r, scale, center, tokens);
        }

        // 4. Still arcs under Reduced/Off motion (top 6 cities)
        if (MotionLevel != ArcMotionLevel.Full)
        {
            const double last = RevenueGlobeMath.ArcPoints - 1;
            int drawn = 0;
            for (int i = 0; i < _cities.Count && drawn < 6; i++)
            {
                var c = _cities[i];
                if (c.IsHq) continue;
                if (ActiveRegion != "All" && !string.Equals(c.Flow.Region, ActiveRegion, StringComparison.OrdinalIgnoreCase)) continue;
                DrawPolyline(dc, in basis, c.LiftedArc, 0, last, tokens.Accent, RevenueGlobeMath.StillArcAlpha, (float)RevenueGlobeMath.StillArcWidth, ground: false, out _);
                drawn++;
            }
        }

        // 5. Flying payment arcs (ground shadow first, then 4-tier lifted arc + flying head)
        for (int a = 0; a < _arcCount; a++)
        {
            ref readonly var arc = ref _arcs[a];
            var c = _cities[arc.CityIndex];
            RevenueGlobeMath.ArcSpan(arc.Age, arc.Duration, out double tail, out double head, out double fade, out bool flying);
            double dim = CityDim(c.Flow.Region);
            float width = (float)(1.0 + arc.Weight);

            DrawPolyline(dc, in basis, c.GroundArc, tail, head, tokens.Foreground, (0.04 + 0.06 * arc.Weight) * fade * dim, 1f, ground: true, out _);
            double headDepth = DrawPolyline(dc, in basis, c.LiftedArc, tail, head, tokens.Accent, RevenueGlobeMath.ArcAlpha * fade * dim, width, ground: false, out var headPt);
            if (flying)
            {
                int tier = RevenueGlobeMath.ArcTier(headDepth);
                float headR = (float)(2.0 + 0.9 * arc.Weight);
                dc.FillCircle(headPt, headR, ArcColor.WithOpacity(tokens.Accent, RevenueGlobeMath.ArcAlpha * tier * 0.25 * dim));
            }
        }

        // 6. Geodesic launch & HQ arrival rings
        for (int k = 0; k < _ringCount; k++)
        {
            ref readonly var ring = ref _rings[k];
            if (view.Project(ring.Center.ToShowpieceVec3(), out _) <= 0) continue;
            double t = ring.Age / ring.Duration;
            double angle = ring.Angle * RevenueGlobeMath.EaseOutExpo(t);
            if (angle <= 1e-5) continue;
            double alpha = (ring.Arrival ? 0.84 : 0.45) * RevenueGlobeMath.RingFade(t);
            if (alpha <= 0.01) continue;

            var (sin, cos) = MathF.SinCos((float)angle);
            float rcx = (float)ring.Center.X * cos, rcy = (float)ring.Center.Y * cos, rcz = (float)ring.Center.Z * cos;
            float ux = (float)ring.U.X * sin, uy = (float)ring.U.Y * sin, uz = (float)ring.U.Z * sin;
            float vx = (float)ring.V.X * sin, vy = (float)ring.V.Y * sin, vz = (float)ring.V.Z * sin;
            for (int j = 0; j <= RingSegments; j++)
            {
                float sc = (float)s_ringCos[j];
                float ss = (float)s_ringSin[j];
                float px = rcx + ux * sc + vx * ss;
                float py = rcy + uy * sc + vy * ss;
                float pz = rcz + uz * sc + vz * ss;
                float av = px * basis.CosLon + py * basis.SinLon;
                float bv = -px * basis.SinLon + py * basis.CosLon;
                float up = pz * basis.CosLat - av * basis.SinLat;
                _ringPts[j] = new Point(basis.Cx + basis.R * bv, basis.Cy - basis.R * up);
            }
            var ringColor = ArcColor.WithOpacity(ring.Arrival ? tokens.Accent : tokens.Foreground, alpha);
            dc.DrawPolyline(_ringPts.AsSpan(0, RingSegments + 1), ringColor, ring.Arrival ? ShowpieceCanvasText.StrokeRound14 : ShowpieceCanvasText.StrokeRound1);
        }

        // 7. HQ pin + haloed label
        double hqDepth = view.Project(_hqUnit.ToShowpieceVec3(), out var hqPt);
        if (hqDepth > 0)
        {
            double alpha = RevenueGlobeMath.HqAlpha(hqDepth);
            dc.FillCircle(hqPt.ToPoint(), 5.2f, ArcColor.WithOpacity(tokens.Background, alpha));
            dc.FillCircle(hqPt.ToPoint(), 3.6f, ArcColor.WithOpacity(tokens.Accent, alpha));
            DrawHaloLabel(dc, textEngine, _hqName, new Point((float)hqPt.X + 10f, (float)hqPt.Y - 6f), tokens.TextSecondary, tokens.Background, alpha);
        }

        // 8. Region top-3 labels + selected / hovered city rings & tooltip card (zero per-frame LINQ)
        if (ActiveRegion != "All" && _top3ByRegion.TryGetValue(ActiveRegion, out var top3))
        {
            for (int tIdx = 0; tIdx < top3.Length; tIdx++)
            {
                var c = _cities[top3[tIdx]];
                double d = view.Project(c.Unit.ToShowpieceVec3(), out var p);
                if (d <= 0) continue;
                _text.StrokeCirclePooled(dc, p.ToPoint(), (float)RevenueGlobeMath.CityRingRadius,
                    ArcColor.WithOpacity(tokens.Foreground, RevenueGlobeMath.CityRingAlpha(d)), ShowpieceCanvasText.Stroke125);
                DrawHaloLabel(dc, textEngine, c.Flow.City, new Point((float)p.X + 11f, (float)p.Y - 6f),
                    tokens.Foreground, tokens.Background, Math.Clamp(d * 1.2, 0, 1));
            }
        }

        string? ringCity = SelectedCity ?? HoveredCity ?? ListHoveredCity;
        if (!string.IsNullOrEmpty(ringCity))
        {
            int cityIdx = FindCityIndex(ringCity);
            if (cityIdx >= 0)
            {
                var city = _cities[cityIdx];
                double d = view.Project(city.Unit.ToShowpieceVec3(), out var p);
                if (d > 0)
                {
                    _text.StrokeCirclePooled(dc, p.ToPoint(), (float)RevenueGlobeMath.CityRingRadius,
                        ArcColor.WithOpacity(tokens.Foreground, RevenueGlobeMath.CityRingAlpha(d)), ShowpieceCanvasText.Stroke125);
                    if (HoveredCity is not null && string.Equals(HoveredCity, city.Flow.City, StringComparison.OrdinalIgnoreCase))
                    {
                        double rev = city.DayUsd * _progress + city.LiveBonusUsd;
                        int revBucket = (int)Math.Round(rev / 100.0);
                        if (!string.Equals(_tipCity, city.Flow.City, StringComparison.Ordinal) || _tipRevBucket != revBucket)
                        {
                            _tipCity = city.Flow.City;
                            _tipRevBucket = revBucket;
                            _tipSub = $"{ShowpieceFormat.CompactCurrency(rev)} today · {city.Flow.Region}";
                            _tipBadge = $"{city.Flow.SharePct:0.0}%";
                        }
                        _text.DrawTooltipCard(dc, textEngine, bounds, p.ToPoint(),
                            city.Flow.City, _tipSub, tokens.Accent, tokens, _tipBadge);
                    }
                }
            }
        }
    }

    private double CityDim(string region) =>
        ActiveRegion == "All" || string.Equals(region, ActiveRegion, StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.2;

    private readonly record struct SphereBasis(float CosLon, float SinLon, float CosLat, float SinLat, float Cx, float Cy, float R);

    private double DrawPolyline(
        DrawingContext dc,
        in SphereBasis basis,
        float[] points,
        double tail,
        double head,
        Color color,
        double alpha,
        float width,
        bool ground,
        out Point headPoint)
    {
        headPoint = default;
        if (points.Length == 0 || head - tail <= 1e-6 || alpha <= 0.002) return 0;

        int first = (int)Math.Floor(tail);
        int lastIndex = (int)Math.Ceiling(head);
        int count = 0;
        int runTier = -1;
        double headDepth = 0;

        float cosLon = basis.CosLon;
        float sinLon = basis.SinLon;
        float cosLat = basis.CosLat;
        float sinLat = basis.SinLat;
        float cx = basis.Cx;
        float cy = basis.Cy;
        float fr = basis.R;

        for (int k = first; k <= lastIndex; k++)
        {
            double t = k == first ? tail : k == lastIndex ? head : k;
            int i0 = Math.Min((int)Math.Floor(t), RevenueGlobeMath.ArcPoints - 1);
            int i1 = Math.Min(i0 + 1, RevenueGlobeMath.ArcPoints - 1);
            float f = (float)(t - i0);
            int o0 = i0 * 3, o1 = i1 * 3;
            float x = points[o0] + (points[o1] - points[o0]) * f;
            float y = points[o0 + 1] + (points[o1 + 1] - points[o0 + 1]) * f;
            float z = points[o0 + 2] + (points[o1 + 2] - points[o0 + 2]) * f;

            float a = x * cosLon + y * sinLon;
            float b = -x * sinLon + y * cosLon;
            float up = z * cosLat - a * sinLat;
            float depth = z * sinLat + a * cosLat;
            var pt = new Point(cx + fr * b, cy - fr * up);
            headDepth = depth;
            headPoint = pt;
            int tier = ground ? (depth > 0f ? 4 : 0) : RevenueGlobeMath.ArcTier(depth);
            if (tier != runTier)
            {
                if (count > 0 && runTier > 0)
                {
                    _run[count++] = pt;
                    StrokeRun(dc, count, color, alpha * runTier * 0.25, width);
                }
                count = 0;
                runTier = tier;
            }
            _run[count++] = pt;
        }
        if (count > 0 && runTier > 0)
        {
            StrokeRun(dc, count, color, alpha * runTier * 0.25, width);
        }
        return headDepth;
    }

    private void RecordGlobeBase(DrawingContext dc, in ShowpieceSphereView view, in SphereBasis basis, double r, double scale, Point center, ArcDesignTokens tokens)
    {
        // 1. Subtle globe disc + Ring outline (QuadShape.Ring with hollow-strip skipping)
        dc.FillCircle(center, (float)r, ArcColor.WithOpacity(tokens.Foreground, 0.03));
        _text.StrokeCirclePooled(dc, center, (float)r, tokens.Border, ShowpieceCanvasText.Stroke1);

        // 2. Natural Earth Fibonacci land dots (FillCircles -> Metal CircleRun / Software FillCircleBatch)
        //    & ocean squares (FillRects -> GPU FillSolidRectRun / Software SIMD FillRectBatch) — ZERO PathOps!
        Array.Clear(_landCounts);
        Array.Clear(_oceanCounts);

        Span<float> landRadii = stackalloc float[RevenueGlobeMath.Buckets];
        for (int b = 0; b < RevenueGlobeMath.Buckets; b++)
            landRadii[b] = (float)(RevenueGlobeMath.LandDotRadius(b) * scale);

        float cosLon = basis.CosLon;
        float sinLon = basis.SinLon;
        float cosLat = basis.CosLat;
        float sinLat = basis.SinLat;
        float cx = basis.Cx;
        float cy = basis.Cy;
        float fr = basis.R;

        var land = RevenueGlobeLand.Default;
        var landSpan = land.LandPoints.Span;
        for (int i = 0; i < landSpan.Length; i += 3)
        {
            float ux = landSpan[i], uy = landSpan[i + 1], uz = landSpan[i + 2];
            float a = ux * cosLon + uy * sinLon;
            float depth = uz * sinLat + a * cosLat;
            if (depth <= 0f) continue;

            int b = (int)(depth * 8.4f);
            if ((uint)b >= RevenueGlobeMath.Buckets) b = RevenueGlobeMath.Buckets - 1;

            float bv = -ux * sinLon + uy * cosLon;
            float up = uz * cosLat - a * sinLat;
            var arr = _landPts[b];
            int idx = _landCounts[b];
            if (idx == arr.Length)
            {
                Array.Resize(ref arr, arr.Length * 2);
                _landPts[b] = arr;
            }
            arr[idx] = new Point(cx + fr * bv, cy - fr * up);
            _landCounts[b] = idx + 1;
        }

        var oceanSpan = land.OceanPoints.Span;
        float sqSize = (float)(RevenueGlobeMath.OceanSquareSize * scale);
        float ox = cx - sqSize * 0.5f;
        float oy = cy - sqSize * 0.5f;
        for (int i = 0; i < oceanSpan.Length; i += 3)
        {
            float ux = oceanSpan[i], uy = oceanSpan[i + 1], uz = oceanSpan[i + 2];
            float a = ux * cosLon + uy * sinLon;
            float depth = uz * sinLat + a * cosLat;
            if (depth <= 0f) continue;

            int b = (int)(depth * 8.4f);
            if ((uint)b >= RevenueGlobeMath.Buckets) b = RevenueGlobeMath.Buckets - 1;

            float bv = -ux * sinLon + uy * cosLon;
            float up = uz * cosLat - a * sinLat;
            var arr = _oceanRects[b];
            int idx = _oceanCounts[b];
            if (idx == arr.Length)
            {
                Array.Resize(ref arr, arr.Length * 2);
                _oceanRects[b] = arr;
            }
            arr[idx] = new Rect(ox + fr * bv, oy - fr * up, sqSize, sqSize);
            _oceanCounts[b] = idx + 1;
        }

        for (int b = 0; b < RevenueGlobeMath.Buckets; b++)
        {
            int cnt = _oceanCounts[b];
            if (cnt > 0)
                dc.FillRects(_oceanRects[b].AsSpan(0, cnt), ArcColor.WithOpacity(tokens.Foreground, RevenueGlobeMath.OceanDotAlpha(b)));
        }
        for (int b = 0; b < RevenueGlobeMath.Buckets; b++)
        {
            int cnt = _landCounts[b];
            if (cnt > 0)
                dc.FillCircles(_landPts[b].AsSpan(0, cnt), landRadii[b], ArcColor.WithOpacity(tokens.Foreground, RevenueGlobeMath.LandDotAlpha(b)));
        }

        // 3. City dots batched in a single FillCircles(CircleInstance) command
        int cityCount = _cities.Count;
        if (_cityDots.Length < cityCount) _cityDots = new CircleInstance[cityCount];
        int emittedCities = 0;
        for (int i = 0; i < cityCount; i++)
        {
            var c = _cities[i];
            if (c.IsHq) continue;
            double depth = view.Project(c.Unit.ToShowpieceVec3(), out var pt);
            if (depth <= 0) continue;
            double dim = CityDim(c.Flow.Region);
            double rev = c.DayUsd * _progress + c.LiveBonusUsd;
            float rad = (float)(RevenueGlobeMath.CityDotRadius(rev, _maxCityUsd) * scale);
            _cityDots[emittedCities++] = new CircleInstance(pt.ToPoint(), rad, ArcColor.WithOpacity(tokens.Foreground, RevenueGlobeMath.CityDotAlpha(depth) * dim));
        }
        if (emittedCities > 0)
            dc.FillCircles(_cityDots.AsSpan(0, emittedCities));
    }

    private void StrokeRun(DrawingContext dc, int count, Color color, double alpha, float width)
    {
        if (count < 2 || alpha <= 0.003) return;
        dc.DrawPolyline(_run.AsSpan(0, count), ArcColor.WithOpacity(color, alpha), QuantizedArcStroke(width));
    }

    private void DrawHaloLabel(DrawingContext dc, TextEngine? engine, string text, Point origin, Color fg, Color bg, double alpha)
    {
        if (engine is null || alpha <= 0.02) return;
        var layout = _text.Get(engine, text, 11.5f, FontWeight.Medium);
        if (layout is null) return;
        var pill = new Rect(origin.X - 3f, origin.Y - 1f, layout.Width + 6f, layout.Height + 2f);
        dc.FillRoundRect(new RoundRect(pill, 4f), ArcColor.WithOpacity(bg, 0.78 * alpha));
        layout.PaintDirect(dc, origin, new Paint(ArcColor.WithOpacity(fg, alpha)));
    }
}
