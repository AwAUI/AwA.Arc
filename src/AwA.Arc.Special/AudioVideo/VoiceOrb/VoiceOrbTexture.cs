using System;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// The orb's body as pixels: a square texture (about one texel per 2 px, bilinearly smoothed when drawn) of a two-tint
/// domain-warped fluid marble with sphere limb shading, Fresnel inner rim, soft upper-left specular spot, thinking band,
/// and centre swirl. Computed on the CPU into a reused buffer (zero per-frame allocations) and drawn clipped to the
/// 96-point Catmull-Rom outline geometry so the silhouette stays crisp.
/// </summary>
internal sealed class VoiceOrbTexture
{
    /// <summary>The texture covers ±<see cref="Extent"/> mean radii around the centre (the swell never passes it).</summary>
    public const double Extent = 1.16;

    private static readonly byte[] s_perm = BuildPermutation();

    private int[] _pixels = [];
    private float[] _ux = [];
    private float[] _uy = [];
    private float[] _falloff = [];
    private float[] _angle = [];
    private float[] _limb = [];
    private float[] _fresnel = [];
    private float[] _specular = [];
    private float[] _bandRadial = [];
    private bool[] _inside = [];

    // exp(-(δ/0.63)²) for the band's angular profile, δ in [-π, π].
    private const int BandTableSize = 1024;
    private static readonly float[] s_bandAngular = BuildBandTable();

    /// <summary>The texture's side in texels.</summary>
    public int Side { get; private set; }

    /// <summary>The last frame's pixels (premultiplied BGRA8888 little-endian, row-major; texels outside reach stay 0).</summary>
    public int[] Pixels => _pixels;

    /// <summary>The texture side for an orb of <paramref name="size"/> DIP: one texel per ~2.8 DIP, 32 to 112.</summary>
    public static int SideFor(double size) => Math.Clamp((int)Math.Ceiling(size * 0.36), 32, 112);

    /// <summary>Resizes buffers when <paramref name="side"/> changed and precomputes per-texel radial geometry.</summary>
    public void Ensure(int side)
    {
        if (side == Side)
        {
            return;
        }
        Side = side;
        int n = side * side;
        _pixels = new int[n];
        _ux = new float[n];
        _uy = new float[n];
        _falloff = new float[n];
        _angle = new float[n];
        _limb = new float[n];
        _fresnel = new float[n];
        _specular = new float[n];
        _bandRadial = new float[n];
        _inside = new bool[n];
        double step = 2.0 * Extent / side;
        for (int y = 0; y < side; y++)
        {
            double uy = -Extent + (y + 0.5) * step;
            for (int x = 0; x < side; x++)
            {
                double ux = -Extent + (x + 0.5) * step;
                int i = y * side + x;
                double r = Math.Sqrt(ux * ux + uy * uy);
                double rc = Math.Min(r, 1.0);
                _ux[i] = (float)ux;
                _uy[i] = (float)uy;
                _falloff[i] = (float)((1.0 - rc) * (1.0 - rc));
                _angle[i] = (float)Math.Atan2(uy, ux);
                _limb[i] = (float)(rc * rc);
                double fd = (rc - 0.93) / 0.06;
                _fresnel[i] = (float)Math.Exp(-fd * fd);
                double sx = ux + 0.38;
                double sy = uy + 0.42;
                _specular[i] = (float)Math.Exp(-(sx * sx + sy * sy) / 0.16);
                double rd = (rc - 0.86) / 0.17;
                _bandRadial[i] = r > 0.35 ? (float)Math.Exp(-rd * rd) : 0f;
                // Keep one texel margin beyond Extent so bilinear filtering at the outline stays clean.
                _inside[i] = r <= Extent + step;
            }
        }
    }

    /// <summary>Colors and finish for one theme and tint (rebuilt only when they change).</summary>
    public readonly record struct Palette(
        Color Dark,
        Color Light,
        Color Band,
        Color Highlight,
        double Limb,
        double Fresnel,
        double Specular);

    /// <summary>Renders the marble body into <see cref="Pixels"/> for the current <paramref name="model"/>.</summary>
    public void Render(VoiceOrbModel model, in Palette palette)
    {
        int side = Side;
        if (side == 0)
        {
            return;
        }
        double flow = model.Flow;
        double twist = model.Twist;
        double band = model.BandStrength;
        double bandAngle = model.BandAngle;
        double saturation = model.SaturationFactor;
        double glow = 0.12 * band;
        double dr = palette.Dark.R;
        double dg = palette.Dark.G;
        double db = palette.Dark.B;
        double lr = palette.Light.R;
        double lg = palette.Light.G;
        double lb = palette.Light.B;
        double br = palette.Band.R;
        double bg = palette.Band.G;
        double bb = palette.Band.B;
        double hr = palette.Highlight.R;
        double hg = palette.Highlight.G;
        double hb = palette.Highlight.B;
        double limbK = palette.Limb;
        double fresnelK = palette.Fresnel;
        double specularK = palette.Specular;

        double spin = 0.07 * flow;
        double driftX = 0.11 * flow;
        double driftY = -0.07 * flow;
        double w1y = 9.2 + 0.13 * flow;
        double w2x = 8.3 - 0.1 * flow;
        bool swirl = Math.Abs(twist) > 0.002;
        double cs = Math.Cos(spin);
        double ss = Math.Sin(spin);
        bool drawBand = band > 0.002;
        double bandWeight = 0.9 * band;
        double tableScale = BandTableSize / (2.0 * Math.PI);
        bool muted = saturation < 0.999;
        double dim = 0.9 + 0.1 * saturation;
        int n = side * side;
        int[] pixels = _pixels;

        for (int i = 0; i < n; i++)
        {
            if (!_inside[i])
            {
                continue;
            }
            double ux = _ux[i];
            double uy = _uy[i];
            double ct = cs;
            double st = ss;
            if (swirl)
            {
                double turn = twist * _falloff[i] + spin;
                ct = Math.Cos(turn);
                st = Math.Sin(turn);
            }
            double qx = ux * ct - uy * st + driftX;
            double qy = ux * st + uy * ct + driftY;

            // Domain warp: two noise fields displace the third to produce folded marble veins.
            double w1 = Noise(qx + 1.7, qy + w1y);
            double w2 = Noise(qx + w2x, qy + 2.8);
            double m = Noise(qx * 1.3 + 1.3 * w1, qy * 1.3 + 1.3 * w2);

            double stripe = SmoothStep(-0.5, 0.55, m);
            double t = 0.1 + 0.9 * stripe * stripe * (0.6 + 0.4 * stripe);
            double cr = dr + (lr - dr) * t;
            double cg = dg + (lg - dg) * t;
            double cb = db + (lb - db) * t;

            // Thinking lifts the whole body toward the light tint.
            cr += (lr - cr) * glow;
            cg += (lg - cg) * glow;
            cb += (lb - cb) * glow;

            // Sphere limb shading and Fresnel inner rim.
            double shade = 1.0 - limbK * _limb[i];
            cr *= shade;
            cg *= shade;
            cb *= shade;

            double fresnel = fresnelK * _fresnel[i];
            cr += (lr - cr) * fresnel;
            cg += (lg - cg) * fresnel;
            cb += (lb - cb) * fresnel;

            // Upper-left soft optical specular spot.
            double spec = specularK * _specular[i];
            cr += (hr - cr) * spec;
            cg += (hg - cg) * spec;
            cb += (hb - cb) * spec;

            // Thinking band: bright arc just inside the rim (half width ≈ 60°).
            if (drawBand && _bandRadial[i] > 0f)
            {
                double delta = _angle[i] - bandAngle;
                delta -= 2.0 * Math.PI * Math.Floor((delta + Math.PI) / (2.0 * Math.PI));
                int slot = (int)((delta + Math.PI) * tableScale);
                double weight = bandWeight * s_bandAngular[Math.Clamp(slot, 0, BandTableSize - 1)] * _bandRadial[i];
                cr += (br - cr) * weight;
                cg += (bg - cg) * weight;
                cb += (bb - cb) * weight;
            }

            // Muted: color drains toward gray and dims slightly.
            if (muted)
            {
                double luma = 0.2126 * cr + 0.7152 * cg + 0.0722 * cb;
                cr = (luma + (cr - luma) * saturation) * dim;
                cg = (luma + (cg - luma) * saturation) * dim;
                cb = (luma + (cb - luma) * saturation) * dim;
            }

            pixels[i] = PackBgra(cr, cg, cb);
        }
    }

    /// <summary>Copies <see cref="Pixels"/> into a <see cref="PixelFormat.Bgra8888"/> AwAUI <see cref="Bitmap"/>.</summary>
    public void CopyToBitmap(Bitmap bitmap)
    {
        int side = Side;
        if (side == 0 || bitmap.Width != side || bitmap.Height != side)
        {
            return;
        }
        int rowBytes = side * 4;
        for (int y = 0; y < side; y++)
        {
            var src = MemoryMarshal.AsBytes(_pixels.AsSpan(y * side, side)).Slice(0, rowBytes);
            src.CopyTo(bitmap.GetRow(y));
        }
        bitmap.Invalidate();
    }

    private static float[] BuildBandTable()
    {
        var table = new float[BandTableSize];
        for (int i = 0; i < BandTableSize; i++)
        {
            double delta = (i + 0.5) / BandTableSize * 2.0 * Math.PI - Math.PI;
            double ad = delta / 0.63;
            table[i] = (float)Math.Exp(-ad * ad);
        }
        return table;
    }

    private static int PackBgra(double r, double g, double b)
    {
        int ri = (int)(Math.Clamp(r, 0.0, 1.0) * 255.0 + 0.5);
        int gi = (int)(Math.Clamp(g, 0.0, 1.0) * 255.0 + 0.5);
        int bi = (int)(Math.Clamp(b, 0.0, 1.0) * 255.0 + 0.5);
        return unchecked((int)(0xFF000000u | ((uint)ri << 16) | ((uint)gi << 8) | (uint)bi));
    }

    private static double SmoothStep(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>2D gradient noise (Perlin), roughly −0.7 to 0.7.</summary>
    internal static double Noise(double x, double y)
    {
        double xf = Math.Floor(x);
        double yf = Math.Floor(y);
        int xi = (int)xf & 255;
        int yi = (int)yf & 255;
        x -= xf;
        y -= yf;
        double u = x * x * x * (x * (x * 6.0 - 15.0) + 10.0);
        double v = y * y * y * (y * (y * 6.0 - 15.0) + 10.0);
        byte[] p = s_perm;
        int aa = p[p[xi] + yi];
        int ab = p[p[xi] + yi + 1];
        int ba = p[p[xi + 1] + yi];
        int bb = p[p[xi + 1] + yi + 1];
        double x1 = Lerp(Grad(aa, x, y), Grad(ba, x - 1.0, y), u);
        double x2 = Lerp(Grad(ab, x, y - 1.0), Grad(bb, x - 1.0, y - 1.0), u);
        return Lerp(x1, x2, v);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static double Grad(int hash, double x, double y) => (hash & 7) switch
    {
        0 => x + y,
        1 => -x + y,
        2 => x - y,
        3 => -x - y,
        4 => x,
        5 => -x,
        6 => y,
        _ => -y,
    };

    private static byte[] BuildPermutation()
    {
        var source = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            source[i] = (byte)i;
        }
        uint state = 0x2545F491u;
        for (int i = 255; i > 0; i--)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            int j = (int)(state % (uint)(i + 1));
            (source[i], source[j]) = (source[j], source[i]);
        }
        var perm = new byte[512 + 2];
        for (int i = 0; i < perm.Length; i++)
        {
            perm[i] = source[i & 255];
        }
        return perm;
    }
}
