using System;
using System.Buffers.Binary;
using System.IO;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Pure-C# zero-dependency RFC 2083 PNG encoder + compact 2D software rasterizer with built-in
/// 5x7 ASCII glyph rendering. Uses IEEE 802.3 CRC32 and RFC 1950 zlib stored blocks + Adler-32.
/// 100% NativeAOT and trimming safe with zero native library dependencies.
/// </summary>
internal sealed class ChartPngRasterizer
{
    private const int MaxStoredBlockSize = 65535;
    private static readonly byte[] s_pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] s_chunkIhdr = [(byte)'I', (byte)'H', (byte)'D', (byte)'R'];
    private static readonly byte[] s_chunkIdat = [(byte)'I', (byte)'D', (byte)'A', (byte)'T'];
    private static readonly byte[] s_chunkIend = [(byte)'I', (byte)'E', (byte)'N', (byte)'D'];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    private readonly byte[] _pixels; // RGBA32

    public int Width { get; }
    public int Height { get; }

    public ChartPngRasterizer(int width, int height, Color background)
    {
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        _pixels = new byte[checked(Width * Height * 4)];
        Clear(background);
    }

    public void Clear(Color color)
    {
        byte r = ToByte(color.R);
        byte g = ToByte(color.G);
        byte b = ToByte(color.B);
        byte a = ToByte(color.A);
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            _pixels[i] = r;
            _pixels[i + 1] = g;
            _pixels[i + 2] = b;
            _pixels[i + 3] = a;
        }
    }

    public void FillRect(float x, float y, float w, float h, Color color)
    {
        if (w <= 0f || h <= 0f || color.A <= 0.001f) return;
        int x0 = Math.Clamp((int)MathF.Floor(x), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h), 0, Height);
        for (int py = y0; py < y1; py++)
        {
            for (int px = x0; px < x1; px++)
            {
                BlendPixel(px, py, color, 1f);
            }
        }
    }

    public void FillRoundedRect(float x, float y, float w, float h, float radius, Color color)
    {
        if (w <= 0f || h <= 0f || color.A <= 0.001f) return;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(w, h) * 0.5f);
        if (r <= 0.25f)
        {
            FillRect(x, y, w, h, color);
            return;
        }

        int x0 = Math.Clamp((int)MathF.Floor(x - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h + 1f), 0, Height);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float cx = x + hw;
        float cy = y + hh;

        for (int py = y0; py < y1; py++)
        {
            float dy = MathF.Abs(py + 0.5f - cy) - (hh - r);
            for (int px = x0; px < x1; px++)
            {
                float dx = MathF.Abs(px + 0.5f - cx) - (hw - r);
                float ox = MathF.Max(dx, 0f);
                float oy = MathF.Max(dy, 0f);
                float dist = MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(dx, dy), 0f) - r;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f)
                {
                    BlendPixel(px, py, color, cov);
                }
            }
        }
    }

    public void StrokeRoundedRect(float x, float y, float w, float h, float radius, float strokeWidth, Color color)
    {
        if (w <= 0f || h <= 0f || strokeWidth <= 0f || color.A <= 0.001f) return;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(w, h) * 0.5f);
        float halfSw = strokeWidth * 0.5f;
        int x0 = Math.Clamp((int)MathF.Floor(x - halfSw - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y - halfSw - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w + halfSw + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h + halfSw + 1f), 0, Height);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float cx = x + hw;
        float cy = y + hh;

        for (int py = y0; py < y1; py++)
        {
            float dy = MathF.Abs(py + 0.5f - cy) - (hh - r);
            for (int px = x0; px < x1; px++)
            {
                float dx = MathF.Abs(px + 0.5f - cx) - (hw - r);
                float ox = MathF.Max(dx, 0f);
                float oy = MathF.Max(dy, 0f);
                float dist = MathF.Abs(MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(dx, dy), 0f) - r) - halfSw;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f)
                {
                    BlendPixel(px, py, color, cov);
                }
            }
        }
    }

    public void FillHorizontalGradientRect(float x, float y, float w, float h, float radius, Func<double, Color> colorAt)
    {
        if (w <= 0f || h <= 0f) return;
        float r = MathF.Min(MathF.Max(0f, radius), MathF.Min(w, h) * 0.5f);
        int x0 = Math.Clamp((int)MathF.Floor(x), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(y), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(x + w), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(y + h), 0, Height);
        float hw = w * 0.5f;
        float hh = h * 0.5f;
        float cx = x + hw;
        float cy = y + hh;

        for (int px = x0; px < x1; px++)
        {
            double t = Math.Clamp((px + 0.5f - x) / w, 0.0, 1.0);
            Color col = colorAt(t);
            if (col.A <= 0.001f) continue;
            float dx = MathF.Abs(px + 0.5f - cx) - (hw - r);
            float ox = MathF.Max(dx, 0f);
            for (int py = y0; py < y1; py++)
            {
                float cov = 1f;
                if (r > 0.25f)
                {
                    float dy = MathF.Abs(py + 0.5f - cy) - (hh - r);
                    float oy = MathF.Max(dy, 0f);
                    float dist = MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(dx, dy), 0f) - r;
                    cov = Math.Clamp(0.5f - dist, 0f, 1f);
                }
                if (cov > 0.004f)
                {
                    BlendPixel(px, py, col, cov);
                }
            }
        }
    }

    public void FillCircle(float cx, float cy, float radius, Color color)
    {
        if (radius <= 0f || color.A <= 0.001f) return;
        int x0 = Math.Clamp((int)MathF.Floor(cx - radius - 1f), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - radius - 1f), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + radius + 1f), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + radius + 1f), 0, Height);
        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float dist = MathF.Sqrt(dx * dx + dy * dy) - radius;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f)
                {
                    BlendPixel(px, py, color, cov);
                }
            }
        }
    }

    public void DrawLine(float x0, float y0, float x1, float y1, float strokeWidth, Color color, bool dashed = false)
    {
        if (strokeWidth <= 0f || color.A <= 0.001f) return;
        float vx = x1 - x0;
        float vy = y1 - y0;
        float lenSq = vx * vx + vy * vy;
        float half = strokeWidth * 0.5f;

        int minX = Math.Clamp((int)MathF.Floor(MathF.Min(x0, x1) - half - 1f), 0, Width);
        int minY = Math.Clamp((int)MathF.Floor(MathF.Min(y0, y1) - half - 1f), 0, Height);
        int maxX = Math.Clamp((int)MathF.Ceiling(MathF.Max(x0, x1) + half + 1f), 0, Width);
        int maxY = Math.Clamp((int)MathF.Ceiling(MathF.Max(y0, y1) + half + 1f), 0, Height);
        float len = lenSq > 1e-6f ? MathF.Sqrt(lenSq) : 0f;

        for (int py = minY; py < maxY; py++)
        {
            for (int px = minX; px < maxX; px++)
            {
                float wx = px + 0.5f - x0;
                float wy = py + 0.5f - y0;
                float t = lenSq > 1e-6f ? Math.Clamp((wx * vx + wy * vy) / lenSq, 0f, 1f) : 0f;
                if (dashed && len > 0f && (((t * len) % 8f) >= 4f)) continue;
                float dx = wx - t * vx;
                float dy = wy - t * vy;
                float dist = MathF.Sqrt(dx * dx + dy * dy) - half;
                float cov = Math.Clamp(0.5f - dist, 0f, 1f);
                if (cov > 0.004f)
                {
                    BlendPixel(px, py, color, cov);
                }
            }
        }
    }

    public void StrokeArc(float cx, float cy, float radius, double startRad, double sweepRad, float strokeWidth, Color color, bool roundCap = true)
    {
        if (radius <= 0f || strokeWidth <= 0f || Math.Abs(sweepRad) <= 1e-4 || color.A <= 0.001f) return;
        float half = strokeWidth * 0.5f;
        float outer = radius + half + 1f;
        int x0 = Math.Clamp((int)MathF.Floor(cx - outer), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - outer), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + outer), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + outer), 0, Height);

        double start = sweepRad >= 0 ? startRad : startRad + sweepRad;
        double span = Math.Min(Math.Abs(sweepRad), Math.PI * 2.0);
        double end = start + span;
        const double Tau = Math.PI * 2.0;

        float sx = cx + (float)Math.Cos(start) * radius;
        float sy = cy + (float)Math.Sin(start) * radius;
        float ex = cx + (float)Math.Cos(end) * radius;
        float ey = cy + (float)Math.Sin(end) * radius;

        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float r = MathF.Sqrt(dx * dx + dy * dy);
                float radialDist = MathF.Abs(r - radius) - half;
                if (radialDist > 1f) continue;

                double ang = Math.Atan2(dy, dx);
                double rel = ang - start;
                while (rel < 0.0) rel += Tau;
                while (rel >= Tau) rel -= Tau;

                float cov;
                if (rel <= span || span >= Tau - 1e-4)
                {
                    cov = Math.Clamp(0.5f - radialDist, 0f, 1f);
                }
                else if (roundCap)
                {
                    float ds = MathF.Sqrt((px + 0.5f - sx) * (px + 0.5f - sx) + (py + 0.5f - sy) * (py + 0.5f - sy)) - half;
                    float de = MathF.Sqrt((px + 0.5f - ex) * (px + 0.5f - ex) + (py + 0.5f - ey) * (py + 0.5f - ey)) - half;
                    cov = Math.Clamp(0.5f - MathF.Min(ds, de), 0f, 1f);
                }
                else
                {
                    cov = 0f;
                }

                if (cov > 0.004f)
                {
                    BlendPixel(px, py, color, cov);
                }
            }
        }
    }

    public void FillAnnularSector(float cx, float cy, float rInner, float rOuter, double startRad, double endRad, Color color)
    {
        double span = endRad - startRad;
        if (rOuter <= rInner || span <= 1e-4 || color.A <= 0.001f) return;
        float pad = rOuter + 1f;
        int x0 = Math.Clamp((int)MathF.Floor(cx - pad), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(cy - pad), 0, Height);
        int x1 = Math.Clamp((int)MathF.Ceiling(cx + pad), 0, Width);
        int y1 = Math.Clamp((int)MathF.Ceiling(cy + pad), 0, Height);
        const double Tau = Math.PI * 2.0;

        for (int py = y0; py < y1; py++)
        {
            float dy = py + 0.5f - cy;
            for (int px = x0; px < x1; px++)
            {
                float dx = px + 0.5f - cx;
                float r = MathF.Sqrt(dx * dx + dy * dy);
                float radialDist = MathF.Max(rInner - r, r - rOuter);
                if (radialDist > 1f) continue;

                double rel = Math.Atan2(dy, dx) - startRad;
                while (rel < 0.0) rel += Tau;
                while (rel >= Tau) rel -= Tau;

                if (rel <= span || span >= Tau - 1e-4)
                {
                    float cov = Math.Clamp(0.5f - radialDist, 0f, 1f);
                    if (cov > 0.004f)
                    {
                        BlendPixel(px, py, color, cov);
                    }
                }
            }
        }
    }

    public void FillPolygonVerticalSpan(ReadOnlySpan<float> xs, ReadOnlySpan<float> ys, Color color)
    {
        if (xs.Length < 3 || xs.Length != ys.Length || color.A <= 0.001f) return;
        float minX = xs[0], maxX = xs[0], minY = ys[0], maxY = ys[0];
        for (int i = 1; i < xs.Length; i++)
        {
            if (xs[i] < minX) minX = xs[i];
            if (xs[i] > maxX) maxX = xs[i];
            if (ys[i] < minY) minY = ys[i];
            if (ys[i] > maxY) maxY = ys[i];
        }

        int x0 = Math.Clamp((int)MathF.Floor(minX), 0, Width);
        int x1 = Math.Clamp((int)MathF.Ceiling(maxX), 0, Width);
        int y0 = Math.Clamp((int)MathF.Floor(minY), 0, Height);
        int y1 = Math.Clamp((int)MathF.Ceiling(maxY), 0, Height);

        for (int py = y0; py < y1; py++)
        {
            float cy = py + 0.5f;
            for (int px = x0; px < x1; px++)
            {
                float cx = px + 0.5f;
                bool inside = false;
                for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                {
                    float yi = ys[i], yj = ys[j];
                    if ((yi > cy) != (yj > cy))
                    {
                        float xCross = (xs[j] - xs[i]) * (cy - yi) / (yj - yi) + xs[i];
                        if (cx < xCross) inside = !inside;
                    }
                }
                if (inside)
                {
                    BlendPixel(px, py, color, 1f);
                }
            }
        }
    }

    /// <summary>Draws compact crisp 5x7 ASCII text (scales cleanly with integer factor).</summary>
    public void DrawText(string? text, float x, float y, Color color, int scale = 1, int align = 0)
    {
        if (string.IsNullOrEmpty(text) || color.A <= 0.001f) return;
        int s = Math.Max(1, scale);
        int advance = 6 * s;
        float totalW = text.Length * advance - s;
        float startX = align switch
        {
            1 => x - totalW * 0.5f,
            2 => x - totalW,
            _ => x,
        };
        int ox = (int)MathF.Round(startX);
        int oy = (int)MathF.Round(y);

        for (int i = 0; i < text.Length; i++)
        {
            byte[] glyph = GetGlyph(text[i]);
            int gx = ox + i * advance;
            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                if (bits == 0) continue;
                for (int col = 0; col < 5; col++)
                {
                    if ((bits & (1 << (4 - col))) == 0) continue;
                    int px0 = gx + col * s;
                    int py0 = oy + row * s;
                    for (int dy = 0; dy < s; dy++)
                    {
                        int py = py0 + dy;
                        if ((uint)py >= (uint)Height) continue;
                        for (int dx = 0; dx < s; dx++)
                        {
                            int px = px0 + dx;
                            if ((uint)px >= (uint)Width) continue;
                            BlendPixel(px, py, color, 1f);
                        }
                    }
                }
            }
        }
    }

    public byte[] ToPngBytes()
    {
        int stride = checked(Width * 4);
        int rawScanlineStride = 1 + stride;
        int rawLen = checked(rawScanlineStride * Height);
        var raw = new byte[rawLen];
        for (int y = 0; y < Height; y++)
        {
            int dst = y * rawScanlineStride;
            raw[dst] = 0; // Filter: None
            _pixels.AsSpan(y * stride, stride).CopyTo(raw.AsSpan(dst + 1, stride));
        }

        int blockCount = Math.Max(1, (rawLen + MaxStoredBlockSize - 1) / MaxStoredBlockSize);
        var zlib = new byte[2 + rawLen + blockCount * 5 + 4];
        int pos = 0;
        zlib[pos++] = 0x78; // CMF: CM=8, CINFO=7
        zlib[pos++] = 0x01; // FLG: (0x7801 % 31 == 0)

        int remaining = rawLen;
        int srcOffset = 0;
        while (true)
        {
            int chunk = Math.Min(remaining, MaxStoredBlockSize);
            remaining -= chunk;
            bool isFinal = remaining == 0;
            zlib[pos++] = isFinal ? (byte)0x01 : (byte)0x00;
            ushort len = (ushort)chunk;
            ushort nlen = (ushort)~len;
            zlib[pos++] = (byte)(len & 0xFF);
            zlib[pos++] = (byte)(len >> 8);
            zlib[pos++] = (byte)(nlen & 0xFF);
            zlib[pos++] = (byte)(nlen >> 8);
            if (chunk > 0)
            {
                raw.AsSpan(srcOffset, chunk).CopyTo(zlib.AsSpan(pos, chunk));
                pos += chunk;
                srcOffset += chunk;
            }
            if (isFinal) break;
        }

        BinaryPrimitives.WriteUInt32BigEndian(zlib.AsSpan(pos, 4), ComputeAdler32(raw));
        pos += 4;

        var png = new byte[s_pngSignature.Length + (12 + 13) + (12 + pos) + 12];
        using var ms = new MemoryStream(png, writable: true);
        ms.Write(s_pngSignature);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)Height);
        ihdr[8] = 8; // Bit depth
        ihdr[9] = 6; // RGBA32
        ihdr[10] = 0;
        ihdr[11] = 0;
        ihdr[12] = 0;
        WriteChunk(ms, s_chunkIhdr, ihdr);
        WriteChunk(ms, s_chunkIdat, zlib.AsSpan(0, pos));
        WriteChunk(ms, s_chunkIend, ReadOnlySpan<byte>.Empty);
        return png;
    }

    private void BlendPixel(int px, int py, Color src, float coverage)
    {
        float sa = Math.Clamp(src.A * coverage, 0f, 1f);
        if (sa <= 0.001f) return;
        int i = (py * Width + px) * 4;
        float dr = _pixels[i] / 255f;
        float dg = _pixels[i + 1] / 255f;
        float db = _pixels[i + 2] / 255f;
        float da = _pixels[i + 3] / 255f;

        float outA = sa + da * (1f - sa);
        if (outA <= 0.0001f) return;
        float r = (src.R * sa + dr * da * (1f - sa)) / outA;
        float g = (src.G * sa + dg * da * (1f - sa)) / outA;
        float b = (src.B * sa + db * da * (1f - sa)) / outA;

        _pixels[i] = ToByte(r);
        _pixels[i + 1] = ToByte(g);
        _pixels[i + 2] = ToByte(b);
        _pixels[i + 3] = ToByte(outA);
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);

    private static void WriteChunk(Stream stream, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> buf4 = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf4, (uint)data.Length);
        stream.Write(buf4);
        stream.Write(type);
        if (!data.IsEmpty) stream.Write(data);

        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, type);
        crc = UpdateCrc(crc, data);
        BinaryPrimitives.WriteUInt32BigEndian(buf4, crc ^ 0xFFFFFFFFu);
        stream.Write(buf4);
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }
            table[n] = c;
        }
        return table;
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < data.Length; i++)
        {
            crc = s_crcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        }
        return crc;
    }

    private static uint ComputeAdler32(ReadOnlySpan<byte> data)
    {
        const uint Mod = 65521;
        uint s1 = 1;
        uint s2 = 0;
        for (int i = 0; i < data.Length; i++)
        {
            s1 += data[i];
            if (s1 >= Mod) s1 -= Mod;
            s2 += s1;
            if (s2 >= Mod) s2 -= Mod;
        }
        return (s2 << 16) | s1;
    }

    private static readonly byte[] s_blankGlyph = [0, 0, 0, 0, 0, 0, 0];

    private static byte[] GetGlyph(char ch) => char.ToUpperInvariant(ch) switch
    {
        'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
        'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        'J' => [0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C],
        'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        'N' => [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
        'O' => [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'P' => [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
        'Q' => [0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D],
        'R' => [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
        'S' => [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
        'T' => [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
        'U' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        'V' => [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
        'W' => [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
        'X' => [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
        'Y' => [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
        'Z' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
        '0' => [0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E],
        '1' => [0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E],
        '2' => [0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F],
        '3' => [0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E],
        '4' => [0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02],
        '5' => [0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E],
        '6' => [0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E],
        '7' => [0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08],
        '8' => [0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E],
        '9' => [0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C],
        '-' or '−' => [0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00],
        '+' => [0x00, 0x04, 0x04, 0x1F, 0x04, 0x04, 0x00],
        '.' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C],
        ',' => [0x00, 0x00, 0x00, 0x00, 0x04, 0x04, 0x08],
        ':' => [0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00],
        '/' => [0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10],
        '%' => [0x19, 0x19, 0x02, 0x04, 0x08, 0x13, 0x13],
        '(' => [0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02],
        ')' => [0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08],
        '°' => [0x0C, 0x12, 0x12, 0x0C, 0x00, 0x00, 0x00],
        _ => s_blankGlyph,
    };
}
