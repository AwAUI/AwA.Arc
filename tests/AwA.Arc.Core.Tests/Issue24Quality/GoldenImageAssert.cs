using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using AwA.Arc;
using AwAUI;

namespace AwA.Arc.Core.Tests.Issue24Quality;

/// <summary>Raw 8-bit RGBA pixel buffer used by <see cref="GoldenImageAssert"/>.</summary>
public sealed class GoldenPixelBuffer
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Rgba { get; }

    public GoldenPixelBuffer(int width, int height, byte[]? rgba = null)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        int expectedLength = checked(width * height * 4);
        if (rgba is not null && rgba.Length != expectedLength)
        {
            throw new ArgumentException($"Expected {expectedLength} RGBA bytes for {width}x{height}, got {rgba.Length}.", nameof(rgba));
        }

        Width = width;
        Height = height;
        Rgba = rgba ?? new byte[expectedLength];
    }

    public (byte R, byte G, byte B, byte A) GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 4;
        return (Rgba[i], Rgba[i + 1], Rgba[i + 2], Rgba[i + 3]);
    }

    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a = 255)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        int i = (y * Width + x) * 4;
        Rgba[i] = r;
        Rgba[i + 1] = g;
        Rgba[i + 2] = b;
        Rgba[i + 3] = a;
    }

    public void FillRect(int x, int y, int width, int height, Color color)
    {
        byte r = ToByte(color.R);
        byte g = ToByte(color.G);
        byte b = ToByte(color.B);
        byte a = ToByte(color.A);
        int x0 = Math.Max(0, x);
        int y0 = Math.Max(0, y);
        int x1 = Math.Min(Width, x + width);
        int y1 = Math.Min(Height, y + height);
        for (int py = y0; py < y1; py++)
        {
            for (int px = x0; px < x1; px++)
            {
                if (a == 255)
                {
                    SetPixel(px, py, r, g, b, 255);
                }
                else
                {
                    int i = (py * Width + px) * 4;
                    double srcA = a / 255.0;
                    double invA = 1.0 - srcA;
                    Rgba[i] = (byte)Math.Round(r * srcA + Rgba[i] * invA);
                    Rgba[i + 1] = (byte)Math.Round(g * srcA + Rgba[i + 1] * invA);
                    Rgba[i + 2] = (byte)Math.Round(b * srcA + Rgba[i + 2] * invA);
                    Rgba[i + 3] = 255;
                }
            }
        }
    }

    public void StrokeRect(int x, int y, int width, int height, int thickness, Color color)
    {
        if (thickness <= 0 || width <= 0 || height <= 0) return;
        FillRect(x, y, width, thickness, color);
        FillRect(x, y + height - thickness, width, thickness, color);
        FillRect(x, y, thickness, height, color);
        FillRect(x + width - thickness, y, thickness, height, color);
    }

    private static byte ToByte(double unit) => (byte)Math.Round(Math.Clamp(unit, 0.0, 1.0) * 255.0);
}

/// <summary>Result of comparing an actual pixel buffer against a golden baseline.</summary>
public readonly record struct GoldenDiffResult(
    bool Passed,
    int TotalPixels,
    int DiffPixels,
    double DiffRatio,
    byte MaxChannelDelta,
    string Message);

/// <summary>
/// Pure-C# golden pixel baseline harness supporting deterministic 8-bit RGBA PNG encode/decode,
/// per-channel tolerance diffs, diff-percentage thresholds, and <c>AWA_UPDATE_GOLDENS=1</c> regeneration.
/// </summary>
public static class GoldenImageAssert
{
    private static readonly byte[] s_pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    /// <summary>Returns true when <c>AWA_UPDATE_GOLDENS</c> requests baseline regeneration.</summary>
    public static bool ShouldUpdateGoldens(string? envValue = null)
    {
        string? value = envValue ?? Environment.GetEnvironmentVariable("AWA_UPDATE_GOLDENS");
        return string.Equals(value, "1", StringComparison.Ordinal)
            || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Compares two pixel buffers using per-channel tolerance and maximum allowed diff ratio (0..1).</summary>
    public static GoldenDiffResult Compare(
        GoldenPixelBuffer actual,
        GoldenPixelBuffer expected,
        byte perChannelTolerance = 0,
        double maxDiffRatio = 0.0)
    {
        ArgumentNullException.ThrowIfNull(actual);
        ArgumentNullException.ThrowIfNull(expected);

        if (actual.Width != expected.Width || actual.Height != expected.Height)
        {
            return new GoldenDiffResult(
                Passed: false,
                TotalPixels: actual.Width * actual.Height,
                DiffPixels: actual.Width * actual.Height,
                DiffRatio: 1.0,
                MaxChannelDelta: 255,
                Message: $"Dimension mismatch: actual {actual.Width}x{actual.Height} vs expected {expected.Width}x{expected.Height}.");
        }

        int total = actual.Width * actual.Height;
        int diffPixels = 0;
        byte maxDelta = 0;

        for (int i = 0; i < actual.Rgba.Length; i += 4)
        {
            int dr = Math.Abs(actual.Rgba[i] - expected.Rgba[i]);
            int dg = Math.Abs(actual.Rgba[i + 1] - expected.Rgba[i + 1]);
            int db = Math.Abs(actual.Rgba[i + 2] - expected.Rgba[i + 2]);
            int da = Math.Abs(actual.Rgba[i + 3] - expected.Rgba[i + 3]);
            int pixelMax = Math.Max(Math.Max(dr, dg), Math.Max(db, da));
            if (pixelMax > maxDelta) maxDelta = (byte)pixelMax;
            if (pixelMax > perChannelTolerance) diffPixels++;
        }

        double ratio = total == 0 ? 0.0 : (double)diffPixels / total;
        bool passed = ratio <= maxDiffRatio;
        string msg = passed
            ? $"Matched golden ({diffPixels}/{total} px diff = {ratio:P4}, maxΔ={maxDelta}, tol={perChannelTolerance})."
            : $"Golden mismatch: {diffPixels}/{total} px differ ({ratio:P4} > {maxDiffRatio:P4}), max channel delta={maxDelta} (tolerance={perChannelTolerance}).";

        return new GoldenDiffResult(passed, total, diffPixels, ratio, maxDelta, msg);
    }

    /// <summary>
    /// Asserts that <paramref name="actual"/> matches the PNG file at <paramref name="goldenFilePath"/>,
    /// or writes/overwrites the baseline when <c>AWA_UPDATE_GOLDENS=1</c> is set.
    /// </summary>
    public static void AssertMatchesGolden(
        GoldenPixelBuffer actual,
        string goldenFilePath,
        byte perChannelTolerance = 0,
        double maxDiffRatio = 0.0,
        bool? updateGoldensOverride = null)
    {
        ArgumentNullException.ThrowIfNull(actual);
        ArgumentException.ThrowIfNullOrWhiteSpace(goldenFilePath);

        bool update = updateGoldensOverride ?? ShouldUpdateGoldens();
        if (update)
        {
            string? dir = Path.GetDirectoryName(goldenFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllBytes(goldenFilePath, EncodePng(actual));
            return;
        }

        if (!File.Exists(goldenFilePath))
        {
            throw new Xunit.Sdk.XunitException(
                $"Golden baseline not found at '{goldenFilePath}'. Re-run with AWA_UPDATE_GOLDENS=1 to generate it.");
        }

        byte[] pngBytes = File.ReadAllBytes(goldenFilePath);
        GoldenPixelBuffer expected = DecodePng(pngBytes);
        GoldenDiffResult result = Compare(actual, expected, perChannelTolerance, maxDiffRatio);
        if (!result.Passed)
        {
            throw new Xunit.Sdk.XunitException($"{result.Message} Golden: '{goldenFilePath}'.");
        }
    }

    /// <summary>Encodes an 8-bit RGBA <see cref="GoldenPixelBuffer"/> into a deterministic PNG byte array.</summary>
    public static byte[] EncodePng(GoldenPixelBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        int stride = buffer.Width * 4;
        byte[] raw = new byte[buffer.Height * (stride + 1)];
        for (int y = 0; y < buffer.Height; y++)
        {
            raw[y * (stride + 1)] = 0; // filter type: None
            Buffer.BlockCopy(buffer.Rgba, y * stride, raw, y * (stride + 1) + 1, stride);
        }

        byte[] compressed;
        using (var zms = new MemoryStream())
        {
            using (var zlib = new ZLibStream(zms, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }
            compressed = zms.ToArray();
        }

        using var ms = new MemoryStream();
        ms.Write(s_pngSignature);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[..4], (uint)buffer.Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.Slice(4, 4), (uint)buffer.Height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // color type RGBA
        ihdr[10] = 0; // compression
        ihdr[11] = 0; // filter
        ihdr[12] = 0; // interlace
        WriteChunk(ms, "IHDR"u8, ihdr);
        WriteChunk(ms, "IDAT"u8, compressed);
        WriteChunk(ms, "IEND"u8, []);
        return ms.ToArray();
    }

    /// <summary>Decodes a non-interlaced 8-bit RGBA PNG into a <see cref="GoldenPixelBuffer"/>.</summary>
    public static GoldenPixelBuffer DecodePng(ReadOnlySpan<byte> pngBytes)
    {
        if (pngBytes.Length < s_pngSignature.Length || !pngBytes[..8].SequenceEqual(s_pngSignature))
        {
            throw new InvalidDataException("Invalid PNG signature.");
        }

        int pos = 8;
        int width = 0;
        int height = 0;
        bool seenIhdr = false;
        using var idat = new MemoryStream();

        while (pos + 8 <= pngBytes.Length)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(pngBytes.Slice(pos, 4));
            ReadOnlySpan<byte> type = pngBytes.Slice(pos + 4, 4);
            pos += 8;
            if (pos + length + 4 > pngBytes.Length)
            {
                throw new InvalidDataException("Truncated PNG chunk.");
            }
            ReadOnlySpan<byte> data = pngBytes.Slice(pos, (int)length);
            uint storedCrc = BinaryPrimitives.ReadUInt32BigEndian(pngBytes.Slice(pos + (int)length, 4));
            uint computedCrc = ComputeCrc(type, data);
            if (storedCrc != computedCrc)
            {
                throw new InvalidDataException("PNG chunk CRC mismatch.");
            }
            pos += (int)length + 4;

            if (type.SequenceEqual("IHDR"u8))
            {
                if (data.Length != 13) throw new InvalidDataException("Invalid IHDR length.");
                width = checked((int)BinaryPrimitives.ReadUInt32BigEndian(data[..4]));
                height = checked((int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4, 4)));
                if (data[8] != 8 || data[9] != 6 || data[10] != 0 || data[11] != 0 || data[12] != 0)
                {
                    throw new NotSupportedException("Only 8-bit non-interlaced RGBA PNGs are supported.");
                }
                seenIhdr = true;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                idat.Write(data);
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                break;
            }
        }

        if (!seenIhdr || width <= 0 || height <= 0)
        {
            throw new InvalidDataException("PNG missing valid IHDR.");
        }

        int stride = width * 4;
        byte[] raw = new byte[height * (stride + 1)];
        idat.Position = 0;
        using (var zlib = new ZLibStream(idat, CompressionMode.Decompress))
        {
            int offset = 0;
            while (offset < raw.Length)
            {
                int read = zlib.Read(raw, offset, raw.Length - offset);
                if (read == 0) throw new InvalidDataException("Unexpected end of PNG zlib stream.");
                offset += read;
            }
        }

        byte[] rgba = new byte[height * stride];
        const int bpp = 4;
        for (int y = 0; y < height; y++)
        {
            int srcRow = y * (stride + 1);
            byte filter = raw[srcRow];
            int dstRow = y * stride;
            int prevRow = dstRow - stride;

            for (int x = 0; x < stride; x++)
            {
                byte rawByte = raw[srcRow + 1 + x];
                byte left = x >= bpp ? rgba[dstRow + x - bpp] : (byte)0;
                byte up = y > 0 ? rgba[prevRow + x] : (byte)0;
                byte upLeft = y > 0 && x >= bpp ? rgba[prevRow + x - bpp] : (byte)0;
                rgba[dstRow + x] = filter switch
                {
                    0 => rawByte,
                    1 => (byte)(rawByte + left),
                    2 => (byte)(rawByte + up),
                    3 => (byte)(rawByte + ((left + up) >> 1)),
                    4 => (byte)(rawByte + PaethPredictor(left, up, upLeft)),
                    _ => throw new NotSupportedException($"Unsupported PNG filter type: {filter}"),
                };
            }
        }

        return new GoldenPixelBuffer(width, height, rgba);
    }

    /// <summary>Renders a deterministic semantic token swatch sheet for visual theme golden baselines.</summary>
    public static GoldenPixelBuffer RenderThemeSwatch(ArcDesignTokens tokens, int width = 256, int height = 128)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var buffer = new GoldenPixelBuffer(width, height);
        buffer.FillRect(0, 0, width, height, tokens.Background);

        // Outer frame demonstrating border contrast
        buffer.StrokeRect(0, 0, width, height, 2, tokens.BorderStrong);

        Color[] row1 =
        [
            tokens.Background, tokens.Surface, tokens.SurfaceRaised, tokens.SurfaceMuted,
            tokens.Foreground, tokens.TextSecondary, tokens.TextMuted, tokens.Border,
        ];
        Color[] row2 =
        [
            tokens.Accent, tokens.AccentStrong, tokens.AccentForeground, tokens.ControlOn,
            tokens.Success, tokens.Warning, tokens.Danger, tokens.FocusRing,
        ];

        const int cols = 8;
        const int pad = 8;
        int cellW = (width - pad * 2) / cols;
        int cellH = (height - pad * 3) / 2;

        for (int i = 0; i < cols; i++)
        {
            int x = pad + i * cellW;
            buffer.FillRect(x + 1, pad, cellW - 2, cellH, row1[i]);
            buffer.StrokeRect(x + 1, pad, cellW - 2, cellH, 1, tokens.Border);

            buffer.FillRect(x + 1, pad * 2 + cellH, cellW - 2, cellH, row2[i]);
            buffer.StrokeRect(x + 1, pad * 2 + cellH, cellW - 2, cellH, 1, tokens.BorderStrong);
        }

        return buffer;
    }

    private static byte PaethPredictor(byte a, byte b, byte c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)data.Length);
        output.Write(header);
        output.Write(type);
        if (data.Length > 0) output.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(header, ComputeCrc(type, data));
        output.Write(header);
    }

    private static uint ComputeCrc(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFF_FFFFu;
        for (int i = 0; i < type.Length; i++)
        {
            crc = s_crcTable[(crc ^ type[i]) & 0xFF] ^ (crc >> 8);
        }
        for (int i = 0; i < data.Length; i++)
        {
            crc = s_crcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        }
        return crc ^ 0xFFFF_FFFFu;
    }

    private static uint[] BuildCrcTable()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB8_8320u ^ (c >> 1) : c >> 1;
            }
            table[n] = c;
        }
        return table;
    }
}
