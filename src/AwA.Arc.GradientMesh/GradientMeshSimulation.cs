using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.GradientMesh;

/// <summary>
/// Real-time simulation and zero-allocation bitmap rasterizer for <see cref="GradientMesh"/>, matching
/// <c>TKCode.Arc.GradientMeshCanvas</c> 1:1: critically-damped position/spread/bloom springs, OKLab color chases,
/// per-point drag drift hold/release easing, seamless 20-second Lissajous drift, and aspect-matched offscreen bitmap.
/// </summary>
internal sealed class GradientMeshSimulation : IDisposable
{
    private const int BaseRenderLongSide = 256;
    private const double StiffOmega = 24.0;
    private const double SoftOmega = 11.5;
    private const double BloomOmega = 13.0;
    private const double ColorRate = 10.0;
    private const double DriftEaseRate = 3.2;
    private const double ReleaseDriftRate = 1.1;
    private const double HoldDriftRate = 12.0;
    private const double IdleDriftInterval = 1.0 / 30.0;

    private sealed class SimPoint
    {
        public string Id = string.Empty;
        public int OrbitIndex;
        public int ActiveIndex = -1;
        public bool Removing;
        public bool IsHeld;

        public double X;
        public double Y;
        public double Spread;
        public double VelX;
        public double VelY;
        public double VelSpread;
        public double TargetX;
        public double TargetY;
        public double TargetSpread;

        public double Bloom;
        public double VelBloom;
        public double TargetBloom;
        public double PointDrift = 1.0;

        public double ColorR;
        public double ColorG;
        public double ColorB;
        public double TargetR;
        public double TargetG;
        public double TargetB;
        public Color CurrentColor;
        public Color TargetColor;

        public double RenderedX;
        public double RenderedY;
        public double RenderedSpread;
    }

    private readonly List<SimPoint> _sim = new(16);
    private readonly List<SimPoint> _unmatchedScratch = new(16);
    private readonly List<SimPoint> _nextActiveScratch = new(16);
    private readonly List<SimPoint> _keptRemovingScratch = new(8);
    private GradientMeshRenderPoint[] _renderScratch = new GradientMeshRenderPoint[16];
    private int _renderCount;

    private Bitmap? _bitmap;
    private byte[] _rowScratch = [];
    private int _bufferWidth;
    private int _bufferHeight;
    private bool _dirtyPixels = true;

    private Color _currentBaseColor = GradientMeshDefaults.DefaultBaseColor;
    private Color _targetBaseColor = GradientMeshDefaults.DefaultBaseColor;
    private double _baseR;
    private double _baseG;
    private double _baseB;
    private double _targetBaseR;
    private double _targetBaseG;
    private double _targetBaseB;

    private double _currentGrain = GradientMeshDefaults.DefaultGrain;
    private double _targetGrain = GradientMeshDefaults.DefaultGrain;

    private double _phase;
    private double _driftWeight;
    private double _idleDriftAccum;
    private bool _wantsAnimated = true;
    private bool _isPaused;
    private double _speed = GradientMeshDefaults.DefaultSpeed;
    private int _nextOrbitSeed;
    private bool _initialized;

    public double Phase => _phase;
    public double DriftWeight => _driftWeight;
    public double CurrentGrain => _currentGrain;
    public Color CurrentBaseColor => _currentBaseColor;
    public int BufferWidth => _bufferWidth;
    public int BufferHeight => _bufferHeight;
    public int RenderPointCount => _renderCount;
    public ReadOnlySpan<GradientMeshRenderPoint> RenderPoints => _renderScratch.AsSpan(0, _renderCount);

    public void SetMotionState(bool isAnimated, bool isPaused, double speed, bool fullMotion)
    {
        _wantsAnimated = isAnimated;
        _isPaused = isPaused;
        _speed = double.IsFinite(speed) ? Math.Max(0.0, speed) : 0.0;
        if (!fullMotion)
        {
            SnapAll();
        }
    }

    public void SetPointHeld(int activeIndex, bool held)
    {
        for (int i = 0; i < _sim.Count; i++)
        {
            var sp = _sim[i];
            if (!sp.Removing && sp.ActiveIndex == activeIndex)
            {
                sp.IsHeld = held;
                break;
            }
        }
        _idleDriftAccum = 0.0;
    }

    public void SyncTargets(
        Color baseColor,
        double grain,
        IReadOnlyList<GradientMeshPoint> points,
        bool instant,
        bool morphBySlot,
        bool fullMotion)
    {
        bool snap = instant || !_initialized || !fullMotion;
        _targetBaseColor = baseColor;
        _targetBaseR = GradientMeshDefaults.ChannelByte(baseColor.R);
        _targetBaseG = GradientMeshDefaults.ChannelByte(baseColor.G);
        _targetBaseB = GradientMeshDefaults.ChannelByte(baseColor.B);
        _targetGrain = double.IsFinite(grain) ? Math.Clamp(grain, 0.0, 1.0) : 0.0;

        if (snap)
        {
            _currentBaseColor = baseColor;
            _baseR = _targetBaseR;
            _baseG = _targetBaseG;
            _baseB = _targetBaseB;
            _currentGrain = _targetGrain;
            _driftWeight = _wantsAnimated && !_isPaused && _speed > 0.0 && fullMotion ? 1.0 : 0.0;
        }

        var unmatched = _unmatchedScratch;
        unmatched.Clear();
        for (int i = 0; i < _sim.Count; i++)
        {
            if (!_sim[i].Removing) unmatched.Add(_sim[i]);
        }

        var nextActive = _nextActiveScratch;
        nextActive.Clear();
        for (int i = 0; i < points.Count; i++)
        {
            var pt = points[i];
            SimPoint? found = null;

            for (int j = 0; j < unmatched.Count; j++)
            {
                if (string.Equals(unmatched[j].Id, pt.Id, StringComparison.Ordinal))
                {
                    found = unmatched[j];
                    unmatched.RemoveAt(j);
                    break;
                }
            }

            if (found is null && morphBySlot && unmatched.Count > 0)
            {
                found = unmatched[0];
                unmatched.RemoveAt(0);
                found.Id = pt.Id;
            }

            double cx = GradientMeshPoint.ClampCoordinate(pt.X);
            double cy = GradientMeshPoint.ClampCoordinate(pt.Y);
            double spVal = GradientMeshPoint.ClampSpread(pt.Spread);
            double tr = GradientMeshDefaults.ChannelByte(pt.Color.R);
            double tg = GradientMeshDefaults.ChannelByte(pt.Color.G);
            double tb = GradientMeshDefaults.ChannelByte(pt.Color.B);

            if (found is not null)
            {
                found.ActiveIndex = i;
                found.Removing = false;
                found.TargetX = cx;
                found.TargetY = cy;
                found.TargetSpread = spVal;
                found.TargetBloom = 1.0;
                found.TargetColor = pt.Color;
                found.TargetR = tr;
                found.TargetG = tg;
                found.TargetB = tb;
                if (snap)
                {
                    found.X = cx;
                    found.Y = cy;
                    found.Spread = spVal;
                    found.VelX = 0;
                    found.VelY = 0;
                    found.VelSpread = 0;
                    found.Bloom = 1.0;
                    found.VelBloom = 0;
                    found.CurrentColor = pt.Color;
                    found.ColorR = tr;
                    found.ColorG = tg;
                    found.ColorB = tb;
                }
                nextActive.Add(found);
            }
            else
            {
                nextActive.Add(new SimPoint
                {
                    Id = pt.Id,
                    OrbitIndex = _nextOrbitSeed++,
                    ActiveIndex = i,
                    Removing = false,
                    X = cx,
                    Y = cy,
                    Spread = spVal,
                    TargetX = cx,
                    TargetY = cy,
                    TargetSpread = spVal,
                    Bloom = snap ? 1.0 : 0.0,
                    TargetBloom = 1.0,
                    PointDrift = 1.0,
                    CurrentColor = pt.Color,
                    TargetColor = pt.Color,
                    ColorR = tr,
                    ColorG = tg,
                    ColorB = tb,
                    TargetR = tr,
                    TargetG = tg,
                    TargetB = tb,
                });
            }
        }

        var keptRemoving = _keptRemovingScratch;
        keptRemoving.Clear();
        if (!snap)
        {
            for (int i = 0; i < _sim.Count; i++)
            {
                if (_sim[i].Removing && _sim[i].Bloom > 0.005) keptRemoving.Add(_sim[i]);
            }
            for (int i = 0; i < unmatched.Count; i++)
            {
                var removed = unmatched[i];
                removed.Removing = true;
                removed.ActiveIndex = -1;
                removed.IsHeld = false;
                removed.TargetBloom = 0.0;
                keptRemoving.Add(removed);
            }
        }

        _sim.Clear();
        for (int i = 0; i < keptRemoving.Count; i++) _sim.Add(keptRemoving[i]);
        for (int i = 0; i < nextActive.Count; i++) _sim.Add(nextActive[i]);
        unmatched.Clear();
        nextActive.Clear();
        keptRemoving.Clear();

        _initialized = true;
        UpdateRenderedCoordinates();
    }

    public bool NeedsStep(bool fullMotion)
    {
        if (!fullMotion) return false;
        if (_wantsAnimated && !_isPaused && _speed > 0.0) return true;
        return HasActiveInteractionOrTransition();
    }

    public bool HasActiveInteractionOrTransition()
    {
        bool activeDrift = _wantsAnimated && !_isPaused && _speed > 0.0;
        double targetDriftWeight = activeDrift ? 1.0 : 0.0;
        if (Math.Abs(_driftWeight - targetDriftWeight) > 0.001) return true;
        if (Math.Abs(_currentGrain - _targetGrain) > 0.0005) return true;
        if (Math.Abs(_baseR - _targetBaseR) > 0.25 ||
            Math.Abs(_baseG - _targetBaseG) > 0.25 ||
            Math.Abs(_baseB - _targetBaseB) > 0.25)
        {
            return true;
        }
        for (int i = 0; i < _sim.Count; i++)
        {
            var sp = _sim[i];
            if (sp.IsHeld || sp.Removing) return true;
            if (Math.Abs(sp.X - sp.TargetX) > 0.0004 || Math.Abs(sp.VelX) > 0.001 ||
                Math.Abs(sp.Y - sp.TargetY) > 0.0004 || Math.Abs(sp.VelY) > 0.001 ||
                Math.Abs(sp.Spread - sp.TargetSpread) > 0.0004 || Math.Abs(sp.VelSpread) > 0.001 ||
                Math.Abs(sp.Bloom - sp.TargetBloom) > 0.001 || Math.Abs(sp.VelBloom) > 0.002 ||
                Math.Abs(sp.ColorR - sp.TargetR) > 0.25 ||
                Math.Abs(sp.ColorG - sp.TargetG) > 0.25 ||
                Math.Abs(sp.ColorB - sp.TargetB) > 0.25 ||
                Math.Abs(sp.PointDrift - (sp.IsHeld ? 0.0 : 1.0)) > 0.002)
            {
                return true;
            }
        }
        return false;
    }

    public void SnapAll()
    {
        _currentBaseColor = _targetBaseColor;
        _baseR = _targetBaseR;
        _baseG = _targetBaseG;
        _baseB = _targetBaseB;
        _currentGrain = _targetGrain;
        _driftWeight = 0.0;

        for (int i = _sim.Count - 1; i >= 0; i--)
        {
            var sp = _sim[i];
            if (sp.Removing)
            {
                _sim.RemoveAt(i);
                continue;
            }
            sp.X = sp.TargetX;
            sp.Y = sp.TargetY;
            sp.Spread = sp.TargetSpread;
            sp.VelX = 0;
            sp.VelY = 0;
            sp.VelSpread = 0;
            sp.Bloom = 1.0;
            sp.VelBloom = 0;
            sp.PointDrift = sp.IsHeld ? 0.0 : 1.0;
            sp.CurrentColor = sp.TargetColor;
            sp.ColorR = sp.TargetR;
            sp.ColorG = sp.TargetG;
            sp.ColorB = sp.TargetB;
        }
        UpdateRenderedCoordinates();
    }

    /// <summary>Advances the simulation by <paramref name="dt"/> seconds. Returns true if the visual frame changed.</summary>
    public bool Step(double dt, bool fullMotion, out bool continueRunning)
    {
        if (!fullMotion)
        {
            SnapAll();
            continueRunning = false;
            return true;
        }
        if (dt <= 0.0)
        {
            continueRunning = NeedsStep(fullMotion);
            return false;
        }

        // Pace idle 20s Lissajous drift to 30fps while keeping pointer drags and spring/color morphs at 60fps.
        if (!HasActiveInteractionOrTransition())
        {
            _idleDriftAccum += dt;
            if (_idleDriftAccum < IdleDriftInterval * 0.9)
            {
                continueRunning = NeedsStep(fullMotion);
                return false;
            }
            dt = _idleDriftAccum;
            _idleDriftAccum = 0.0;
        }
        else
        {
            _idleDriftAccum = 0.0;
        }
        dt = Math.Min(dt, 0.05);

        bool activeDrift = _wantsAnimated && !_isPaused && _speed > 0.0;
        double targetDriftWeight = activeDrift ? 1.0 : 0.0;
        _driftWeight += (targetDriftWeight - _driftWeight) * (1.0 - Math.Exp(-DriftEaseRate * dt));
        if (Math.Abs(_driftWeight - targetDriftWeight) < 0.0008) _driftWeight = targetDriftWeight;

        if (activeDrift && _driftWeight > 0.0005)
        {
            _phase = (_phase + dt * _speed / GradientMeshDefaults.LoopSeconds) % 1.0;
        }

        double colorAlpha = 1.0 - Math.Exp(-ColorRate * dt);
        _baseR += (_targetBaseR - _baseR) * colorAlpha;
        _baseG += (_targetBaseG - _baseG) * colorAlpha;
        _baseB += (_targetBaseB - _baseB) * colorAlpha;
        if (Math.Abs(_baseR - _targetBaseR) < 0.2 &&
            Math.Abs(_baseG - _targetBaseG) < 0.2 &&
            Math.Abs(_baseB - _targetBaseB) < 0.2)
        {
            _baseR = _targetBaseR;
            _baseG = _targetBaseG;
            _baseB = _targetBaseB;
            _currentBaseColor = _targetBaseColor;
        }
        else
        {
            _currentBaseColor = new Color(
                (float)(Math.Clamp(_baseR, 0.0, 255.0) / 255.0),
                (float)(Math.Clamp(_baseG, 0.0, 255.0) / 255.0),
                (float)(Math.Clamp(_baseB, 0.0, 255.0) / 255.0),
                1f);
        }

        _currentGrain += (_targetGrain - _currentGrain) * colorAlpha;
        if (Math.Abs(_currentGrain - _targetGrain) < 0.0005) _currentGrain = _targetGrain;

        for (int i = _sim.Count - 1; i >= 0; i--)
        {
            var sp = _sim[i];
            double omega = sp.IsHeld ? StiffOmega : SoftOmega;
            GradientMeshMath.CriticallyDampedStep(ref sp.X, ref sp.VelX, sp.TargetX, omega, dt);
            GradientMeshMath.CriticallyDampedStep(ref sp.Y, ref sp.VelY, sp.TargetY, omega, dt);
            GradientMeshMath.CriticallyDampedStep(ref sp.Spread, ref sp.VelSpread, sp.TargetSpread, SoftOmega, dt);
            GradientMeshMath.CriticallyDampedStep(ref sp.Bloom, ref sp.VelBloom, sp.TargetBloom, BloomOmega, dt);

            if (Math.Abs(sp.X - sp.TargetX) < 0.0002 && Math.Abs(sp.VelX) < 0.0005) { sp.X = sp.TargetX; sp.VelX = 0; }
            if (Math.Abs(sp.Y - sp.TargetY) < 0.0002 && Math.Abs(sp.VelY) < 0.0005) { sp.Y = sp.TargetY; sp.VelY = 0; }
            if (Math.Abs(sp.Spread - sp.TargetSpread) < 0.0002 && Math.Abs(sp.VelSpread) < 0.0005) { sp.Spread = sp.TargetSpread; sp.VelSpread = 0; }
            if (Math.Abs(sp.Bloom - sp.TargetBloom) < 0.001 && Math.Abs(sp.VelBloom) < 0.002) { sp.Bloom = sp.TargetBloom; sp.VelBloom = 0; }

            double targetPointDrift = sp.IsHeld ? 0.0 : 1.0;
            double driftRate = sp.IsHeld ? HoldDriftRate : ReleaseDriftRate;
            sp.PointDrift += (targetPointDrift - sp.PointDrift) * (1.0 - Math.Exp(-driftRate * dt));
            if (Math.Abs(sp.PointDrift - targetPointDrift) < 0.002) sp.PointDrift = targetPointDrift;

            double rDiff = Math.Abs(sp.ColorR - sp.TargetR);
            double gDiff = Math.Abs(sp.ColorG - sp.TargetG);
            double bDiff = Math.Abs(sp.ColorB - sp.TargetB);
            if (rDiff > 0.25 || gDiff > 0.25 || bDiff > 0.25)
            {
                var mixed = ArcColor.LerpOklab(sp.CurrentColor, sp.TargetColor, colorAlpha);
                sp.ColorR += (sp.TargetR - sp.ColorR) * colorAlpha;
                sp.ColorG += (sp.TargetG - sp.ColorG) * colorAlpha;
                sp.ColorB += (sp.TargetB - sp.ColorB) * colorAlpha;
                sp.CurrentColor = GradientMeshDefaults.SameRgb(mixed, sp.CurrentColor)
                    ? new Color(
                        (float)(Math.Clamp(sp.ColorR, 0.0, 255.0) / 255.0),
                        (float)(Math.Clamp(sp.ColorG, 0.0, 255.0) / 255.0),
                        (float)(Math.Clamp(sp.ColorB, 0.0, 255.0) / 255.0),
                        1f)
                    : mixed;
            }
            else
            {
                sp.ColorR = sp.TargetR;
                sp.ColorG = sp.TargetG;
                sp.ColorB = sp.TargetB;
                sp.CurrentColor = sp.TargetColor;
            }

            if (sp.Removing && sp.Bloom <= 0.005)
            {
                _sim.RemoveAt(i);
            }
        }

        UpdateRenderedCoordinates();
        continueRunning = NeedsStep(fullMotion);
        return true;
    }

    public bool TryGetRenderedPoint(int activeIndex, out double x, out double y, out double spread, out Color liveColor)
    {
        for (int i = 0; i < _sim.Count; i++)
        {
            var sp = _sim[i];
            if (!sp.Removing && sp.ActiveIndex == activeIndex)
            {
                x = sp.RenderedX;
                y = sp.RenderedY;
                spread = sp.RenderedSpread;
                liveColor = sp.CurrentColor;
                return true;
            }
        }
        x = 0.5;
        y = 0.5;
        spread = 0.65;
        liveColor = Color.White;
        return false;
    }

    public int CaptureRenderSnapshot(Span<GradientMeshRenderPoint> destination, out Color baseColor, out float grain)
    {
        UpdateRenderedCoordinates();
        baseColor = _currentBaseColor;
        grain = (float)_currentGrain;
        int count = Math.Min(_renderCount, destination.Length);
        for (int i = 0; i < count; i++) destination[i] = _renderScratch[i];
        return count;
    }

    public Bitmap? GetOrRenderBitmap(float displayWidth, float displayHeight)
    {
        if (displayWidth <= 1f || displayHeight <= 1f) return null;

        double aspect = displayWidth / (double)displayHeight;
        int targetW, targetH;
        if (aspect >= 1.0)
        {
            targetW = BaseRenderLongSide;
            targetH = Math.Clamp((int)Math.Round(BaseRenderLongSide / aspect), 64, BaseRenderLongSide);
        }
        else
        {
            targetH = BaseRenderLongSide;
            targetW = Math.Clamp((int)Math.Round(BaseRenderLongSide * aspect), 64, BaseRenderLongSide);
        }

        if (_bitmap is null || _bitmap.IsDisposed || _bufferWidth != targetW || _bufferHeight != targetH)
        {
            _bitmap?.Dispose();
            _bitmap = new Bitmap(new PixelSize(targetW, targetH), PixelFormat.Rgba8888);
            _bufferWidth = targetW;
            _bufferHeight = targetH;
            _rowScratch = new byte[targetW * 3];
            _dirtyPixels = true;
        }

        if (_dirtyPixels)
        {
            // Render mesh in linear light without upscaled noise; crisp 1:1 display-pixel film grain overlays on top!
            GradientMeshMath.RenderToBitmap(
                _bitmap,
                _currentBaseColor,
                _renderScratch.AsSpan(0, _renderCount),
                grain: 0f,
                _rowScratch);
            _dirtyPixels = false;
        }

        return _bitmap;
    }

    private void UpdateRenderedCoordinates()
    {
        if (_renderScratch.Length < _sim.Count)
        {
            _renderScratch = new GradientMeshRenderPoint[_sim.Count];
        }
        int count = 0;
        for (int i = 0; i < _sim.Count; i++)
        {
            var sp = _sim[i];
            double bloom = Math.Clamp(sp.Bloom, 0.0, 1.0);
            if (bloom <= 0.001) continue;

            GradientMeshMath.EvaluateOrbit(sp.OrbitIndex, _phase, _driftWeight * sp.PointDrift, out double ox, out double oy, out double scale);
            double rx = sp.X + ox;
            double ry = sp.Y + oy;
            double spread = Math.Max(0.001, sp.Spread * scale * (0.25 + 0.75 * bloom));
            double opacity = Math.Clamp(bloom * 1.4, 0.0, 1.0);
            sp.RenderedX = rx;
            sp.RenderedY = ry;
            sp.RenderedSpread = spread;
            _renderScratch[count++] = GradientMeshRenderPoint.Create(rx, ry, spread, opacity, sp.CurrentColor);
        }
        _renderCount = count;
        _dirtyPixels = true;
    }

    public void Dispose()
    {
        _bitmap?.Dispose();
        _bitmap = null;
        _bufferWidth = 0;
        _bufferHeight = 0;
    }
}
