using System;

namespace AwA.Arc.Special;

/// <summary>Lifecycle phase of a <see cref="SpoilerDustField"/> simulation.</summary>
public enum SpoilerDustPhase
{
    /// <summary>Content is concealed under drifting, twinkling dust.</summary>
    Concealed,

    /// <summary>A radial shockwave is blowing the dust outward and uncovering the content.</summary>
    Revealing,

    /// <summary>Content is fully uncovered and the simulation is idle.</summary>
    Revealed,

    /// <summary>Fresh dust is settling back in from the tap point to re-conceal the content.</summary>
    Hiding,
}

/// <summary>One shimmering dust mote stored inline in a preallocated struct array.</summary>
internal struct DustGrain
{
    public const byte Drifting = 0;
    public const byte WaitingBurst = 1;
    public const byte Bursting = 2;
    public const byte Gone = 3;
    public const byte WaitingSettle = 4;
    public const byte Settling = 5;

    /// <summary>Current rendered X coordinate in control logical pixels.</summary>
    public float X;

    /// <summary>Current rendered Y coordinate in control logical pixels.</summary>
    public float Y;

    /// <summary>Drifting home X coordinate inside the spoiler bounds.</summary>
    public float HomeX;

    /// <summary>Drifting home Y coordinate inside the spoiler bounds.</summary>
    public float HomeY;

    /// <summary>Burst velocity X (px/s) while revealing, or initial slide offset X (px) while hiding.</summary>
    public float Vx;

    /// <summary>Burst velocity Y (px/s) while revealing, or initial slide offset Y (px) while hiding.</summary>
    public float Vy;

    /// <summary>Gentle resting drift velocity X (px/s).</summary>
    public float DriftVx;

    /// <summary>Gentle resting drift velocity Y (px/s).</summary>
    public float DriftVy;

    /// <summary>Pointer-stirring spring displacement X (px).</summary>
    public float StirX;

    /// <summary>Pointer-stirring spring displacement Y (px).</summary>
    public float StirY;

    /// <summary>Pointer-stirring spring velocity X (px/s).</summary>
    public float StirVx;

    /// <summary>Pointer-stirring spring velocity Y (px/s).</summary>
    public float StirVy;

    /// <summary>Square grain side in logical px.</summary>
    public float Size;

    /// <summary>Current twinkle oscillator phase in radians.</summary>
    public float Phase;

    /// <summary>Twinkle angular speed in rad/s.</summary>
    public float TwinkleRate;

    /// <summary>Peak resting alpha for this grain (0..1).</summary>
    public float BaseAlpha;

    /// <summary>Effective alpha for the current frame (0..1).</summary>
    public float CurrentAlpha;

    /// <summary>Seconds after wave start before this grain breaks loose or begins settling.</summary>
    public float WaveDelay;

    /// <summary>Remaining burst time (while revealing) or elapsed settle time (while hiding).</summary>
    public float Life;

    /// <summary>Individual burst or settle duration in seconds.</summary>
    public float MaxLife;

    /// <summary>Palette tone row (0 = base, 1 = sparkle highlight, 2 = soft depth).</summary>
    public byte Tone;

    /// <summary>Current per-grain state constant.</summary>
    public byte State;
}

/// <summary>
/// Preallocated struct-array dust simulation for <see cref="SpoilerDust"/> (1:1 port of
/// <c>TKCode.Arc.SpoilerDustField</c>): handles bounded organic drift and twinkle, mouse/pen parting with soft
/// underdamped spring return, radial shockwave reveal bursts with air drag, and reverse radial settling waves when
/// hiding again. Allocates only when the grain count grows on resize or density change; stepping allocates nothing.
/// </summary>
internal sealed class SpoilerDustField
{
    public const double MinDensity = 0.25;
    public const double MaxDensity = 2.0;
    public const int MinGrains = 24;
    public const int MaxBaseGrains = 860;
    public const int HardMaxGrains = 1400;

    private const float EdgeInset = 2f;
    private const float MaxStepDt = 0.05f;
    private const float StirSpringStiffness = 52f;
    private const float StirSpringDamping = 7.2f;
    private const float StirMaxDisplacement = 26f;
    private const float StirMaxSpeed = 320f;
    private const float BurstDragRate = 4.6f;
    private const float TextHideFadeSeconds = 0.16f;
    private const int SinLutSize = 1024;
    private const int SinLutMask = SinLutSize - 1;
    private const float SinLutScale = SinLutSize / MathF.Tau;
    private static readonly float[] s_sinLut = BuildSinLut();

    private DustGrain[] _grains = [];
    private int _count;
    private float _width;
    private float _height;
    private float _tlRadius;
    private float _trRadius;
    private float _brRadius;
    private float _blRadius;
    private float _density = 1f;
    private float _speed = 1f;
    private int _explicitParticleCount;
    private bool _isMedia;
    private bool _isPaused;
    private uint _seed = 0x9E3779B9u;
    private float _clock;

    // Active radial wave parameters.
    private float _waveOriginX;
    private float _waveOriginY;
    private float _waveMaxRadius;
    private float _waveDuration;
    private float _waveFeather;
    private float _waveRadius;
    private float _transitionElapsed;
    private float _totalTransitionDuration;

    // Pointer stirring state (mouse and pen only).
    private bool _pointerActive;
    private float _pointerX;
    private float _pointerY;
    private bool _hasStir;

    public SpoilerDustPhase Phase { get; private set; } = SpoilerDustPhase.Concealed;

    public int Count => _count;

    public ReadOnlySpan<DustGrain> Grains => _grains.AsSpan(0, _count);

    public float Width => _width;

    public float Height => _height;

    public bool IsTransitioning => Phase is SpoilerDustPhase.Revealing or SpoilerDustPhase.Hiding;

    public bool HasStir => _hasStir;

    /// <summary>True when the frame loop should keep ticking frames.</summary>
    public bool NeedsLoop => Phase switch
    {
        SpoilerDustPhase.Revealing or SpoilerDustPhase.Hiding => true,
        SpoilerDustPhase.Concealed => _count > 0 && ((!_isPaused && _speed > 0f) || _hasStir),
        _ => false,
    };

    public float WaveOriginX => _waveOriginX;

    public float WaveOriginY => _waveOriginY;

    public float WaveMaxRadius => _waveMaxRadius;

    public float WaveRadius => _waveRadius;

    public float WaveFeather => _waveFeather;

    public float WaveProgress { get; private set; }

    public double ContentOpacity { get; private set; }

    public double ContentBlurFraction { get; private set; }

    public double VeilOpacity { get; private set; } = 1.0;

    /// <summary>Whether the frosted/tinted veil should currently use a circular radial opacity mask.</summary>
    public bool HasRadialVeilMask { get; private set; }

    /// <summary>Whether the revealed text content should currently use an expanding circular opacity mask.</summary>
    public bool HasRadialContentMask { get; private set; }

    public bool IsMedia
    {
        get => _isMedia;
        set
        {
            if (_isMedia == value)
            {
                return;
            }
            _isMedia = value;
            if (_width >= 1f && _height >= 1f)
            {
                RebuildGrains(preservePhase: true);
            }
            else
            {
                UpdateSettledOutputs();
            }
        }
    }

    public double Density
    {
        get => _density;
        set
        {
            float clamped = (float)Math.Clamp(double.IsNaN(value) ? 1.0 : value, MinDensity, MaxDensity);
            if (MathF.Abs(_density - clamped) < 1e-4f)
            {
                return;
            }
            _density = clamped;
            if (_width >= 1f && _height >= 1f)
            {
                RebuildGrains(preservePhase: true);
            }
        }
    }

    /// <summary>Optional backwards-compatible explicit grain count override (0 = area-scaled automatic count).</summary>
    public int ExplicitParticleCount
    {
        get => _explicitParticleCount;
        set
        {
            int clamped = value > 0 ? Math.Clamp(value, 1, HardMaxGrains) : 0;
            if (_explicitParticleCount == clamped)
            {
                return;
            }
            _explicitParticleCount = clamped;
            if (_width >= 1f && _height >= 1f)
            {
                RebuildGrains(preservePhase: true);
            }
        }
    }

    public double Speed
    {
        get => _speed;
        set => _speed = (float)Math.Max(0.0, double.IsNaN(value) ? 1.0 : value);
    }

    public bool IsPaused
    {
        get => _isPaused;
        set => _isPaused = value;
    }

    /// <summary>Computes the area-capped grain count for the given dimensions and density.</summary>
    public static int ComputeGrainCount(double width, double height, double density, bool isMedia)
    {
        if (!(width >= 1.0) || !(height >= 1.0))
        {
            return 0;
        }
        double clampedDensity = Math.Clamp(double.IsNaN(density) ? 1.0 : density, MinDensity, MaxDensity);
        double area = width * height;
        double linearCount = area * (isMedia ? 0.044 : 0.056);
        double sublinearCap = 200.0 + Math.Sqrt(area) * (isMedia ? 2.55 : 2.35);
        double baseCount = Math.Min(Math.Min(linearCount, sublinearCap), MaxBaseGrains);
        int scaled = (int)Math.Round(baseCount * clampedDensity);
        int floor = Math.Max(1, Math.Min((int)Math.Ceiling(area * 0.09), MinGrains));
        return Math.Clamp(scaled, floor, HardMaxGrains);
    }

    /// <summary>Updates box geometry and rebuilds grains when dimensions changed meaningfully.</summary>
    public void Configure(double width, double height, float cornerRadius)
        => Configure(width, height, cornerRadius, cornerRadius, cornerRadius, cornerRadius);

    /// <summary>Updates box geometry with per-corner radii and rebuilds grains when dimensions changed meaningfully.</summary>
    public void Configure(double width, double height, float topLeft, float topRight, float bottomRight, float bottomLeft)
    {
        float w = (float)Math.Max(0.0, width);
        float h = (float)Math.Max(0.0, height);
        float maxR = MathF.Min(w, h) * 0.5f;
        float tl = Math.Clamp(topLeft, 0f, maxR);
        float tr = Math.Clamp(topRight, 0f, maxR);
        float br = Math.Clamp(bottomRight, 0f, maxR);
        float bl = Math.Clamp(bottomLeft, 0f, maxR);

        bool resized = MathF.Abs(w - _width) >= 0.5f || MathF.Abs(h - _height) >= 0.5f;
        bool radiusChanged = MathF.Abs(tl - _tlRadius) >= 0.5f || MathF.Abs(tr - _trRadius) >= 0.5f
                             || MathF.Abs(br - _brRadius) >= 0.5f || MathF.Abs(bl - _blRadius) >= 0.5f;
        _width = w;
        _height = h;
        _tlRadius = tl;
        _trRadius = tr;
        _brRadius = br;
        _blRadius = bl;

        if (w < 1f || h < 1f)
        {
            _count = 0;
            _hasStir = false;
            UpdateSettledOutputs();
            return;
        }

        if (resized || radiusChanged || (_count == 0 && Phase != SpoilerDustPhase.Revealed))
        {
            RebuildGrains(preservePhase: true);
        }
    }

    /// <summary>Sets the initial or snapped revealed state without playing a wave.</summary>
    public void Snap(bool revealed)
    {
        _hasStir = false;
        _pointerActive = false;
        _transitionElapsed = 0f;
        _waveRadius = 0f;
        HasRadialVeilMask = false;
        HasRadialContentMask = false;

        if (revealed)
        {
            Phase = SpoilerDustPhase.Revealed;
            _count = 0;
            WaveProgress = 1f;
            UpdateSettledOutputs();
            return;
        }

        Phase = SpoilerDustPhase.Concealed;
        WaveProgress = 0f;
        if (_width >= 1f && _height >= 1f)
        {
            PopulateRestingGrains();
        }
        UpdateSettledOutputs();
    }

    /// <summary>Snaps any in-progress reveal/hide transition or pointer stir to its resting target (used on reduced motion).</summary>
    public void SnapToTarget()
    {
        bool targetRevealed = Phase is SpoilerDustPhase.Revealed or SpoilerDustPhase.Revealing;
        Snap(targetRevealed);
    }

    /// <summary>Starts a radial reveal shockwave from (<paramref name="originX"/>, <paramref name="originY"/>), or snaps immediately.</summary>
    public void TriggerReveal(float originX, float originY, bool animate)
    {
        if (!animate || _width < 1f || _height < 1f)
        {
            Snap(revealed: true);
            return;
        }

        if (_count == 0)
        {
            PopulateRestingGrains();
        }

        PrepareWave(originX, originY, isReveal: true);
        Phase = SpoilerDustPhase.Revealing;
        _pointerActive = false;
        _hasStir = false;

        float maxEnd = _waveDuration + 0.14f;
        float invMax = 1f / _waveMaxRadius;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            float gx = g.State == DustGrain.Drifting ? g.HomeX + g.StirX : g.X;
            float gy = g.State == DustGrain.Drifting ? g.HomeY + g.StirY : g.Y;
            g.X = gx;
            g.Y = gy;
            g.HomeX = gx;
            g.HomeY = gy;
            g.StirX = 0f;
            g.StirY = 0f;
            g.StirVx = 0f;
            g.StirVy = 0f;

            float dx = gx - _waveOriginX;
            float dy = gy - _waveOriginY;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            float normalizedDist = Math.Clamp(dist * invMax, 0f, 1f);

            float angle = dist < 0.5f
                ? NextFloat() * MathF.Tau
                : MathF.Atan2(dy, dx) + (NextFloat() - 0.5f) * 0.44f;

            (float sin, float cos) = MathF.SinCos(angle);
            float speed = 135f + 165f * NextFloat() + 75f * (1f - normalizedDist);
            g.Vx = cos * speed;
            g.Vy = sin * speed;

            float delay = normalizedDist * _waveDuration + (NextFloat() - 0.5f) * 0.028f;
            g.WaveDelay = MathF.Max(0f, delay);
            g.MaxLife = 0.28f + 0.24f * NextFloat();
            g.Life = g.MaxLife;
            g.State = DustGrain.WaitingBurst;

            float end = g.WaveDelay + g.MaxLife;
            if (end > maxEnd)
            {
                maxEnd = end;
            }
        }

        _totalTransitionDuration = maxEnd;
        UpdateRevealOutputs();
    }

    /// <summary>Starts a reverse radial settling wave from (<paramref name="originX"/>, <paramref name="originY"/>), or snaps immediately.</summary>
    public void TriggerHide(float originX, float originY, bool animate)
    {
        if (!animate || _width < 1f || _height < 1f)
        {
            Snap(revealed: false);
            return;
        }

        PopulateRestingGrains();
        PrepareWave(originX, originY, isReveal: false);
        Phase = SpoilerDustPhase.Hiding;
        _pointerActive = false;
        _hasStir = false;

        float maxEnd = _waveDuration + 0.16f;
        float invMax = 1f / _waveMaxRadius;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            float dx = g.HomeX - _waveOriginX;
            float dy = g.HomeY - _waveOriginY;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            float normalizedDist = Math.Clamp(dist * invMax, 0f, 1f);

            float baseAngle = dist < 0.5f ? NextFloat() * MathF.Tau : MathF.Atan2(dy, dx);
            float slideAngle = baseAngle + (NextFloat() - 0.5f) * 0.9f;
            float slideDistance = 6f + 11f * NextFloat();
            (float sin, float cos) = MathF.SinCos(slideAngle);

            // Store initial offset in (Vx, Vy) so settling eases cleanly into drifting (HomeX, HomeY).
            g.Vx = cos * slideDistance;
            g.Vy = sin * slideDistance;
            g.X = g.HomeX + g.Vx;
            g.Y = g.HomeY + g.Vy;

            float delay = normalizedDist * _waveDuration + (NextFloat() - 0.5f) * 0.026f;
            g.WaveDelay = MathF.Max(0f, delay);
            g.MaxLife = 0.24f + 0.14f * NextFloat();
            g.Life = 0f;
            g.CurrentAlpha = 0f;
            g.State = DustGrain.WaitingSettle;

            float end = g.WaveDelay + g.MaxLife;
            if (end > maxEnd)
            {
                maxEnd = end;
            }
        }

        _totalTransitionDuration = maxEnd;
        UpdateHideOutputs();
    }

    /// <summary>
    /// Parts concealed dust around a mouse or pen pointer at (<paramref name="x"/>, <paramref name="y"/>) moving at
    /// (<paramref name="velocityX"/>, <paramref name="velocityY"/>) px/s.
    /// </summary>
    public void Stir(float x, float y, float velocityX, float velocityY)
    {
        if (Phase != SpoilerDustPhase.Concealed || _count == 0)
        {
            return;
        }

        _pointerActive = true;
        _pointerX = x;
        _pointerY = y;

        float vMag = MathF.Sqrt(velocityX * velocityX + velocityY * velocityY);
        if (vMag > 900f)
        {
            float scale = 900f / vMag;
            velocityX *= scale;
            velocityY *= scale;
        }

        float radius = Math.Clamp(MathF.Min(_width, _height) * 0.36f, 24f, 44f);
        float radiusSq = radius * radius;
        float invRadius = 1f / radius;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            float gx = g.HomeX + g.StirX;
            float gy = g.HomeY + g.StirY;
            float dx = gx - x;
            float dy = gy - y;
            float distSq = dx * dx + dy * dy;
            if (distSq >= radiusSq)
            {
                continue;
            }

            float dist = MathF.Sqrt(distSq);
            float weight = 1f - dist * invRadius;
            float w2 = weight * weight;

            float nx;
            float ny;
            if (dist < 0.1f)
            {
                float a = NextFloat() * MathF.Tau;
                (ny, nx) = MathF.SinCos(a);
            }
            else
            {
                nx = dx / dist;
                ny = dy / dist;
            }

            float svx = g.StirVx + nx * (115f * w2) + velocityX * (0.28f * w2);
            float svy = g.StirVy + ny * (115f * w2) + velocityY * (0.28f * w2);
            float speedSq = svx * svx + svy * svy;
            if (speedSq > StirMaxSpeed * StirMaxSpeed)
            {
                float clamp = StirMaxSpeed / MathF.Sqrt(speedSq);
                svx *= clamp;
                svy *= clamp;
            }

            g.StirVx = svx;
            g.StirVy = svy;
            _hasStir = true;
        }
    }

    /// <summary>Clears the hover highlight when the pointer leaves the spoiler.</summary>
    public void ClearPointer()
    {
        _pointerActive = false;
    }

    /// <summary>Advances the simulation by <paramref name="dt"/> seconds. Returns true while another frame is needed.</summary>
    public bool Step(double dt)
    {
        float fdt = (float)Math.Clamp(double.IsNaN(dt) || dt <= 0.0 ? 1.0 / 60.0 : dt, 0.001, MaxStepDt);
        return Phase switch
        {
            SpoilerDustPhase.Concealed => StepConcealed(fdt),
            SpoilerDustPhase.Revealing => StepRevealing(fdt),
            SpoilerDustPhase.Hiding => StepHiding(fdt),
            _ => false,
        };
    }

    private bool StepConcealed(float dt)
    {
        if (_count == 0)
        {
            _hasStir = false;
            return false;
        }

        bool driftActive = !_isPaused && _speed > 0f;
        float speedDt = driftActive ? dt * _speed : 0f;
        if (driftActive)
        {
            _clock += speedDt;
        }

        float highlightRadius = Math.Clamp(MathF.Min(_width, _height) * 0.42f, 28f, 50f);
        float highlightRadiusSq = highlightRadius * highlightRadius;
        float invHighlight = 1f / highlightRadius;
        bool anyStir = false;

        // Hoist rounded-box bounds once outside the up-to-1,400-grain loop.
        float inset = MathF.Min(EdgeInset, MathF.Min(_width, _height) * 0.25f);
        float minX = inset;
        float maxX = MathF.Max(inset, _width - inset);
        float minY = inset;
        float maxY = MathF.Max(inset, _height - inset);
        bool hasCorners = _tlRadius > inset + 0.5f || _trRadius > inset + 0.5f
                          || _brRadius > inset + 0.5f || _blRadius > inset + 0.5f;
        float clockPhase = _clock * 0.9f;

        // Split long frames into 2 sub-steps for crisp underdamped spring stability.
        int subSteps = _hasStir && dt > 0.02f ? 2 : 1;
        float subDt = dt / subSteps;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            if (driftActive)
            {
                StepGrainDrift(ref g, speedDt, clockPhase, inset, minX, maxX, minY, maxY, hasCorners);
            }

            if (_hasStir && (g.StirX != 0f || g.StirY != 0f || g.StirVx != 0f || g.StirVy != 0f))
            {
                for (int s = 0; s < subSteps; s++)
                {
                    float ax = -StirSpringStiffness * g.StirX - StirSpringDamping * g.StirVx;
                    float ay = -StirSpringStiffness * g.StirY - StirSpringDamping * g.StirVy;
                    g.StirVx += ax * subDt;
                    g.StirVy += ay * subDt;
                    g.StirX += g.StirVx * subDt;
                    g.StirY += g.StirVy * subDt;
                }

                float dispSq = g.StirX * g.StirX + g.StirY * g.StirY;
                if (dispSq > StirMaxDisplacement * StirMaxDisplacement)
                {
                    float clamp = StirMaxDisplacement / MathF.Sqrt(dispSq);
                    g.StirX *= clamp;
                    g.StirY *= clamp;
                }

                if (MathF.Abs(g.StirX) < 0.04f && MathF.Abs(g.StirY) < 0.04f
                    && MathF.Abs(g.StirVx) < 0.4f && MathF.Abs(g.StirVy) < 0.4f)
                {
                    g.StirX = 0f;
                    g.StirY = 0f;
                    g.StirVx = 0f;
                    g.StirVy = 0f;
                }
                else
                {
                    anyStir = true;
                }
            }

            g.X = g.HomeX + g.StirX;
            g.Y = g.HomeY + g.StirY;

            float alpha = ComputeTwinkleAlpha(g.BaseAlpha, g.Phase);
            if (_pointerActive)
            {
                float dx = g.X - _pointerX;
                float dy = g.Y - _pointerY;
                float dSq = dx * dx + dy * dy;
                if (dSq < highlightRadiusSq)
                {
                    float boost = 0.18f * (1f - MathF.Sqrt(dSq) * invHighlight);
                    alpha = MathF.Min(1f, alpha + boost);
                }
            }

            g.CurrentAlpha = alpha;
        }

        _hasStir = anyStir;
        return driftActive || anyStir;
    }

    private bool StepRevealing(float dt)
    {
        _transitionElapsed += dt;
        float speedDt = !_isPaused && _speed > 0f ? dt * _speed : 0f;
        if (speedDt > 0f)
        {
            _clock += speedDt;
        }

        float drag = MathF.Exp(-BurstDragRate * dt);
        int alive = 0;
        float inset = MathF.Min(EdgeInset, MathF.Min(_width, _height) * 0.25f);
        float minX = inset;
        float maxX = MathF.Max(inset, _width - inset);
        float minY = inset;
        float maxY = MathF.Max(inset, _height - inset);
        bool hasCorners = _tlRadius > inset + 0.5f || _trRadius > inset + 0.5f
                          || _brRadius > inset + 0.5f || _blRadius > inset + 0.5f;
        float clockPhase = _clock * 0.9f;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            if (g.State == DustGrain.Gone)
            {
                continue;
            }

            if (g.State == DustGrain.WaitingBurst)
            {
                if (_transitionElapsed >= g.WaveDelay)
                {
                    g.State = DustGrain.Bursting;
                }
                else
                {
                    if (speedDt > 0f)
                    {
                        StepGrainDrift(ref g, speedDt, clockPhase, inset, minX, maxX, minY, maxY, hasCorners);
                        g.X = g.HomeX;
                        g.Y = g.HomeY;
                    }
                    g.CurrentAlpha = ComputeTwinkleAlpha(g.BaseAlpha, g.Phase);
                    alive++;
                    continue;
                }
            }

            if (g.State == DustGrain.Bursting)
            {
                g.Vx *= drag;
                g.Vy *= drag;
                g.X += g.Vx * dt;
                g.Y += (g.Vy - 8f) * dt;
                g.Life -= dt;
                if (g.Life <= 0f)
                {
                    g.Life = 0f;
                    g.CurrentAlpha = 0f;
                    g.State = DustGrain.Gone;
                }
                else
                {
                    float u = g.Life / g.MaxLife;
                    g.CurrentAlpha = g.BaseAlpha * u * u;
                    alive++;
                }
            }
        }

        UpdateRevealOutputs();

        if (alive == 0 && _transitionElapsed >= _totalTransitionDuration)
        {
            Snap(revealed: true);
            return false;
        }

        return true;
    }

    private bool StepHiding(float dt)
    {
        _transitionElapsed += dt;
        bool driftActive = !_isPaused && _speed > 0f;
        float speedDt = driftActive ? dt * _speed : 0f;
        if (driftActive)
        {
            _clock += speedDt;
        }

        int unsettled = 0;
        float inset = MathF.Min(EdgeInset, MathF.Min(_width, _height) * 0.25f);
        float minX = inset;
        float maxX = MathF.Max(inset, _width - inset);
        float minY = inset;
        float maxY = MathF.Max(inset, _height - inset);
        bool hasCorners = _tlRadius > inset + 0.5f || _trRadius > inset + 0.5f
                          || _brRadius > inset + 0.5f || _blRadius > inset + 0.5f;
        float clockPhase = _clock * 0.9f;

        for (int i = 0; i < _count; i++)
        {
            ref var g = ref _grains[i];
            if (driftActive)
            {
                StepGrainDrift(ref g, speedDt, clockPhase, inset, minX, maxX, minY, maxY, hasCorners);
            }

            if (g.State == DustGrain.WaitingSettle)
            {
                if (_transitionElapsed >= g.WaveDelay)
                {
                    g.State = DustGrain.Settling;
                    g.Life = 0f;
                }
                else
                {
                    g.CurrentAlpha = 0f;
                    unsettled++;
                    continue;
                }
            }

            if (g.State == DustGrain.Settling)
            {
                g.Life += dt;
                float p = Math.Clamp(g.Life / g.MaxLife, 0f, 1f);
                float inv = 1f - p;
                float easeOut = 1f - inv * inv * inv;
                g.X = g.HomeX + g.Vx * (1f - easeOut);
                g.Y = g.HomeY + g.Vy * (1f - easeOut);
                g.CurrentAlpha = ComputeTwinkleAlpha(g.BaseAlpha, g.Phase) * easeOut;

                if (p >= 1f)
                {
                    g.State = DustGrain.Drifting;
                    g.Vx = 0f;
                    g.Vy = 0f;
                    g.X = g.HomeX;
                    g.Y = g.HomeY;
                }
                else
                {
                    unsettled++;
                }
            }
            else if (g.State == DustGrain.Drifting)
            {
                g.X = g.HomeX;
                g.Y = g.HomeY;
                g.CurrentAlpha = ComputeTwinkleAlpha(g.BaseAlpha, g.Phase);
            }
        }

        UpdateHideOutputs();

        if (unsettled == 0 && _transitionElapsed >= _totalTransitionDuration)
        {
            Phase = SpoilerDustPhase.Concealed;
            WaveProgress = 0f;
            HasRadialVeilMask = false;
            HasRadialContentMask = false;
            UpdateSettledOutputs();
            return NeedsLoop;
        }

        return true;
    }

    private void PrepareWave(float originX, float originY, bool isReveal)
    {
        _waveOriginX = Math.Clamp(originX, 0f, _width);
        _waveOriginY = Math.Clamp(originY, 0f, _height);

        float dxLeft = _waveOriginX;
        float dxRight = _width - _waveOriginX;
        float dyTop = _waveOriginY;
        float dyBottom = _height - _waveOriginY;
        float maxDx = MathF.Max(dxLeft, dxRight);
        float maxDy = MathF.Max(dyTop, dyBottom);
        _waveMaxRadius = MathF.Max(16f, MathF.Sqrt(maxDx * maxDx + maxDy * maxDy));
        _waveFeather = Math.Clamp(_waveMaxRadius * 0.28f, 18f, 52f);
        _waveDuration = isReveal
            ? Math.Clamp(0.18f + _waveMaxRadius / 1100f, 0.22f, 0.36f)
            : Math.Clamp(0.17f + _waveMaxRadius / 1150f, 0.20f, 0.34f);
        _transitionElapsed = 0f;
        _waveRadius = 0f;
    }

    private void UpdateRevealOutputs()
    {
        float waveNorm = Math.Clamp(_transitionElapsed / _waveDuration, 0f, 1f);
        float easedWave = EaseOutCubic(waveNorm);
        WaveProgress = easedWave;
        float maxOuter = _waveMaxRadius + _waveFeather;
        _waveRadius = easedWave * maxOuter;

        float focusNorm = Math.Clamp(_transitionElapsed / (_waveDuration + 0.12f), 0f, 1f);
        float focusEase = EaseOutCubic(focusNorm);

        if (_isMedia)
        {
            ContentOpacity = 1.0;
            ContentBlurFraction = 1.0 - focusEase;
            HasRadialContentMask = false;
        }
        else
        {
            float opacityNorm = Math.Clamp(_transitionElapsed / MathF.Max(0.16f, _waveDuration * 0.78f), 0f, 1f);
            ContentOpacity = SmoothStep(opacityNorm);
            ContentBlurFraction = 0.75 * (1.0 - focusEase);
            HasRadialContentMask = _waveRadius > 0.5f && _waveRadius < maxOuter - 0.5f;
        }

        UpdateRadialVeilState(maxOuter, openingHole: true);
    }

    private void UpdateHideOutputs()
    {
        float waveNorm = Math.Clamp(_transitionElapsed / _waveDuration, 0f, 1f);
        float easedWave = EaseOutCubic(waveNorm);
        WaveProgress = 1f - easedWave;
        float maxOuter = _waveMaxRadius + _waveFeather;
        _waveRadius = easedWave * maxOuter;

        HasRadialContentMask = false;

        if (_isMedia)
        {
            ContentOpacity = 1.0;
            float blurNorm = Math.Clamp(_transitionElapsed / (_waveDuration * 0.85f), 0f, 1f);
            ContentBlurFraction = EaseOutCubic(blurNorm);
        }
        else
        {
            float fadeNorm = Math.Clamp(_transitionElapsed / TextHideFadeSeconds, 0f, 1f);
            float fade = SmoothStep(fadeNorm);
            ContentOpacity = 1.0 - fade;
            ContentBlurFraction = 0.5 * fade;
        }

        UpdateRadialVeilState(maxOuter, openingHole: false);
    }

    private void UpdateRadialVeilState(float maxOuter, bool openingHole)
    {
        if (_waveRadius <= 0.5f)
        {
            VeilOpacity = openingHole ? 1.0 : 0.0;
            HasRadialVeilMask = false;
        }
        else if (_waveRadius >= maxOuter - 0.5f)
        {
            VeilOpacity = openingHole ? 0.0 : 1.0;
            HasRadialVeilMask = false;
        }
        else
        {
            VeilOpacity = 1.0;
            HasRadialVeilMask = true;
        }
    }

    private void UpdateSettledOutputs()
    {
        HasRadialVeilMask = false;
        HasRadialContentMask = false;
        if (Phase == SpoilerDustPhase.Revealed)
        {
            ContentOpacity = 1.0;
            ContentBlurFraction = 0.0;
            VeilOpacity = 0.0;
        }
        else
        {
            ContentOpacity = _isMedia ? 1.0 : 0.0;
            ContentBlurFraction = _isMedia ? 1.0 : 0.0;
            VeilOpacity = 1.0;
        }
    }

    private void RebuildGrains(bool preservePhase)
    {
        if (preservePhase && Phase == SpoilerDustPhase.Revealed)
        {
            _count = 0;
            UpdateSettledOutputs();
            return;
        }

        if (preservePhase && Phase == SpoilerDustPhase.Revealing)
        {
            Snap(revealed: true);
            return;
        }

        Phase = SpoilerDustPhase.Concealed;
        _hasStir = false;
        PopulateRestingGrains();
        UpdateSettledOutputs();
    }

    private void PopulateRestingGrains()
    {
        int target = _explicitParticleCount > 0
            ? _explicitParticleCount
            : ComputeGrainCount(_width, _height, _density, _isMedia);

        if (_grains.Length < target)
        {
            _grains = new DustGrain[target];
        }
        _count = target;

        float inset = MathF.Min(EdgeInset, MathF.Min(_width, _height) * 0.25f);
        float minX = inset;
        float maxX = MathF.Max(inset, _width - inset);
        float minY = inset;
        float maxY = MathF.Max(inset, _height - inset);
        float spanX = maxX - minX;
        float spanY = maxY - minY;
        float minSize = _isMedia ? 1.35f : 1.15f;
        float sizeRange = _isMedia ? 1.25f : 1.05f;

        for (int i = 0; i < target; i++)
        {
            float x = minX + NextFloat() * spanX;
            float y = minY + NextFloat() * spanY;
            for (int attempt = 0; attempt < 5 && !IsInsideRoundedBox(x, y, inset); attempt++)
            {
                x = minX + NextFloat() * spanX;
                y = minY + NextFloat() * spanY;
            }
            ClampInsideRoundedBox(ref x, ref y, inset);

            float angle = NextFloat() * MathF.Tau;
            (float sin, float cos) = MathF.SinCos(angle);
            float driftSpeed = 10f + 16f * NextFloat();
            float sizeT = NextFloat();
            float size = minSize + sizeRange * (sizeT * sizeT);
            float phase = NextFloat() * MathF.Tau;
            float twinkleRate = 2.4f + 4.2f * NextFloat();
            float baseAlpha = 0.36f + 0.60f * NextFloat();
            float toneRoll = NextFloat();
            byte tone = toneRoll < 0.26f ? (byte)1 : toneRoll < 0.62f ? (byte)0 : (byte)2;

            _grains[i] = new DustGrain
            {
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                DriftVx = cos * driftSpeed,
                DriftVy = sin * driftSpeed,
                Size = size,
                Phase = phase,
                TwinkleRate = twinkleRate,
                BaseAlpha = baseAlpha,
                CurrentAlpha = ComputeTwinkleAlpha(baseAlpha, phase),
                Tone = tone,
                State = DustGrain.Drifting,
            };
        }
    }

    private void StepGrainDrift(
        ref DustGrain g,
        float speedDt,
        float clockPhase,
        float inset,
        float minX,
        float maxX,
        float minY,
        float maxY,
        bool hasCorners)
    {
        g.Phase += g.TwinkleRate * speedDt;
        if (g.Phase > MathF.Tau)
        {
            g.Phase -= MathF.Tau;
        }

        // Subtle per-grain harmonic curl so dust floats organically rather than moving in straight rails.
        // |curl| <= 0.24 rad, so 3rd-order Taylor sin/cos is accurate to < 1.4e-5 with zero trig calls.
        float curl = 0.24f * FastSin(clockPhase + g.Phase * 0.5f);
        float c2 = curl * curl;
        float s = curl * (1f - c2 * (1f / 6f));
        float c = 1f - c2 * 0.5f;
        float vx = g.DriftVx * c - g.DriftVy * s;
        float vy = g.DriftVx * s + g.DriftVy * c;

        float nx = g.HomeX + vx * speedDt;
        float ny = g.HomeY + vy * speedDt;

        if (nx < minX)
        {
            nx = minX + (minX - nx);
            g.DriftVx = MathF.Abs(g.DriftVx);
        }
        else if (nx > maxX)
        {
            nx = maxX - (nx - maxX);
            g.DriftVx = -MathF.Abs(g.DriftVx);
        }

        if (ny < minY)
        {
            ny = minY + (minY - ny);
            g.DriftVy = MathF.Abs(g.DriftVy);
        }
        else if (ny > maxY)
        {
            ny = maxY - (ny - maxY);
            g.DriftVy = -MathF.Abs(g.DriftVy);
        }

        if (hasCorners && !IsInsideRoundedBox(nx, ny, inset))
        {
            ClampInsideRoundedBox(ref nx, ref ny, inset);
            g.DriftVx = -g.DriftVx;
            g.DriftVy = -g.DriftVy;
        }

        g.HomeX = Math.Clamp(nx, minX, maxX);
        g.HomeY = Math.Clamp(ny, minY, maxY);
    }

    private bool IsInsideRoundedBox(float x, float y, float inset)
    {
        if (OutsideCorner(x, y, _tlRadius, _tlRadius, _tlRadius - inset, x < _tlRadius && y < _tlRadius))
        {
            return false;
        }
        if (OutsideCorner(x, y, _width - _trRadius, _trRadius, _trRadius - inset, x > _width - _trRadius && y < _trRadius))
        {
            return false;
        }
        if (OutsideCorner(x, y, _width - _brRadius, _height - _brRadius, _brRadius - inset, x > _width - _brRadius && y > _height - _brRadius))
        {
            return false;
        }
        if (OutsideCorner(x, y, _blRadius, _height - _blRadius, _blRadius - inset, x < _blRadius && y > _height - _blRadius))
        {
            return false;
        }
        return true;
    }

    private static bool OutsideCorner(float x, float y, float cx, float cy, float radius, bool inQuadrant)
    {
        if (!inQuadrant || radius <= 0.5f)
        {
            return false;
        }
        float dx = x - cx;
        float dy = y - cy;
        return dx * dx + dy * dy > radius * radius;
    }

    private void ClampInsideRoundedBox(ref float x, ref float y, float inset)
    {
        ProjectCorner(ref x, ref y, _tlRadius, _tlRadius, _tlRadius - inset, x < _tlRadius && y < _tlRadius);
        ProjectCorner(ref x, ref y, _width - _trRadius, _trRadius, _trRadius - inset, x > _width - _trRadius && y < _trRadius);
        ProjectCorner(ref x, ref y, _width - _brRadius, _height - _brRadius, _brRadius - inset, x > _width - _brRadius && y > _height - _brRadius);
        ProjectCorner(ref x, ref y, _blRadius, _height - _blRadius, _blRadius - inset, x < _blRadius && y > _height - _blRadius);
    }

    private static void ProjectCorner(ref float x, ref float y, float cx, float cy, float radius, bool inQuadrant)
    {
        if (!inQuadrant || radius <= 0.5f)
        {
            return;
        }
        float dx = x - cx;
        float dy = y - cy;
        float distSq = dx * dx + dy * dy;
        if (distSq <= radius * radius)
        {
            return;
        }
        float scale = radius / MathF.Sqrt(distSq);
        x = cx + dx * scale;
        y = cy + dy * scale;
    }

    private static float ComputeTwinkleAlpha(float baseAlpha, float phase)
    {
        float s = 0.5f + 0.5f * FastSin(phase);
        float twinkle = 0.16f + 0.84f * (s * s);
        return Math.Clamp(baseAlpha * twinkle, 0f, 1f);
    }

    private static float FastSin(float radians)
    {
        float scaled = radians * SinLutScale;
        int idx = (int)MathF.Floor(scaled);
        float frac = scaled - idx;
        int i0 = idx & SinLutMask;
        int i1 = (i0 + 1) & SinLutMask;
        float[] lut = s_sinLut;
        return lut[i0] + (lut[i1] - lut[i0]) * frac;
    }

    private static float[] BuildSinLut()
    {
        var lut = new float[SinLutSize];
        for (int i = 0; i < SinLutSize; i++)
        {
            lut[i] = MathF.Sin(i * (MathF.Tau / SinLutSize));
        }
        return lut;
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static float SmoothStep(float t) => t * t * (3f - 2f * t);

    private uint Next32()
    {
        uint s = _seed;
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        _seed = s;
        return s;
    }

    private float NextFloat() => (Next32() & 0x00FFFFFFu) / 16777216f;
}
