using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;
using AwAUI;

namespace AwA.Arc;

/// <summary>One sampled freehand point with normalized pen pressure (0..1, default 0.5).</summary>
public readonly record struct SignaturePoint(float X, float Y, float Pressure = 0.5f);

/// <summary>One completed freehand stroke stored by <see cref="SignaturePad"/>.</summary>
public sealed record SignatureStroke(
    IReadOnlyList<SignaturePoint> Points,
    float BaseWidth = 2.5f,
    bool HasPressure = false);

/// <summary>Portable, reflection-free signature stroke payload for import/export and read-only replay.</summary>
public sealed record SignatureData(
    float Width,
    float Height,
    float StrokeWidth,
    IReadOnlyList<SignatureStroke> Strokes);

/// <summary>
/// Pure-C#, zero-dependency SVG and PNG exporters for <see cref="SignatureData"/>.
/// Uses standard <see cref="ZLibStream"/> deflate and IEEE CRC32 for PNG encoding.
/// 100% NativeAOT and trimming safe.
/// </summary>
public static class SignatureExport
{
    private static readonly byte[] s_pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    /// <summary>Maps a base stroke width and normalized pen pressure (0..1) to an effective stroke width.</summary>
    public static float ComputeStrokeWidth(float baseWidth, float pressure, bool hasPressure)
    {
        float safeBase = Math.Max(0.5f, float.IsFinite(baseWidth) ? baseWidth : 2.5f);
        if (!hasPressure || !float.IsFinite(pressure))
        {
            return safeBase;
        }
        float clampedP = Math.Clamp(pressure, 0f, 1f);
        return Math.Clamp(safeBase * (0.35f + 1.30f * clampedP), 0.5f, safeBase * 2.2f);
    }

    /// <summary>Exports <paramref name="data"/> as a crisp standalone SVG document.</summary>
    public static string ToSvg(SignatureData data, string? strokeColor = null, string? backgroundColor = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        float w = Math.Max(1f, float.IsFinite(data.Width) ? data.Width : 420f);
        float h = Math.Max(1f, float.IsFinite(data.Height) ? data.Height : 160f);
        string ink = SecurityElement.Escape(string.IsNullOrWhiteSpace(strokeColor) ? "#111827" : strokeColor!.Trim());

        var sb = new StringBuilder(512);
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w:0.##}\" height=\"{h:0.##}\" viewBox=\"0 0 {w:0.##} {h:0.##}\" role=\"img\" aria-label=\"Signature\">");

        if (!string.IsNullOrWhiteSpace(backgroundColor))
        {
            string bg = SecurityElement.Escape(backgroundColor!.Trim());
            sb.Append(CultureInfo.InvariantCulture,
                $"<rect width=\"{w:0.##}\" height=\"{h:0.##}\" fill=\"{bg}\"/>");
        }

        var strokes = data.Strokes;
        for (int s = 0; s < strokes.Count; s++)
        {
            var stroke = strokes[s];
            var pts = stroke.Points;
            if (pts is null || pts.Count == 0)
            {
                continue;
            }

            float baseW = stroke.BaseWidth > 0f ? stroke.BaseWidth : data.StrokeWidth;
            if (pts.Count == 1)
            {
                float r = ComputeStrokeWidth(baseW, pts[0].Pressure, stroke.HasPressure) * 0.5f;
                sb.Append(CultureInfo.InvariantCulture,
                    $"<circle cx=\"{pts[0].X:0.##}\" cy=\"{pts[0].Y:0.##}\" r=\"{r:0.##}\" fill=\"{ink}\"/>");
                continue;
            }

            if (stroke.HasPressure)
            {
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    var a = pts[i];
                    var b = pts[i + 1];
                    float avgP = (a.Pressure + b.Pressure) * 0.5f;
                    float segW = ComputeStrokeWidth(baseW, avgP, hasPressure: true);
                    sb.Append(CultureInfo.InvariantCulture,
                        $"<line x1=\"{a.X:0.##}\" y1=\"{a.Y:0.##}\" x2=\"{b.X:0.##}\" y2=\"{b.Y:0.##}\" stroke=\"{ink}\" stroke-width=\"{segW:0.##}\" stroke-linecap=\"round\"/>");
                }
            }
            else
            {
                sb.Append("<path d=\"");
                sb.Append(CultureInfo.InvariantCulture, $"M {pts[0].X:0.##} {pts[0].Y:0.##}");
                if (pts.Count == 2)
                {
                    sb.Append(CultureInfo.InvariantCulture, $" L {pts[1].X:0.##} {pts[1].Y:0.##}");
                }
                else
                {
                    for (int i = 1; i < pts.Count - 1; i++)
                    {
                        var curr = pts[i];
                        var next = pts[i + 1];
                        float midX = (curr.X + next.X) * 0.5f;
                        float midY = (curr.Y + next.Y) * 0.5f;
                        sb.Append(CultureInfo.InvariantCulture, $" Q {curr.X:0.##} {curr.Y:0.##} {midX:0.##} {midY:0.##}");
                    }
                    var last = pts[pts.Count - 1];
                    sb.Append(CultureInfo.InvariantCulture, $" L {last.X:0.##} {last.Y:0.##}");
                }
                sb.Append(CultureInfo.InvariantCulture,
                    $"\" fill=\"none\" stroke=\"{ink}\" stroke-width=\"{Math.Max(0.5f, baseW):0.##}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");
            }
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    /// <summary>
    /// Rasterizes <paramref name="data"/> with anti-aliased SDF capsules and encodes a standard RGBA PNG byte array
    /// with zero external dependencies.
    /// </summary>
    public static byte[] ToPng(SignatureData data, Color? inkColor = null, Color? backgroundColor = null, int scale = 1)
    {
        ArgumentNullException.ThrowIfNull(data);
        int s = Math.Clamp(scale, 1, 4);
        int width = Math.Max(1, (int)MathF.Ceiling(Math.Max(1f, data.Width) * s));
        int height = Math.Max(1, (int)MathF.Ceiling(Math.Max(1f, data.Height) * s));

        byte[] pixels = new byte[width * height * 4];
        if (backgroundColor is { } bg && bg.A > 0f)
        {
            byte br = ToByte(bg.R);
            byte bgc = ToByte(bg.G);
            byte bb = ToByte(bg.B);
            byte ba = ToByte(bg.A);
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = br;
                pixels[i + 1] = bgc;
                pixels[i + 2] = bb;
                pixels[i + 3] = ba;
            }
        }

        Color ink = inkColor ?? new Color(17f / 255f, 24f / 255f, 39f / 255f, 1f);
        float inkR = Math.Clamp(ink.R, 0f, 1f);
        float inkG = Math.Clamp(ink.G, 0f, 1f);
        float inkB = Math.Clamp(ink.B, 0f, 1f);
        float inkA = Math.Clamp(ink.A, 0f, 1f);

        var strokes = data.Strokes;
        for (int si = 0; si < strokes.Count; si++)
        {
            var stroke = strokes[si];
            var pts = stroke.Points;
            if (pts is null || pts.Count == 0) continue;

            float baseW = stroke.BaseWidth > 0f ? stroke.BaseWidth : data.StrokeWidth;
            if (pts.Count == 1)
            {
                float r = ComputeStrokeWidth(baseW, pts[0].Pressure, stroke.HasPressure) * 0.5f * s;
                StampDisc(pixels, width, height, pts[0].X * s, pts[0].Y * s, r, inkR, inkG, inkB, inkA);
                continue;
            }

            for (int i = 0; i < pts.Count - 1; i++)
            {
                var a = pts[i];
                var b = pts[i + 1];
                float avgP = (a.Pressure + b.Pressure) * 0.5f;
                float r = ComputeStrokeWidth(baseW, avgP, stroke.HasPressure) * 0.5f * s;
                StampCapsule(pixels, width, height, a.X * s, a.Y * s, b.X * s, b.Y * s, r, inkR, inkG, inkB, inkA);
            }
        }

        return EncodeRgbaPng(pixels, width, height);
    }

    private static byte ToByte(float channel)
        => (byte)Math.Clamp((int)MathF.Round(channel * 255f), 0, 255);

    private static void StampDisc(byte[] pixels, int w, int h, float cx, float cy, float radius, float sr, float sg, float sb, float sa)
    {
        StampCapsule(pixels, w, h, cx, cy, cx, cy, radius, sr, sg, sb, sa);
    }

    private static void StampCapsule(
        byte[] pixels,
        int w,
        int h,
        float ax,
        float ay,
        float bx,
        float by,
        float radius,
        float sr,
        float sg,
        float sb,
        float sa)
    {
        float pad = radius + 1.25f;
        int minX = Math.Clamp((int)MathF.Floor(MathF.Min(ax, bx) - pad), 0, w - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling(MathF.Max(ax, bx) + pad), 0, w - 1);
        int minY = Math.Clamp((int)MathF.Floor(MathF.Min(ay, by) - pad), 0, h - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling(MathF.Max(ay, by) + pad), 0, h - 1);

        float vx = bx - ax;
        float vy = by - ay;
        float vv = vx * vx + vy * vy;

        for (int y = minY; y <= maxY; y++)
        {
            float py = y + 0.5f;
            int rowOffset = y * w * 4;
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f;
                float t = vv > 1e-6f ? Math.Clamp(((px - ax) * vx + (py - ay) * vy) / vv, 0f, 1f) : 0f;
                float dx = px - (ax + vx * t);
                float dy = py - (ay + vy * t);
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float coverage = Math.Clamp(radius + 0.5f - dist, 0f, 1f);
                if (coverage <= 0f) continue;

                float alpha = coverage * sa;
                int idx = rowOffset + x * 4;
                BlendPixel(pixels, idx, sr, sg, sb, alpha);
            }
        }
    }

    private static void BlendPixel(byte[] pixels, int idx, float sr, float sg, float sb, float sa)
    {
        float da = pixels[idx + 3] / 255f;
        float outA = sa + da * (1f - sa);
        if (outA <= 1e-6f)
        {
            pixels[idx] = 0;
            pixels[idx + 1] = 0;
            pixels[idx + 2] = 0;
            pixels[idx + 3] = 0;
            return;
        }
        float dr = pixels[idx] / 255f;
        float dg = pixels[idx + 1] / 255f;
        float db = pixels[idx + 2] / 255f;
        float outR = (sr * sa + dr * da * (1f - sa)) / outA;
        float outG = (sg * sa + dg * da * (1f - sa)) / outA;
        float outB = (sb * sa + db * da * (1f - sa)) / outA;

        pixels[idx] = (byte)Math.Clamp((int)MathF.Round(outR * 255f), 0, 255);
        pixels[idx + 1] = (byte)Math.Clamp((int)MathF.Round(outG * 255f), 0, 255);
        pixels[idx + 2] = (byte)Math.Clamp((int)MathF.Round(outB * 255f), 0, 255);
        pixels[idx + 3] = (byte)Math.Clamp((int)MathF.Round(outA * 255f), 0, 255);
    }

    private static byte[] EncodeRgbaPng(byte[] rgba, int width, int height)
    {
        using var output = new MemoryStream(rgba.Length / 4 + 128);
        output.Write(s_pngSignature);

        // IHDR
        Span<byte> ihdr = stackalloc byte[13];
        WriteBigEndianUInt32(ihdr[0..4], (uint)width);
        WriteBigEndianUInt32(ihdr[4..8], (uint)height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // color type: RGBA
        ihdr[10] = 0; // compression: deflate
        ihdr[11] = 0; // filter: adaptive (0 = None)
        ihdr[12] = 0; // interlace: none
        WriteChunk(output, "IHDR"u8, ihdr);

        // Compress filtered scanlines into IDAT using ZLibStream (RFC 1950)
        byte[] compressed;
        using (var zlibBuf = new MemoryStream())
        {
            using (var zlib = new ZLibStream(zlibBuf, CompressionLevel.Optimal, leaveOpen: true))
            {
                int rowBytes = width * 4;
                for (int y = 0; y < height; y++)
                {
                    zlib.WriteByte(0); // filter byte: None
                    zlib.Write(rgba, y * rowBytes, rowBytes);
                }
            }
            compressed = zlibBuf.ToArray();
        }
        WriteChunk(output, "IDAT"u8, compressed);

        // IEND
        WriteChunk(output, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        WriteBigEndianUInt32(lenBytes, (uint)data.Length);
        output.Write(lenBytes);
        output.Write(type);
        if (!data.IsEmpty)
        {
            output.Write(data);
        }
        uint crc = ComputeCrc32(type, data);
        Span<byte> crcBytes = stackalloc byte[4];
        WriteBigEndianUInt32(crcBytes, crc);
        output.Write(crcBytes);
    }

    private static void WriteBigEndianUInt32(Span<byte> dest, uint value)
    {
        dest[0] = (byte)(value >> 24);
        dest[1] = (byte)(value >> 16);
        dest[2] = (byte)(value >> 8);
        dest[3] = (byte)value;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
            }
            table[n] = c;
        }
        return table;
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        for (int i = 0; i < type.Length; i++)
        {
            crc = s_crcTable[(crc ^ type[i]) & 0xFF] ^ (crc >> 8);
        }
        for (int i = 0; i < data.Length; i++)
        {
            crc = s_crcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        }
        return crc ^ 0xFFFFFFFFu;
    }
}
