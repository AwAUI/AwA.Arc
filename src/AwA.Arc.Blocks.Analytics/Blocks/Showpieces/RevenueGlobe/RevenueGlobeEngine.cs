using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Blocks;

/// <summary>
/// Retained <see cref="DrawingSurface"/> 3D orthographic globe renderer &amp; physics engine for
/// <see cref="RevenueGlobe"/>: Natural Earth 1:110m Fibonacci dot lattice, 3D great-circle Slerp
/// lifted payment arcs, launch &amp; arrival geodesic rings, drag-to-orbit with inertia, smooth
/// fly-to camera, and city hit-testing — with 0 per-frame DOM rebuilds.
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
        public double Theta;
        public double FlightDuration;
        public double DayUsd;
        public double HourUsd;
        public Point LastScreenPt;
        public float LastDepth;
        public bool Visible;
    }

    private struct FlightArc
    {
        public int CityIndex;
        public double Age;
        public double FlightDuration;
        public double Weight;
        public bool ArrivalEmitted;
    }

    private struct SurfaceRing
    {
        public GlobeVec3 Center;
        public GlobeVec3 U;
        public GlobeVec3 V;
        public double Age;
        public double Duration;
        public double MaxAngle;
        public bool IsHq;
    }

    private readonly PathBuilder _arcPath = new();
    private readonly PathBuilder _ringPath = new();
    private readonly ShowpieceCanvasText _text = new();
    private readonly List<CityCache> _cities = new();
    private readonly List<FlightArc> _flights = new(24);
    private readonly List<SurfaceRing> _rings = new(24);

    // Camera state (radians): yaw = longitude facing viewer, pitch = latitude facing viewer
    private double _camLonRad = -55.0 * Math.PI / 180.0;
    private double _camLatRad = 24.0 * Math.PI / 180.0;
    private double _velLon;
    private double _velLat;
    private double? _flyTargetLon;
    private double? _flyTargetLat;

    private bool _dragging;
    private Point _lastPointer;
    private double _spawnAccum;
    private int _nextSpawnCursor;
    private double _maxCityDayUsd = 1.0;

    private GlobeVec3 _hqUnit = GlobeVec3.FromLatLonDeg(37.7749, -122.4194);
    private GlobeVec3 _hqU;
    private GlobeVec3 _hqV;
    private Rect _lastBounds;

    public string? HoveredCity { get; private set; }
    public string? SelectedCity { get; set; }
    public bool IsDragging => _dragging;
    public double CameraLonDeg => _camLonRad * 180.0 / Math.PI;
    public double CameraLatDeg => _camLatRad * 180.0 / Math.PI;

    public bool HasActiveMotion =>
        _dragging
        || _flyTargetLon.HasValue
        || Math.Abs(_velLon) > 0.002
        || Math.Abs(_velLat) > 0.002
        || _flights.Count > 0
        || _rings.Count > 0;

    public RevenueGlobeEngine()
    {
        (_hqU, _hqV) = RevenueGlobeMath.Tangents(_hqUnit);
    }

    public void SetHeadquarters(double latDeg, double lonDeg)
    {
        _hqUnit = GlobeVec3.FromLatLonDeg(latDeg, lonDeg);
        (_hqU, _hqV) = RevenueGlobeMath.Tangents(_hqUnit);
    }

    public void SyncCities(ReadOnlySpan<(RevenueCityFlow City, double DayUsd, double HourUsd)> totals)
    {
        bool geometryDirty = _cities.Count != totals.Length;
        if (!geometryDirty)
        {
            for (int i = 0; i < totals.Length; i++)
            {
                var prev = _cities[i].Flow;
                var next = totals[i].City;
                if (!string.Equals(prev.City, next.City, StringComparison.Ordinal)
                    || Math.Abs(prev.LatDeg - next.LatDeg) > 1e-4
                    || Math.Abs(prev.LonDeg - next.LonDeg) > 1e-4)
                {
                    geometryDirty = true;
                    break;
                }
            }
        }

        double maxDay = 1.0;
        if (geometryDirty)
        {
            _cities.Clear();
            _flights.Clear();
            for (int i = 0; i < totals.Length; i++)
            {
                var flow = totals[i].City;
                var unit = GlobeVec3.FromLatLonDeg(flow.LatDeg, flow.LonDeg);
                var (u, v) = RevenueGlobeMath.Tangents(unit);
                var cache = new CityCache
                {
                    Flow = flow,
                    Unit = unit,
                    TangentU = u,
                    TangentV = v,
                    DayUsd = totals[i].DayUsd,
                    HourUsd = totals[i].HourUsd,
                };
                RevenueGlobeMath.BuildArc(unit, _hqUnit, cache.LiftedArc, out cache.Theta);
                cache.FlightDuration = RevenueGlobeMath.FlightDuration(cache.Theta);
                _cities.Add(cache);
                if (cache.DayUsd > maxDay) maxDay = cache.DayUsd;
            }
        }
        else
        {
            for (int i = 0; i < totals.Length; i++)
            {
                _cities[i].Flow = totals[i].City;
                _cities[i].DayUsd = totals[i].DayUsd;
                _cities[i].HourUsd = totals[i].HourUsd;
                if (totals[i].DayUsd > maxDay) maxDay = totals[i].DayUsd;
            }
        }

        _maxCityDayUsd = maxDay;
    }

    public void FlyToLatLon(double latDeg, double lonDeg, bool animate)
    {
        double targetLat = Math.Clamp(latDeg * Math.PI / 180.0, -1.1, 1.1);
        double targetLon = NormalizeAngle(lonDeg * Math.PI / 180.0);
        if (!animate)
        {
            _camLatRad = targetLat;
            _camLonRad = targetLon;
            _flyTargetLat = null;
            _flyTargetLon = null;
            _velLat = 0;
            _velLon = 0;
            return;
        }
        _flyTargetLat = targetLat;
        _flyTargetLon = targetLon;
        _velLat = 0;
        _velLon = 0;
    }

    public void FlyToActiveCentroid(bool animate)
    {
        if (_cities.Count == 0) return;
        Span<GlobeVec3> pts = stackalloc GlobeVec3[Math.Min(_cities.Count, 64)];
        Span<double> weights = stackalloc double[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            pts[i] = _cities[i].Unit;
            weights[i] = _cities[i].DayUsd;
        }
        if (RevenueGlobeMath.Centroid(pts, weights) is { } c)
        {
            var (latRad, lonRad) = RevenueGlobeMath.ToLatLon(c);
            FlyToLatLon(latRad * 180.0 / Math.PI, lonRad * 180.0 / Math.PI, animate);
        }
    }

    public void BeginDrag(Point p)
    {
        _dragging = true;
        _lastPointer = p;
        _flyTargetLon = null;
        _flyTargetLat = null;
        _velLon = 0;
        _velLat = 0;
    }

    public void MoveDrag(Point p)
    {
        if (!_dragging) return;
        float dx = p.X - _lastPointer.X;
        float dy = p.Y - _lastPointer.Y;
        _lastPointer = p;

        float r = MathF.Max(80f, MathF.Min(_lastBounds.Width, _lastBounds.Height) * (float)RevenueGlobeMath.RadiusFactor);
        double dLon = -(dx / r) * 1.15;
        double dLat = (dy / r) * 1.15;

        _camLonRad = NormalizeAngle(_camLonRad + dLon);
        _camLatRad = Math.Clamp(_camLatRad + dLat, -1.12, 1.12);
        _velLon = dLon * 45.0;
        _velLat = dLat * 45.0;
    }

    public void EndDrag()
    {
        _dragging = false;
    }

    public string? HitTestCity(Point localPoint)
    {
        double bestDistSq = double.MaxValue;
        string? best = null;
        double maxR = Math.Max(1.0, _maxCityDayUsd);
        float radius = MathF.Min(_lastBounds.Width, _lastBounds.Height) * (float)RevenueGlobeMath.RadiusFactor;
        double scale = radius > 1f ? radius / RevenueGlobeMath.ReferenceRadius : 1.0;

        for (int i = 0; i < _cities.Count; i++)
        {
            var c = _cities[i];
            if (!c.Visible) continue;
            double dx = localPoint.X - c.LastScreenPt.X;
            double dy = localPoint.Y - c.LastScreenPt.Y;
            double distSq = dx * dx + dy * dy;
            double hitR = RevenueGlobeMath.CityDotRadius(c.DayUsd, maxR) * scale + RevenueGlobeMath.HitSlop;
            if (distSq <= hitR * hitR && distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = c.Flow.City;
            }
        }
        return best;
    }

    public bool UpdateHover(Point localPoint)
    {
        string? hit = HitTestCity(localPoint);
        if (string.Equals(hit, HoveredCity, StringComparison.Ordinal))
        {
            return false;
        }
        HoveredCity = hit;
        return true;
    }

    public void LaunchSamplePayment(int cityIndex)
    {
        if ((uint)cityIndex >= (uint)_cities.Count) return;
        var city = _cities[cityIndex];
        if (_flights.Count >= 18) _flights.RemoveAt(0);
        _flights.Add(new FlightArc
        {
            CityIndex = cityIndex,
            Age = 0,
            FlightDuration = city.FlightDuration,
            Weight = RevenueGlobeMath.ArcWeight(city.HourUsd / 12.0),
            ArrivalEmitted = false,
        });

        if (_rings.Count >= 20) _rings.RemoveAt(0);
        _rings.Add(new SurfaceRing
        {
            Center = city.Unit,
            U = city.TangentU,
            V = city.TangentV,
            Age = 0,
            Duration = RevenueGlobeMath.LaunchRingDuration,
            MaxAngle = RevenueGlobeMath.LaunchRingRadius,
            IsHq = false,
        });
    }

    // ---- Component-facing adapters (data sync, pointer routing, per-city focus) ----

    private Point _pointerDownAt;
    private bool _pointerMoved;

    /// <summary>Syncs the visible cities with their revenue accumulated up to <paramref name="dayProgress"/> (0..1).</summary>
    public void SetData(IReadOnlyList<RevenueCityFlow> visible, double dayProgress)
    {
        double progress = Math.Clamp(dayProgress, 0.0, 1.0);
        var totals = new (RevenueCityFlow City, double DayUsd, double HourUsd)[visible.Count];
        for (int i = 0; i < totals.Length; i++)
        {
            var c = visible[i];
            totals[i] = (c, c.DayUsd * progress, c.DayUsd / 24.0);
        }
        SyncCities(totals);
    }

    public void PointerDown(Point p)
    {
        _pointerDownAt = p;
        _pointerMoved = false;
        BeginDrag(p);
    }

    /// <summary>Routes a move to drag rotation or hover hit-testing; returns true when a repaint is needed.</summary>
    public bool PointerMove(Point p)
    {
        if (_dragging)
        {
            float dx = p.X - _pointerDownAt.X, dy = p.Y - _pointerDownAt.Y;
            if (dx * dx + dy * dy > 16f) _pointerMoved = true;
            MoveDrag(p);
            return true;
        }
        return UpdateHover(p);
    }

    /// <summary>Ends a drag; returns the clicked city when the pointer did not travel (a tap), otherwise null.</summary>
    public string? PointerUp(Point p)
    {
        bool wasDragging = _dragging;
        EndDrag();
        return wasDragging && !_pointerMoved ? HitTestCity(p) : null;
    }

    public bool NeedsAnimation(bool playing) => playing || HasActiveMotion;

    public void FlyToCity(string cityName, bool instant)
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            var f = _cities[i].Flow;
            if (string.Equals(f.City, cityName, StringComparison.Ordinal))
            {
                FlyToLatLon(f.LatDeg, f.LonDeg, animate: !instant);
                return;
            }
        }
    }

    public void LaunchPulseForCity(string cityName)
    {
        for (int i = 0; i < _cities.Count; i++)
        {
            if (string.Equals(_cities[i].Flow.City, cityName, StringComparison.Ordinal))
            {
                LaunchSamplePayment(i);
                return;
            }
        }
    }

    public bool Step(double dt, bool playing, ArcMotionLevel motion)
    {
        dt = Math.Clamp(dt, 0.001, 0.05);
        bool moving = false;

        // 1. Camera fly-to or inertia or gentle playback rotation
        if (_flyTargetLon is { } tLon && _flyTargetLat is { } tLat)
        {
            double diffLon = NormalizeAngle(tLon - _camLonRad);
            double diffLat = tLat - _camLatRad;
            double k = 1.0 - Math.Exp(-7.5 * dt);
            _camLonRad = NormalizeAngle(_camLonRad + diffLon * k);
            _camLatRad += diffLat * k;
            if (Math.Abs(diffLon) < 0.003 && Math.Abs(diffLat) < 0.003)
            {
                _camLonRad = tLon;
                _camLatRad = tLat;
                _flyTargetLon = null;
                _flyTargetLat = null;
            }
            else
            {
                moving = true;
            }
        }
        else if (!_dragging)
        {
            if (Math.Abs(_velLon) > 0.002 || Math.Abs(_velLat) > 0.002)
            {
                _camLonRad = NormalizeAngle(_camLonRad + _velLon * dt);
                _camLatRad = Math.Clamp(_camLatRad + _velLat * dt, -1.12, 1.12);
                double decay = Math.Exp(-6.0 * dt);
                _velLon *= decay;
                _velLat *= decay;
                if (Math.Abs(_velLon) <= 0.002) _velLon = 0;
                if (Math.Abs(_velLat) <= 0.002) _velLat = 0;
                moving = _velLon != 0 || _velLat != 0;
            }
            else if (playing && motion == ArcMotionLevel.Full)
            {
                _camLonRad = NormalizeAngle(_camLonRad + 0.14 * dt);
                moving = true;
            }
        }

        // 2. Spawn live payment arcs while playing (under Full motion)
        if (playing && motion == ArcMotionLevel.Full && _cities.Count > 0)
        {
            _spawnAccum += dt;
            if (_spawnAccum >= 0.34)
            {
                _spawnAccum = 0;
                LaunchSamplePayment(_nextSpawnCursor % _cities.Count);
                _nextSpawnCursor++;
            }
            moving = true;
        }

        // 3. Advance flights & emit arrival rings at HQ
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            var f = _flights[i];
            f.Age += dt;
            if (!f.ArrivalEmitted && f.Age >= f.FlightDuration)
            {
                f.ArrivalEmitted = true;
                if (_rings.Count >= 20) _rings.RemoveAt(0);
                _rings.Add(new SurfaceRing
                {
                    Center = _hqUnit,
                    U = _hqU,
                    V = _hqV,
                    Age = 0,
                    Duration = playing ? RevenueGlobeMath.ReplayArrivalRingDuration : RevenueGlobeMath.ArrivalRingDuration,
                    MaxAngle = RevenueGlobeMath.ArrivalRingRadius,
                    IsHq = true,
                });
            }
            if (f.Age >= f.FlightDuration + RevenueGlobeMath.ArcHold + RevenueGlobeMath.ArcTail)
            {
                _flights.RemoveAt(i);
            }
            else
            {
                _flights[i] = f;
                moving = true;
            }
        }

        // 4. Advance launch/arrival rings
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.Age += dt;
            if (r.Age >= r.Duration)
            {
                _rings.RemoveAt(i);
            }
            else
            {
                _rings[i] = r;
                moving = true;
            }
        }

        return moving;
    }

    public void Paint(DrawingSurfacePaintContext ctx, RevenueGlobeLand land, ArcMotionLevel motion, bool playing)
    {
        var box = ctx.ContentBox;
        _lastBounds = box;
        if (box.Width <= 4f || box.Height <= 4f) return;

        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();

        float cx = box.Left + box.Width * 0.5f;
        float cy = box.Top + box.Height * 0.5f;
        float radius = MathF.Min(box.Width, box.Height) * (float)RevenueGlobeMath.RadiusFactor;
        if (radius <= 8f) return;
        float scale = radius / (float)RevenueGlobeMath.ReferenceRadius;

        // Precompute camera orthonormal basis (right, up, forward)
        float cosLon = (float)Math.Cos(_camLonRad);
        float sinLon = (float)Math.Sin(_camLonRad);
        float cosLat = (float)Math.Cos(_camLatRad);
        float sinLat = (float)Math.Sin(_camLatRad);

        // forward points from center to viewer at (_camLatRad, _camLonRad)
        float fx = cosLat * cosLon, fy = cosLat * sinLon, fz = sinLat;
        // right points east
        float rx = -sinLon, ry = cosLon;
        // up = forward x right (points north-projected)
        float ux = -sinLat * cosLon, uy = -sinLat * sinLon, uz = cosLat;

        // 1. Subtle atmospheric halo + globe sphere disc + rim (independent VectorPath via ToPath!)
        dc.FillCircle(new Point(cx, cy), radius + 10f * scale, ArcColor.WithOpacity(tokens.Accent, 0.045));
        dc.FillCircle(new Point(cx, cy), radius, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.62));
        dc.FillCircle(new Point(cx - radius * 0.16f, cy - radius * 0.16f), radius * 0.72f, ArcColor.WithOpacity(tokens.Surface, 0.34));
        _ringPath.Clear();
        _ringPath.AddCircle(new Point(cx, cy), radius);
        dc.StrokePath(_ringPath.ToPath(), ArcColor.WithOpacity(tokens.BorderStrong, 0.65), new Stroke(1.25f));

        // 2. Ocean Fibonacci lattice dots (8 depth buckets, front-side only)
        var ocean = land.OceanRaw;
        float sqSize = (float)RevenueGlobeMath.OceanSquareSize * scale;
        float halfSq = sqSize * 0.5f;
        for (int i = 0; i < ocean.Length; i += 3)
        {
            float px = ocean[i], py = ocean[i + 1], pz = ocean[i + 2];
            float depth = px * fx + py * fy + pz * fz;
            if (depth <= 0.02f) continue;

            float sx = cx + (px * rx + py * ry) * radius;
            float sy = cy - (px * ux + py * uy + pz * uz) * radius;
            int bucket = RevenueGlobeMath.Bucket(depth);
            double alpha = RevenueGlobeMath.OceanDotAlpha(bucket);
            dc.FillRect(new Rect(sx - halfSq, sy - halfSq, sqSize, sqSize), ArcColor.WithOpacity(tokens.BorderStrong, alpha));
        }

        // 3. Natural Earth 1:110m Land Fibonacci lattice dots (8 depth buckets, front-side only)
        var landPts = land.LandRaw;
        for (int i = 0; i < landPts.Length; i += 3)
        {
            float px = landPts[i], py = landPts[i + 1], pz = landPts[i + 2];
            float depth = px * fx + py * fy + pz * fz;
            if (depth <= 0.01f) continue;

            float sx = cx + (px * rx + py * ry) * radius;
            float sy = cy - (px * ux + py * uy + pz * uz) * radius;
            int bucket = RevenueGlobeMath.Bucket(depth);
            float dotR = (float)RevenueGlobeMath.LandDotRadius(bucket) * scale;
            double alpha = RevenueGlobeMath.LandDotAlpha(bucket);
            dc.FillCircle(new Point(sx, sy), dotR, ArcColor.WithOpacity(tokens.Foreground, alpha));
        }

        // 4. Geodesic launch & arrival rings
        for (int i = 0; i < _rings.Count; i++)
        {
            var ring = _rings[i];
            double t = Math.Clamp(ring.Age / ring.Duration, 0, 1);
            double ang = ring.MaxAngle * RevenueGlobeMath.EaseOutExpo(t);
            double fade = RevenueGlobeMath.RingFade(t);
            if (fade <= 0.01) continue;

            double cosA = Math.Cos(ang);
            double sinA = Math.Sin(ang);
            Color baseCol = ring.IsHq ? tokens.Success : tokens.Accent;

            _ringPath.Clear();
            bool started = false;
            const int segs = 24;
            for (int s = 0; s <= segs; s++)
            {
                double phi = (s / (double)segs) * Math.Tau;
                double cPhi = Math.Cos(phi), sPhi = Math.Sin(phi);
                float gx = (float)(ring.Center.X * cosA + (ring.U.X * cPhi + ring.V.X * sPhi) * sinA);
                float gy = (float)(ring.Center.Y * cosA + (ring.U.Y * cPhi + ring.V.Y * sPhi) * sinA);
                float gz = (float)(ring.Center.Z * cosA + (ring.U.Z * cPhi + ring.V.Z * sPhi) * sinA);
                float d = gx * fx + gy * fy + gz * fz;
                if (d < -0.05f) { started = false; continue; }

                var pt = new Point(cx + (gx * rx + gy * ry) * radius, cy - (gx * ux + gy * uy + gz * uz) * radius);
                if (!started) { _ringPath.MoveTo(pt); started = true; }
                else _ringPath.LineTo(pt);
            }
            if (started)
            {
                dc.StrokePath(_ringPath.ToPath(), ArcColor.WithOpacity(baseCol, fade * 0.85), new Stroke(1.35f * scale, StrokeCap.Round));
            }
        }

        // 5. Payment arcs: still arcs when idle/reduced motion, animated flight arcs when active
        Color arcBase = tokens.Series1;
        Color pulseCol = tokens.Accent;
        if (_flights.Count > 0 && motion == ArcMotionLevel.Full)
        {
            // Subtle ambient guide arcs + active glowing flights
            for (int i = 0; i < _cities.Count; i++)
            {
                bool isFocus = string.Equals(_cities[i].Flow.City, SelectedCity, StringComparison.Ordinal)
                    || string.Equals(_cities[i].Flow.City, HoveredCity, StringComparison.Ordinal);
                DrawGreatCircleArc(dc, _cities[i].LiftedArc, 0.0, 1.0, cx, cy, radius,
                    fx, fy, fz, rx, ry, ux, uy, uz,
                    arcBase, isFocus ? 0.45 : 0.16, isFocus ? 1.8f : 1.0f);
            }

            for (int i = 0; i < _flights.Count; i++)
            {
                var f = _flights[i];
                if ((uint)f.CityIndex >= (uint)_cities.Count) continue;
                var city = _cities[f.CityIndex];

                double headT = RevenueGlobeMath.EaseInOut(Math.Clamp(f.Age / f.FlightDuration, 0, 1));
                double tailStart = f.FlightDuration + RevenueGlobeMath.ArcHold;
                double tailT = f.Age <= tailStart
                    ? 0.0
                    : RevenueGlobeMath.EaseInOut(Math.Clamp((f.Age - tailStart) / RevenueGlobeMath.ArcTail, 0, 1));

                float width = (float)((1.0 + f.Weight) * scale);
                DrawGreatCircleArc(dc, city.LiftedArc, tailT, headT, cx, cy, radius,
                    fx, fy, fz, rx, ry, ux, uy, uz,
                    pulseCol, RevenueGlobeMath.ArcAlpha, width);

                // Glowing head bead
                if (headT < 0.995)
                {
                    int idx = Math.Clamp((int)(headT * (RevenueGlobeMath.ArcPoints - 1)), 0, RevenueGlobeMath.ArcPoints - 1) * 3;
                    float hx = city.LiftedArc[idx], hy = city.LiftedArc[idx + 1], hz = city.LiftedArc[idx + 2];
                    float hd = hx * fx + hy * fy + hz * fz;
                    double tierMul = RevenueGlobeMath.ArcTier(hd) * 0.25;
                    var headPt = new Point(cx + (hx * rx + hy * ry) * radius, cy - (hx * ux + hy * uy + hz * uz) * radius);
                    float headR = (float)((2.0 + 0.9 * f.Weight) * scale);
                    dc.FillCircle(headPt, headR, ArcColor.WithOpacity(pulseCol, RevenueGlobeMath.ArcAlpha * tierMul));
                }
            }
        }
        else
        {
            // Still arcs (reduced/off motion or paused at rest)
            for (int i = 0; i < _cities.Count; i++)
            {
                var c = _cities[i];
                bool isFocus = string.Equals(c.Flow.City, SelectedCity, StringComparison.Ordinal)
                    || string.Equals(c.Flow.City, HoveredCity, StringComparison.Ordinal);
                double w = RevenueGlobeMath.ArcWeight(c.HourUsd / 12.0);
                double alpha = isFocus ? RevenueGlobeMath.ArcAlpha : RevenueGlobeMath.StillArcAlpha;
                float strokeW = (float)((isFocus ? RevenueGlobeMath.StillArcWidth + 0.6 : 1.0 + w) * scale);
                DrawGreatCircleArc(dc, c.LiftedArc, 0.0, 1.0, cx, cy, radius,
                    fx, fy, fz, rx, ry, ux, uy, uz,
                    isFocus ? pulseCol : arcBase, alpha, strokeW);
            }
        }

        // 6. City nodes + hover/selection ring
        double maxDay = Math.Max(1.0, _maxCityDayUsd);
        for (int i = 0; i < _cities.Count; i++)
        {
            var c = _cities[i];
            float px = (float)c.Unit.X, py = (float)c.Unit.Y, pz = (float)c.Unit.Z;
            float depth = px * fx + py * fy + pz * fz;
            c.LastDepth = depth;
            c.Visible = depth > 0.02f;
            var pt = new Point(cx + (px * rx + py * ry) * radius, cy - (px * ux + py * uy + pz * uz) * radius);
            c.LastScreenPt = pt;
            if (!c.Visible) continue;

            float dotR = (float)RevenueGlobeMath.CityDotRadius(c.DayUsd, maxDay) * scale;
            double alpha = RevenueGlobeMath.CityDotAlpha(depth);
            bool isSelected = string.Equals(c.Flow.City, SelectedCity, StringComparison.Ordinal);
            bool isHovered = string.Equals(c.Flow.City, HoveredCity, StringComparison.Ordinal);

            dc.FillCircle(pt, dotR, ArcColor.WithOpacity(isSelected || isHovered ? pulseCol : arcBase, Math.Min(1.0, alpha + (isSelected ? 0.28 : 0.0))));

            if (isSelected || isHovered)
            {
                float ringR = (float)RevenueGlobeMath.CityRingRadius * scale;
                double ringA = RevenueGlobeMath.CityRingAlpha(depth);
                _ringPath.Clear();
                _ringPath.AddCircle(pt, ringR);
                dc.StrokePath(_ringPath.ToPath(), ArcColor.WithOpacity(pulseCol, ringA), new Stroke(1.6f * scale));
            }
        }

        // 7. HQ beacon (San Francisco) + crisp pill label
        float hqx = (float)_hqUnit.X, hqy = (float)_hqUnit.Y, hqz = (float)_hqUnit.Z;
        float hqDepth = hqx * fx + hqy * fy + hqz * fz;
        if (hqDepth > -0.15f)
        {
            var hqPt = new Point(cx + (hqx * rx + hqy * ry) * radius, cy - (hqx * ux + hqy * uy + hqz * uz) * radius);
            double hqA = RevenueGlobeMath.HqAlpha(Math.Max(0, hqDepth));
            dc.FillCircle(hqPt, 9.5f * scale, ArcColor.WithOpacity(tokens.Success, hqA * 0.24));
            _ringPath.Clear();
            _ringPath.AddCircle(hqPt, 6.8f * scale);
            dc.StrokePath(_ringPath.ToPath(), ArcColor.WithOpacity(tokens.Success, hqA * 0.65), new Stroke(1.1f * scale));
            dc.FillCircle(hqPt, 3.8f * scale, ArcColor.WithOpacity(tokens.Success, hqA));
            if (hqDepth > 0.15f)
            {
                _text.Draw(dc, te, "SF HQ", new Point(hqPt.X + 8f * scale, hqPt.Y - 1f), ArcColor.WithOpacity(tokens.Success, hqA), 9.5f, AwAUI.Graphics.Text.FontWeight.SemiBold, alignY: 0.5f);
            }
        }

        // 8. Floating tooltip for hovered or selected city
        string? tipCityName = HoveredCity ?? SelectedCity;
        if (!string.IsNullOrEmpty(tipCityName))
        {
            for (int i = 0; i < _cities.Count; i++)
            {
                var c = _cities[i];
                if (!c.Visible || !string.Equals(c.Flow.City, tipCityName, StringComparison.Ordinal)) continue;
                _text.DrawTooltipCard(
                    dc,
                    te,
                    box,
                    c.LastScreenPt,
                    c.Flow.City,
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} · {1} today", c.Flow.Region, BlockParts.FormatCurrency(c.DayUsd)),
                    pulseCol,
                    tokens,
                    HoveredCity is not null ? "Live" : "Focus");
                break;
            }
        }
    }

    private void DrawGreatCircleArc(
        DrawingContext dc, float[] lifted, double startT, double endT,
        float cx, float cy, float radius,
        float fx, float fy, float fz, float rx, float ry, float ux, float uy, float uz,
        Color color, double baseAlpha, float strokeWidth)
    {
        if (endT - startT <= 0.005) return;
        int n = RevenueGlobeMath.ArcPoints;
        int i0 = Math.Clamp((int)(startT * (n - 1)), 0, n - 1);
        int i1 = Math.Clamp((int)Math.Ceiling(endT * (n - 1)), i0 + 1, n - 1);

        _arcPath.Clear();
        int midIdx = ((i0 + i1) >> 1) * 3;
        float midDepth = lifted[midIdx] * fx + lifted[midIdx + 1] * fy + lifted[midIdx + 2] * fz;
        double tierMul = RevenueGlobeMath.ArcTier(midDepth) * 0.25;

        for (int i = i0; i <= i1; i++)
        {
            int o = i * 3;
            float ax = lifted[o], ay = lifted[o + 1], az = lifted[o + 2];
            var pt = new Point(cx + (ax * rx + ay * ry) * radius, cy - (ax * ux + ay * uy + az * uz) * radius);
            if (i == i0) _arcPath.MoveTo(pt);
            else _arcPath.LineTo(pt);
        }

        dc.StrokePath(_arcPath.ToPath(), ArcColor.WithOpacity(color, baseAlpha * tierMul), new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
    }

    private static double NormalizeAngle(double rad)
    {
        rad %= Math.Tau;
        if (rad > Math.PI) rad -= Math.Tau;
        else if (rad < -Math.PI) rad += Math.Tau;
        return rad;
    }
}
