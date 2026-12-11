using System;
using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>
/// Land and sea Fibonacci lattice dots for <see cref="RevenueGlobe"/> (1:1 port of
/// <c>TKCode.Arc/Blocks/Showpieces/RevenueGlobe/RevenueGlobeLand.cs</c>).
/// <para>
/// Unit vectors stored as packed (x, y, z) float triples (z is north pole, x points at 0° longitude),
/// sampled from the embedded Natural Earth 1:110m <c>LNDM</c> land bit-mask (public domain).
/// </para>
/// </summary>
public sealed class RevenueGlobeLand
{
    /// <summary>Default land lattice size (nearest neighbours ~1.7° apart).</summary>
    public const int DefaultLandLattice = 12800;

    /// <summary>Default ocean lattice size (nearest neighbours ~4.25° apart).</summary>
    public const int DefaultOceanLattice = 2050;

    internal const string MaskResourceName = "AwA.Arc.Blocks.RevenueGlobe.LandMask";

    private static RevenueGlobeLand? s_default;
    private readonly float[] _land;
    private readonly float[] _ocean;

    private RevenueGlobeLand(float[] land, float[] ocean)
    {
        _land = land;
        _ocean = ocean;
    }

    /// <summary>Built-in Natural Earth 1:110m land/sea dot lattices (12,800 land / 2,050 sea).</summary>
    public static RevenueGlobeLand Default => s_default ??= Sample(DefaultLandLattice, DefaultOceanLattice);

    /// <summary>Samples the built-in Natural Earth land mask at custom Fibonacci lattice densities.</summary>
    public static RevenueGlobeLand Sample(int landLattice, int oceanLattice)
    {
        using var stream = typeof(RevenueGlobeLand).Assembly.GetManifestResourceStream(MaskResourceName);
        if (stream is null)
        {
            return new RevenueGlobeLand([], []);
        }
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return FromMask(bytes, Math.Max(0, landLattice), Math.Max(0, oceanLattice));
    }

    /// <summary>Land dots as packed (x, y, z) unit vector triples.</summary>
    public ReadOnlyMemory<float> LandPoints => _land;

    /// <summary>Ocean dots as packed (x, y, z) unit vector triples.</summary>
    public ReadOnlyMemory<float> OceanPoints => _ocean;

    /// <summary>Number of land dots.</summary>
    public int LandCount => _land.Length / 3;

    /// <summary>Number of ocean dots.</summary>
    public int OceanCount => _ocean.Length / 3;

    internal float[] LandRaw => _land;
    internal float[] OceanRaw => _ocean;

    /// <summary>Creates a custom land/sea lattice from caller-supplied (x, y, z) unit vector triples.</summary>
    public static RevenueGlobeLand FromPoints(float[] land, float[] ocean)
    {
        ArgumentNullException.ThrowIfNull(land);
        ArgumentNullException.ThrowIfNull(ocean);
        if (land.Length % 3 != 0 || ocean.Length % 3 != 0)
        {
            throw new ArgumentException("Points must be packed x, y, z triples.");
        }
        return new RevenueGlobeLand((float[])land.Clone(), (float[])ocean.Clone());
    }

    /// <summary>Samples an <c>LNDM</c> land bit-mask onto Fibonacci lattices.</summary>
    public static RevenueGlobeLand FromMask(ReadOnlySpan<byte> mask, int landLattice = DefaultLandLattice, int oceanLattice = DefaultOceanLattice)
    {
        var grid = new RevenueGlobeLandMask(mask);
        return new RevenueGlobeLand(SampleGrid(in grid, landLattice, keepLand: true), SampleGrid(in grid, oceanLattice, keepLand: false));
    }

    /// <summary>The i-th point on an n-point Fibonacci (golden angle) spherical lattice.</summary>
    internal static (double X, double Y, double Z) LatticePoint(int i, int n)
    {
        double goldenAngle = Math.PI * (3.0 - Math.Sqrt(5.0));
        double z = 1.0 - (2.0 * i + 1.0) / n;
        double r = Math.Sqrt(Math.Max(0.0, 1.0 - z * z));
        double phi = i * goldenAngle;
        return (r * Math.Cos(phi), r * Math.Sin(phi), z);
    }

    private static float[] SampleGrid(in RevenueGlobeLandMask grid, int n, bool keepLand)
    {
        var points = new List<float>(n);
        for (int i = 0; i < n; i++)
        {
            var (x, y, z) = LatticePoint(i, n);
            double lat = Math.Asin(Math.Clamp(z, -1.0, 1.0)) * (180.0 / Math.PI);
            double lon = Math.Atan2(y, x) * (180.0 / Math.PI);
            if (grid.IsLand(lat, lon) == keepLand)
            {
                points.Add((float)x);
                points.Add((float)y);
                points.Add((float)z);
            }
        }
        return points.ToArray();
    }
}

internal readonly ref struct RevenueGlobeLandMask
{
    private readonly ReadOnlySpan<byte> _bits;
    private readonly int _k;
    private readonly int _columns;
    private readonly int _rows;
    private readonly int _rowBytes;

    public RevenueGlobeLandMask(ReadOnlySpan<byte> data)
    {
        if (data.Length < 5 || data[0] != (byte)'L' || data[1] != (byte)'N' || data[2] != (byte)'D' || data[3] != (byte)'M')
        {
            _bits = default;
            _k = 0;
            _columns = 0;
            _rows = 0;
            _rowBytes = 0;
            return;
        }
        _k = data[4];
        _columns = 360 * _k;
        _rows = 180 * _k;
        _rowBytes = (_columns + 7) >> 3;
        _bits = data.Slice(5);
    }

    public bool IsLand(double latDeg, double lonDeg)
    {
        if (_k <= 0 || _bits.IsEmpty) return false;
        int row = Math.Clamp((int)Math.Floor((90.0 - latDeg) * _k), 0, _rows - 1);
        double wrappedLon = ((lonDeg + 180.0) % 360.0 + 360.0) % 360.0;
        int col = Math.Clamp((int)Math.Floor(wrappedLon * _k), 0, _columns - 1);
        int byteIdx = row * _rowBytes + (col >> 3);
        if ((uint)byteIdx >= (uint)_bits.Length) return false;
        return (_bits[byteIdx] & (1 << (col & 7))) != 0;
    }
}
