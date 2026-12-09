using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.GradientMesh;

/// <summary>Snapshot of one active gradient lobe handed to the rasterizer and PNG encoder.</summary>
public readonly record struct GradientMeshRenderPoint(
    float X,
    float Y,
    float Spread,
    float Opacity,
    Color Color,
    float LinR,
    float LinG,
    float LinB)
{
    public static GradientMeshRenderPoint Create(double x, double y, double spread, double opacity, Color color)
        => new(
            (float)x,
            (float)y,
            (float)Math.Max(0.001, spread),
            (float)Math.Clamp(opacity, 0.0, 1.0),
            color,
            GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(color.R)),
            GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(color.G)),
            GradientMeshMath.ToLinear(GradientMeshDefaults.ChannelByte(color.B)));
}

/// <summary>
/// Pure-managed linear-light elliptical smoothstep radial rasterizer, critically-damped spring integrator,
/// seamless 20-second Lissajous orbit evaluator, and deterministic triangular-PDF film grain synthesizer.
/// </summary>
public static class GradientMeshMath
{
    private const int SrgbLutSize = 4096;
    private const int SrgbLutMax = SrgbLutSize - 1;
    public const int GrainTileSize = 128;

    private static readonly float[] s_toLinear = BuildLinearLut();
    private static readonly byte[] s_toSrgb = BuildSrgbLut();
    private static readonly float[] s_grainMidtoneScale255 = BuildGrainMidtoneScaleLut();
    private static readonly float[] s_laneOffsets = BuildLaneOffsets();
    private static readonly Lazy<Bitmap> s_grainTileBitmap = new(BuildGrainTileBitmap, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Shared immutable 128×128 premultiplied RGBA8888 triangular-PDF film grain tile for 1:1 display-pixel overlay.</summary>
    public static Bitmap GrainTileBitmap => s_grainTileBitmap.Value;

    internal readonly record struct OrbitSpec(
        int Fx, int Fy, int Fs,
        double PhaseX, double PhaseY, double PhaseS,
        double AmpX, double AmpY, double AmpS);

    internal static readonly OrbitSpec[] Orbits =
    [
        new(1, 2, 1, 0.00, 0.70, 0.20, 0.065, 0.055, 0.060),
        new(2, 1, 1, 1.30, 2.40, 1.80, 0.060, 0.068, 0.055),
        new(1, 1, 2, 2.60, 0.40, 3.10, 0.070, 0.058, 0.050),
        new(2, 3, 1, 4.10, 1.90, 4.50, 0.052, 0.048, 0.060),
        new(3, 2, 2, 5.20, 3.60, 0.90, 0.048, 0.055, 0.050),
        new(1, 3, 1, 0.85, 5.00, 2.35, 0.055, 0.045, 0.055),
        new(3, 1, 2, 3.45, 2.85, 5.40, 0.050, 0.060, 0.050),
        new(2, 2, 1, 1.95, 4.45, 3.90, 0.058, 0.052, 0.060),
    ];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ToLinear(byte channel) => s_toLinear[channel];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte ToSrgb(float linear)
    {
        if (linear <= 0f) return 0;
        if (linear >= 1f) return 255;
        return s_toSrgb[(int)(linear * SrgbLutMax + 0.5f)];
    }

    /// <summary>Evaluates the periodic Lissajous offset and breathing scale at normalized loop <paramref name="phase"/> (0..1).</summary>
    public static void EvaluateOrbit(int orbitIndex, double phase, double driftWeight, out double ox, out double oy, out double scale)
    {
        if (driftWeight <= 1e-6)
        {
            ox = 0.0; oy = 0.0; scale = 1.0;
            return;
        }
        var spec = Orbits[(orbitIndex & 0x7FFFFFFF) % Orbits.Length];
        double theta = phase * (Math.PI * 2.0);
        ox = spec.AmpX * Math.Sin(spec.Fx * theta + spec.PhaseX) * driftWeight;
        oy = spec.AmpY * Math.Sin(spec.Fy * theta + spec.PhaseY) * driftWeight;
        scale = 1.0 + spec.AmpS * Math.Sin(spec.Fs * theta + spec.PhaseS) * driftWeight;
    }

    /// <summary>
    /// Exact closed-form critically-damped oscillator step (ζ = 1), unconditionally stable at any timestep with zero allocations.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CriticallyDampedStep(ref double value, ref double velocity, double target, double omega, double dt)
    {
        double e = Math.Exp(-omega * dt);
        double x0 = value - target;
        double c2 = velocity + omega * x0;
        double next = x0 + c2 * dt;
        value = target + e * next;
        velocity = e * (c2 - omega * next);
    }

    /// <summary>Deterministic triangular-PDF noise in [-1, 1] for analog film grain without grid artifacts.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float HashGrain(int x, int y)
    {
        uint h = unchecked((uint)(x * 374761393 + y * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        h ^= h >> 16;
        float a = (h & 0xFFFFu) * (1f / 65535f);
        float b = (h >> 16) * (1f / 65535f);
        return (a + b) - 1f;
    }

    /// <summary>Renders the multi-point linear-light mesh gradient directly into an <see cref="AwAUI.Graphics.Bitmap"/>.</summary>
    public static void RenderToBitmap(
        Bitmap bitmap,
        Color baseColor,
        ReadOnlySpan<GradientMeshRenderPoint> points,
        float grain)
        => RenderToBitmap(bitmap, baseColor, points, grain, rowScratch: null);

    /// <summary>
    /// Zero-allocation bitmap rasterizer reusing caller-owned <paramref name="rowScratch"/> (at least <c>bitmap.Width * 3</c> bytes).
    /// </summary>
    public static void RenderToBitmap(
        Bitmap bitmap,
        Color baseColor,
        ReadOnlySpan<GradientMeshRenderPoint> points,
        float grain,
        byte[]? rowScratch)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        int width = bitmap.Width;
        int height = bitmap.Height;
        if (width <= 0 || height <= 0) return;

        float baseR = ToLinear(GradientMeshDefaults.ChannelByte(baseColor.R));
        float baseG = ToLinear(GradientMeshDefaults.ChannelByte(baseColor.G));
        float baseB = ToLinear(GradientMeshDefaults.ChannelByte(baseColor.B));
        int count = points.Length;
        Span<float> invSpreads = count <= 32 ? stackalloc float[count] : new float[count];
        for (int i = 0; i < count; i++)
        {
            invSpreads[i] = 1f / MathF.Max(0.001f, points[i].Spread);
        }

        byte[] rowRgb = rowScratch is not null && rowScratch.Length >= width * 3
            ? rowScratch
            : new byte[width * 3];

        bool isBgra = bitmap.Format == PixelFormat.Bgra8888;
        for (int y = 0; y < height; y++)
        {
            RenderRowRgb24(rowRgb, 0, y, width, height, baseR, baseG, baseB, points, invSpreads, grain);
            var dst = bitmap.GetRow(y);
            int srcIdx = 0;
            int dstIdx = 0;
            if (isBgra)
            {
                for (int x = 0; x < width; x++)
                {
                    byte r = rowRgb[srcIdx++];
                    byte g = rowRgb[srcIdx++];
                    byte b = rowRgb[srcIdx++];
                    dst[dstIdx++] = b;
                    dst[dstIdx++] = g;
                    dst[dstIdx++] = r;
                    dst[dstIdx++] = 255;
                }
            }
            else
            {
                for (int x = 0; x < width; x++)
                {
                    dst[dstIdx++] = rowRgb[srcIdx++];
                    dst[dstIdx++] = rowRgb[srcIdx++];
                    dst[dstIdx++] = rowRgb[srcIdx++];
                    dst[dstIdx++] = 255;
                }
            }
        }
        bitmap.Invalidate();
    }

    /// <summary>Renders a single scanline into an RGB24 buffer using row-hoisted lobe culling and portable SIMD.</summary>
    public static void RenderRowRgb24(
        byte[] rowBuffer,
        int rowOffset,
        int y,
        int width,
        int height,
        float baseLinR,
        float baseLinG,
        float baseLinB,
        ReadOnlySpan<GradientMeshRenderPoint> points,
        ReadOnlySpan<float> invSpreads,
        float grain)
    {
        float invW = 1f / width;
        float v = (y + 0.5f) / height;
        int count = points.Length;
        bool applyGrain = grain > 0.001f;
        float grainAmp = grain * 0.14f;
        float grainUnitScale = grainAmp * (1f / 65535f);
        var lut = s_toSrgb;
        var midtone = s_grainMidtoneScale255;
        int dst = rowOffset;

        Span<float> rowX = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowInvS = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowDy2 = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowOp = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowR = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowG = count <= 32 ? stackalloc float[count] : new float[count];
        Span<float> rowB = count <= 32 ? stackalloc float[count] : new float[count];

        int active = 0;
        for (int i = 0; i < count; i++)
        {
            ref readonly var pt = ref points[i];
            float invS = invSpreads[i];
            float dy = (v - pt.Y) * invS;
            float dy2 = dy * dy;
            if (dy2 < 1f)
            {
                rowX[active] = pt.X;
                rowInvS[active] = invS;
                rowDy2[active] = dy2;
                rowOp[active] = pt.Opacity;
                rowR[active] = pt.LinR;
                rowG[active] = pt.LinG;
                rowB[active] = pt.LinB;
                active++;
            }
        }

        int x = 0;
        uint rowHash = unchecked((uint)(y * 668265263));
        int vecCount = Vector<float>.Count;

        if (Vector.IsHardwareAccelerated && width >= vecCount && vecCount <= 16)
        {
            Span<int> idxR = stackalloc int[16];
            Span<int> idxG = stackalloc int[16];
            Span<int> idxB = stackalloc int[16];

            var vZero = Vector<float>.Zero;
            var vOne = Vector<float>.One;
            var vTwo = new Vector<float>(2f);
            var vThree = new Vector<float>(3f);
            var vHalf = new Vector<float>(0.5f);
            var vLutMax = new Vector<float>(SrgbLutMax);
            var vBaseR = new Vector<float>(baseLinR);
            var vBaseG = new Vector<float>(baseLinG);
            var vBaseB = new Vector<float>(baseLinB);
            var vInvW = new Vector<float>(invW);
            var vU = (new Vector<float>(s_laneOffsets) + vHalf) * vInvW;
            var vStepU = new Vector<float>(vecCount * invW);
            int limit = width - vecCount;

            for (; x <= limit; x += vecCount)
            {
                var vR = vBaseR;
                var vG = vBaseG;
                var vB = vBaseB;

                for (int i = 0; i < active; i++)
                {
                    var vDx = (vU - new Vector<float>(rowX[i])) * new Vector<float>(rowInvS[i]);
                    var vD2 = vDx * vDx + new Vector<float>(rowDy2[i]);
                    var mask = Vector.LessThan(vD2, vOne);
                    if (mask == Vector<int>.Zero) continue;
                    var vD = Vector.SquareRoot(vD2);
                    var vW = (vOne - vD2 * (vThree - vTwo * vD)) * new Vector<float>(rowOp[i]);
                    vW = Vector.ConditionalSelect(mask, vW, vZero);
                    vR += (new Vector<float>(rowR[i]) - vR) * vW;
                    vG += (new Vector<float>(rowG[i]) - vG) * vW;
                    vB += (new Vector<float>(rowB[i]) - vB) * vW;
                }

                Vector.ConvertToInt32(Vector.Min(vOne, Vector.Max(vZero, vR)) * vLutMax + vHalf).CopyTo(idxR);
                Vector.ConvertToInt32(Vector.Min(vOne, Vector.Max(vZero, vG)) * vLutMax + vHalf).CopyTo(idxG);
                Vector.ConvertToInt32(Vector.Min(vOne, Vector.Max(vZero, vB)) * vLutMax + vHalf).CopyTo(idxB);

                if (!applyGrain)
                {
                    for (int k = 0; k < vecCount; k++)
                    {
                        rowBuffer[dst++] = lut[idxR[k]];
                        rowBuffer[dst++] = lut[idxG[k]];
                        rowBuffer[dst++] = lut[idxB[k]];
                    }
                }
                else
                {
                    uint hAcc = unchecked(rowHash + (uint)(x * 374761393));
                    for (int k = 0; k < vecCount; k++)
                    {
                        byte sr = lut[idxR[k]];
                        byte sg = lut[idxG[k]];
                        byte sb = lut[idxB[k]];
                        float n = HashGrainPreScaled(hAcc, grainUnitScale, grainAmp);
                        hAcc = unchecked(hAcc + 374761393u);
                        rowBuffer[dst++] = ApplyGrainByteFast(sr, n, midtone);
                        rowBuffer[dst++] = ApplyGrainByteFast(sg, n, midtone);
                        rowBuffer[dst++] = ApplyGrainByteFast(sb, n, midtone);
                    }
                }
                vU += vStepU;
            }
        }

        uint tailHash = unchecked(rowHash + (uint)(x * 374761393));
        for (; x < width; x++)
        {
            float u = (x + 0.5f) * invW;
            float r = baseLinR, g = baseLinG, b = baseLinB;

            for (int i = 0; i < active; i++)
            {
                float dx = (u - rowX[i]) * rowInvS[i];
                float d2 = dx * dx + rowDy2[i];
                if (d2 < 1f)
                {
                    float d = MathF.Sqrt(d2);
                    float w = (1f - d2 * (3f - 2f * d)) * rowOp[i];
                    r += (rowR[i] - r) * w;
                    g += (rowG[i] - g) * w;
                    b += (rowB[i] - b) * w;
                }
            }

            byte sr = lut[ClampLutIndex(r)];
            byte sg = lut[ClampLutIndex(g)];
            byte sb = lut[ClampLutIndex(b)];

            if (applyGrain)
            {
                float n = HashGrainPreScaled(tailHash, grainUnitScale, grainAmp);
                tailHash = unchecked(tailHash + 374761393u);
                sr = ApplyGrainByteFast(sr, n, midtone);
                sg = ApplyGrainByteFast(sg, n, midtone);
                sb = ApplyGrainByteFast(sb, n, midtone);
            }

            rowBuffer[dst++] = sr;
            rowBuffer[dst++] = sg;
            rowBuffer[dst++] = sb;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClampLutIndex(float linear)
    {
        if (linear <= 0f) return 0;
        if (linear >= 1f) return SrgbLutMax;
        return (int)(linear * SrgbLutMax + 0.5f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float HashGrainPreScaled(uint seed, float grainUnitScale, float grainAmp)
    {
        uint h = unchecked((seed ^ (seed >> 13)) * 1274126177u);
        h ^= h >> 16;
        return ((h & 0xFFFFu) + (h >> 16)) * grainUnitScale - grainAmp;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte ApplyGrainByteFast(byte channel, float signedDelta, float[] midtoneScale255)
    {
        float modulated = channel + signedDelta * midtoneScale255[channel];
        if (modulated <= 0f) return 0;
        if (modulated >= 255f) return 255;
        return (byte)(modulated + 0.5f);
    }

    private static float[] BuildGrainMidtoneScaleLut()
    {
        var lut = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float c = i * (1f / 255f);
            lut[i] = 255f * (0.55f + 0.45f * (1f - MathF.Abs(2f * c - 1f)));
        }
        return lut;
    }

    private static float[] BuildLaneOffsets()
    {
        var arr = new float[16];
        for (int i = 0; i < arr.Length; i++) arr[i] = i;
        return arr;
    }

    private static float[] BuildLinearLut()
    {
        var lut = new float[256];
        for (int i = 0; i < 256; i++)
        {
            double s = i / 255.0;
            lut[i] = (float)(s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4));
        }
        return lut;
    }

    private static byte[] BuildSrgbLut()
    {
        var lut = new byte[SrgbLutSize];
        for (int i = 0; i < SrgbLutSize; i++)
        {
            double l = i / (double)SrgbLutMax;
            double s = l <= 0.0031308 ? 12.92 * l : 1.055 * Math.Pow(l, 1.0 / 2.4) - 0.055;
            lut[i] = (byte)Math.Clamp(Math.Round(s * 255.0), 0, 255);
        }
        return lut;
    }

    private static Bitmap BuildGrainTileBitmap()
    {
        var bmp = new Bitmap(new PixelSize(GrainTileSize, GrainTileSize), PixelFormat.Rgba8888);
        for (int y = 0; y < GrainTileSize; y++)
        {
            var row = bmp.GetRow(y);
            int dst = 0;
            for (int x = 0; x < GrainTileSize; x++)
            {
                float n = HashGrain(x + 1013, y + 2029);
                float abs = MathF.Abs(n);
                byte alpha = (byte)Math.Clamp((int)(abs * 255f + 0.5f), 0, 255);
                byte premul = n >= 0f ? alpha : (byte)0;
                row[dst++] = premul;
                row[dst++] = premul;
                row[dst++] = premul;
                row[dst++] = alpha;
            }
        }
        bmp.Invalidate();
        return bmp;
    }
}
