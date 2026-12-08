using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// The origin of a <see cref="GravityWell"/> shockwave, in logical pixels from the top-left of the grid.
/// </summary>
public sealed class GravityWellPulseEventArgs : EventArgs
{
    public GravityWellPulseEventArgs(Point origin) => Origin = origin;

    /// <summary>Where the shockwave started, in logical pixels from the top-left of the grid.</summary>
    public Point Origin { get; }
}

/// <summary>
/// Headless physics simulation of <see cref="GravityWell"/> (1:1 port of <c>TKCode.Arc.GravityWellSimulation</c>):
/// a critically damped gravitational well follows the pointer without overshooting; every tile follows the Gaussian
/// attraction &amp; depth field on its own underdamped spring (leaning in, shrinking, dimming, and sinking under
/// shallower neighbors); each pulse launches an expanding 900 px/s shockwave that kicks each tile outward once as
/// its front passes, dips its scale, and flashes its outer accent ring.
/// Positions are tile centers in logical pixels from the grid's top-left; time is in seconds.
/// </summary>
internal sealed class GravityWellSimulation
{
    /// <summary>Shockwave fronts travel at 900 px/s.</summary>
    public const double WaveSpeed = 900.0;

    /// <summary>At most four shockwaves are alive simultaneously; a fifth replaces the oldest.</summary>
    public const int MaxWaves = 4;

    // The well: critically damped at ω = 18/s (k = 324, c = 36), so it trails the pointer without overshooting.
    private const double WellStiffness = 324.0;
    private const double WellDamping = 36.0;

    // Each tile: underdamped (k = 210, c = 13, ζ ≈ 0.45), so fast sweeps leave a jelly wake.
    private const double TileStiffness = 210.0;
    private const double TileDamping = 13.0;

    // Field shaping: fraction of vector toward well, max scale shrink, max opacity dim at bottom of well.
    private const double Lean = 0.34;
    private const double Shrink = 0.44;
    private const double Dim = 0.36;

    // Below this depth a tile dims by less than half of one 8-bit level, so keep opacity exact 1.0.
    private const double OpaqueDepth = 0.005;

    // Exponential presence fade rate (1/s).
    private const double PresenceRate = 7.0;

    // Shockwave kick at origin: outward impulse velocity (px/s), scale dip velocity (1/s), ring flash & decay rate (1/s).
    private const double WaveKick = 700.0;
    private const double WaveDip = 3.2;
    private const double WaveRing = 1.35;
    private const double RingFadeRate = 4.5;

    private struct Wave
    {
        public double X;
        public double Y;
        public double Age;
        public int Remaining;
        public bool[] Hit;
    }

    private float[] _homeX = [];
    private float[] _homeY = [];
    private float[] _offsetX = [];
    private float[] _offsetY = [];
    private float[] _velocityX = [];
    private float[] _velocityY = [];
    private float[] _scale = [];
    private float[] _scaleVelocity = [];
    private float[] _depth = [];
    private float[] _ring = [];

    private readonly Wave[] _waves = new Wave[MaxWaves];
    private int _waveCount;

    private double _wellX;
    private double _wellY;
    private double _wellVelocityX;
    private double _wellVelocityY;
    private double _targetX;
    private double _targetY;
    private double _presence;
    private double _presenceTarget;
    private bool _placed;

    /// <summary>Influence reach of the gravitational well in px (default 150).</summary>
    public double Radius { get; set; } = 150.0;

    /// <summary>Pull strength multiplier, 0 to about 1.5 (default 1.0).</summary>
    public double Strength { get; set; } = 1.0;

    /// <summary>When false (reduced motion), tiles never translate or scale; shockwaves only flash their rings.</summary>
    public bool CanMove { get; set; } = true;

    public int Count { get; private set; }

    public double WellX => _wellX;

    public double WellY => _wellY;

    /// <summary>How present the well is: 0 when absent, 1 once faded in.</summary>
    public double Presence => _presence;

    public int WaveCount => _waveCount;

    public double OffsetX(int index) => _offsetX[index];

    public double OffsetY(int index) => _offsetY[index];

    public double Scale(int index) => _scale[index];

    /// <summary>How deep in the well a tile sits (0 to ~1.2); drives dimming and stacking order.</summary>
    public double Depth(int index) => _depth[index];

    /// <summary>Tile opacity: exactly 1.0 outside the well, dimming down to 1 - 0.36 * depth at the bottom.</summary>
    public double Opacity(int index) => _depth[index] < OpaqueDepth ? 1.0 : Math.Clamp(1.0 - Dim * _depth[index], 0.0, 1.0);

    /// <summary>Tile stacking order: 10 outside the well down to 1 at its bottom so deeper tiles slide under neighbors.</summary>
    public int ZIndex(int index) => Math.Clamp(10 - (int)Math.Round(9.0 * _depth[index], MidpointRounding.AwayFromZero), 1, 10);

    /// <summary>Shockwave ring brightness (0 to 1) around tile <paramref name="index"/>.</summary>
    public double Ring(int index) => _ring[index];

    public double HomeX(int index) => _homeX[index];

    public double HomeY(int index) => _homeY[index];

    /// <summary>
    /// Computes the column count for <paramref name="width"/> matching <c>GravityWellPanel.ColumnsFor</c>
    /// and CSS <c>repeat(auto-fill, minmax(minTileSize, 1fr))</c>.
    /// </summary>
    public static int ColumnsFor(double width, int columns, double minTileSize, double gap)
    {
        if (columns > 0)
        {
            return columns;
        }
        double minimum = Math.Max(1.0, minTileSize);
        if (!double.IsFinite(width))
        {
            return 1;
        }
        double safeGap = Math.Max(0.0, gap);
        return Math.Max(1, (int)Math.Floor((width + safeGap) / (minimum + safeGap)));
    }

    /// <summary>
    /// Sets tile resting centers. Preserves active motion when only positions change; a different tile count resets
    /// every tile to rest.
    /// </summary>
    public void SetTiles(ReadOnlySpan<double> centersX, ReadOnlySpan<double> centersY)
    {
        int count = Math.Min(centersX.Length, centersY.Length);
        if (count != Count)
        {
            Count = count;
            _homeX = new float[count];
            _homeY = new float[count];
            _offsetX = new float[count];
            _offsetY = new float[count];
            _velocityX = new float[count];
            _velocityY = new float[count];
            _scale = new float[count];
            _scaleVelocity = new float[count];
            _depth = new float[count];
            _ring = new float[count];
            Array.Fill(_scale, 1f);
            _waveCount = 0;
        }
        for (int i = 0; i < count; i++)
        {
            _homeX[i] = (float)centersX[i];
            _homeY[i] = (float)centersY[i];
        }
    }

    /// <summary>
    /// Aims the well target at (<paramref name="x"/>, <paramref name="y"/>) and raises presence toward 1.
    /// With <paramref name="snap"/> or on first placement, snaps the well immediately without travelling.
    /// </summary>
    public void Aim(double x, double y, bool snap)
    {
        _targetX = x;
        _targetY = y;
        if (snap || !_placed)
        {
            _wellX = x;
            _wellY = y;
            _wellVelocityX = 0.0;
            _wellVelocityY = 0.0;
            _placed = true;
        }
        _presenceTarget = 1.0;
    }

    /// <summary>Releases the well so its presence fades smoothly back to 0.</summary>
    public void Release() => _presenceTarget = 0.0;

    /// <summary>True when presence has faded below 0.02 so a new aim should snap to the entry point.</summary>
    public bool IsAbsent => _presence < 0.02;

    /// <summary>Launches an expanding shockwave from (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public void Pulse(double x, double y)
    {
        if (Count <= 0)
        {
            return;
        }
        if (_waveCount == MaxWaves)
        {
            Array.Copy(_waves, 1, _waves, 0, MaxWaves - 1);
            _waveCount--;
        }
        _waves[_waveCount++] = new Wave
        {
            X = x,
            Y = y,
            Age = 0.0,
            Remaining = Count,
            Hit = new bool[Count],
        };
    }

    /// <summary>Returns every tile to rest and drops active shockwaves.</summary>
    public void Rest(bool clearRings = false)
    {
        Array.Clear(_offsetX);
        Array.Clear(_offsetY);
        Array.Clear(_velocityX);
        Array.Clear(_velocityY);
        Array.Fill(_scale, 1f);
        Array.Clear(_scaleVelocity);
        Array.Clear(_depth);
        if (clearRings)
        {
            Array.Clear(_ring);
        }
        _waveCount = 0;
    }

    /// <summary>Advances the simulation by <paramref name="dt"/> seconds; returns true while any motion or fade continues.</summary>
    public bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 1.0 / 30.0);
        _wellVelocityX += ((_targetX - _wellX) * WellStiffness - _wellVelocityX * WellDamping) * dt;
        _wellVelocityY += ((_targetY - _wellY) * WellStiffness - _wellVelocityY * WellDamping) * dt;
        _wellX += _wellVelocityX * dt;
        _wellY += _wellVelocityY * dt;

        _presence += (_presenceTarget - _presence) * (1.0 - Math.Exp(-PresenceRate * dt));
        if (Math.Abs(_presenceTarget - _presence) < 0.002)
        {
            _presence = _presenceTarget;
        }

        bool moving = _presence != _presenceTarget
            || Math.Sqrt(Square(_targetX - _wellX) + Square(_targetY - _wellY)) > 0.1;

        for (int w = 0; w < _waveCount; w++)
        {
            _waves[w].Age += dt;
        }
        if (_waveCount > 0)
        {
            moving = true;
        }

        double radius = Math.Max(1.0, Radius);
        double spread = radius * radius;
        double strength = Math.Max(0.0, Strength);
        double ringFade = Math.Exp(-RingFadeRate * dt);

        for (int i = 0; i < Count; i++)
        {
            double homeX = _homeX[i];
            double homeY = _homeY[i];
            double toWellX = _wellX - homeX;
            double toWellY = _wellY - homeY;
            double distanceSquared = toWellX * toWellX + toWellY * toWellY;
            double pull = 0.0;
            double depth = 0.0;
            if (CanMove && _presence > 0.0)
            {
                pull = Math.Exp(-distanceSquared / (2.0 * spread)) * _presence * strength;
                depth = Math.Exp(-distanceSquared / spread) * _presence * Math.Min(1.2, strength);
            }
            double targetX = Lean * toWellX * pull;
            double targetY = Lean * toWellY * pull;
            double targetScale = 1.0 - Shrink * depth;
            _depth[i] = (float)depth;

            for (int w = 0; w < _waveCount; w++)
            {
                ref var wave = ref _waves[w];
                if (wave.Hit[i])
                {
                    continue;
                }
                double awayX = homeX - wave.X;
                double awayY = homeY - wave.Y;
                double distance = Math.Sqrt(awayX * awayX + awayY * awayY);
                if (CanMove && wave.Age * WaveSpeed < distance)
                {
                    continue;
                }
                wave.Hit[i] = true;
                wave.Remaining--;
                double falloff = Math.Exp(-distance / (3.2 * radius));
                if (CanMove)
                {
                    double safe = Math.Max(1.0, distance);
                    _velocityX[i] += (float)(awayX / safe * WaveKick * falloff);
                    _velocityY[i] += (float)(awayY / safe * WaveKick * falloff);
                    _scaleVelocity[i] -= (float)(WaveDip * falloff);
                }
                _ring[i] = (float)Math.Max(_ring[i], Math.Min(1.0, WaveRing * falloff));
            }

            if (CanMove)
            {
                _velocityX[i] += (float)(((targetX - _offsetX[i]) * TileStiffness - _velocityX[i] * TileDamping) * dt);
                _velocityY[i] += (float)(((targetY - _offsetY[i]) * TileStiffness - _velocityY[i] * TileDamping) * dt);
                _scaleVelocity[i] += (float)(((targetScale - _scale[i]) * TileStiffness - _scaleVelocity[i] * TileDamping) * dt);
                _offsetX[i] += (float)(_velocityX[i] * dt);
                _offsetY[i] += (float)(_velocityY[i] * dt);
                _scale[i] += (float)(_scaleVelocity[i] * dt);

                if (!moving && (Math.Abs(_velocityX[i]) + Math.Abs(_velocityY[i]) > 0.02
                                || Math.Abs(targetX - _offsetX[i]) + Math.Abs(targetY - _offsetY[i]) > 0.02
                                || Math.Abs(_scaleVelocity[i]) > 0.001
                                || Math.Abs(targetScale - _scale[i]) > 0.0005))
                {
                    moving = true;
                }
            }

            if (_ring[i] > 0f)
            {
                _ring[i] = _ring[i] < 0.01f ? 0f : (float)(_ring[i] * ringFade);
                if (_ring[i] > 0f)
                {
                    moving = true;
                }
            }
        }

        int kept = 0;
        for (int w = 0; w < _waveCount; w++)
        {
            if (_waves[w].Remaining > 0)
            {
                _waves[kept++] = _waves[w];
            }
        }
        for (int w = kept; w < _waveCount; w++)
        {
            _waves[w] = default;
        }
        _waveCount = kept;

        if (!moving && _presence == 0.0 && CanMove)
        {
            // Snap tiny sub-threshold residuals to exact rest so tiles land crisply in their slots.
            for (int i = 0; i < Count; i++)
            {
                _offsetX[i] = 0f;
                _offsetY[i] = 0f;
                _velocityX[i] = 0f;
                _velocityY[i] = 0f;
                _scale[i] = 1f;
                _scaleVelocity[i] = 0f;
                _depth[i] = 0f;
            }
        }

        return moving;
    }

    private static double Square(double value) => value * value;
}
