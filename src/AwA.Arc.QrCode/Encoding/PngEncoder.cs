using System;
using System.Buffers.Binary;
using System.IO;
using AwA.Arc.Barcode;
using AwA.Arc.DataMatrix;

namespace AwA.Arc.Qr;

/// <summary>PNG color encoding format for <see cref="PngEncoder"/>.</summary>
public enum PngColorMode
{
    /// <summary>24-bit RGB (3 bytes per pixel, no alpha channel).</summary>
    Rgb24 = 2,
    /// <summary>32-bit RGBA (4 bytes per pixel, with alpha channel).</summary>
    Rgba32 = 6,
}

/// <summary>PNG export options for <see cref="QrMatrix"/>.</summary>
public sealed record QrPngOptions
{
    public static QrPngOptions Default { get; } = new();
    public int ModuleSize { get; init; } = 8;
    public int QuietZoneModules { get; init; } = 4;
    public uint ForegroundRgba { get; init; } = 0x0F172AFFu;
    public uint BackgroundRgba { get; init; } = 0xFFFFFFFFu;
    public PngColorMode? ColorMode { get; init; }
}

/// <summary>PNG export options for <see cref="BarcodeData"/>.</summary>
public sealed record BarcodePngOptions
{
    public static BarcodePngOptions Default { get; } = new();
    public int ModuleWidth { get; init; } = 2;
    public int BarHeight { get; init; } = 80;
    public int QuietZoneModules { get; init; } = 10;
    public bool IncludeText { get; init; } = true;
    public uint ForegroundRgba { get; init; } = 0x0F172AFFu;
    public uint BackgroundRgba { get; init; } = 0xFFFFFFFFu;
    public PngColorMode? ColorMode { get; init; }
}

/// <summary>PNG export options for <see cref="DataMatrixSymbol"/>.</summary>
public sealed record DataMatrixPngOptions
{
    public static DataMatrixPngOptions Default { get; } = new();
    public int ModuleSize { get; init; } = 8;
    public int QuietZoneModules { get; init; } = 2;
    public uint ForegroundRgba { get; init; } = 0x0F172AFFu;
    public uint BackgroundRgba { get; init; } = 0xFFFFFFFFu;
    public PngColorMode? ColorMode { get; init; }
}

/// <summary>
/// Minimal pure-.NET zero-dependency RFC 2083 PNG encoder supporting 24-bit RGB and 32-bit RGBA
/// with explicit IEEE 802.3 CRC32 and RFC 1950 zlib stored blocks + Adler-32 checksum.
/// Completely free of native codec dependencies and 100% NativeAOT / trimming safe.
/// </summary>
public static class PngEncoder
{
    private const int MaxStoredBlockSize = 65535;
    private static readonly byte[] s_pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] s_chunkIhdr = [(byte)'I', (byte)'H', (byte)'D', (byte)'R'];
    private static readonly byte[] s_chunkIdat = [(byte)'I', (byte)'D', (byte)'A', (byte)'T'];
    private static readonly byte[] s_chunkIend = [(byte)'I', (byte)'E', (byte)'N', (byte)'D'];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    /// <summary>Encodes packed RGB24 or RGBA32 pixels into a valid RFC 2083 PNG byte array.</summary>
    public static byte[] Encode(int width, int height, ReadOnlySpan<byte> pixels, PngColorMode mode = PngColorMode.Rgba32)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        int bpp = mode == PngColorMode.Rgb24 ? 3 : 4;
        int stride = checked(width * bpp);
        if (pixels.Length < checked(stride * height))
        {
            throw new ArgumentException("Pixel buffer is smaller than width * height * bytesPerPixel.", nameof(pixels));
        }

        // Build filtered scanline buffer (filter type 0 = None for crisp lossless exact pixels).
        int rawScanlineStride = 1 + stride;
        int rawLen = checked(rawScanlineStride * height);
        var raw = new byte[rawLen];
        for (int y = 0; y < height; y++)
        {
            int dst = y * rawScanlineStride;
            raw[dst] = 0; // Filter: None
            pixels.Slice(y * stride, stride).CopyTo(raw.AsSpan(dst + 1, stride));
        }

        // Wrap raw scanlines in an RFC 1950 zlib stream using uncompressed DEFLATE stored blocks + Adler-32.
        int blockCount = Math.Max(1, (rawLen + MaxStoredBlockSize - 1) / MaxStoredBlockSize);
        int zlibLen = 2 + rawLen + blockCount * 5 + 4;
        var zlib = new byte[zlibLen];
        int pos = 0;
        zlib[pos++] = 0x78; // CMF: CM=8 (deflate), CINFO=7 (32K window)
        zlib[pos++] = 0x01; // FLG: FCHECK so (0x7801 % 31 == 0), FDICT=0, FLEVEL=0

        int remaining = rawLen;
        int srcOffset = 0;
        while (true)
        {
            int chunk = Math.Min(remaining, MaxStoredBlockSize);
            remaining -= chunk;
            bool isFinal = remaining == 0;
            zlib[pos++] = isFinal ? (byte)0x01 : (byte)0x00; // BFINAL | BTYPE=00 (stored)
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

        uint adler = ComputeAdler32(raw);
        BinaryPrimitives.WriteUInt32BigEndian(zlib.AsSpan(pos, 4), adler);
        pos += 4;

        // Assemble PNG file: signature + IHDR + IDAT + IEND
        int totalLen = s_pngSignature.Length + (12 + 13) + (12 + pos) + 12;
        var png = new byte[totalLen];
        using var ms = new MemoryStream(png, writable: true);
        ms.Write(s_pngSignature);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)height);
        ihdr[8] = 8; // Bit depth
        ihdr[9] = (byte)mode;
        ihdr[10] = 0; // Compression: deflate
        ihdr[11] = 0; // Filter: adaptive
        ihdr[12] = 0; // Interlace: none
        WriteChunk(ms, s_chunkIhdr, ihdr);
        WriteChunk(ms, s_chunkIdat, zlib.AsSpan(0, pos));
        WriteChunk(ms, s_chunkIend, ReadOnlySpan<byte>.Empty);
        return png;
    }

    /// <summary>Renders a <see cref="QrMatrix"/> to PNG bytes.</summary>
    public static byte[] EncodeQr(QrMatrix matrix, QrPngOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        var opts = options ?? QrPngOptions.Default;
        int scale = Math.Clamp(opts.ModuleSize, 1, 64);
        int quiet = Math.Clamp(opts.QuietZoneModules, 0, 16);
        int totalModules = matrix.Size + quiet * 2;
        int side = totalModules * scale;

        var mode = ResolveColorMode(opts.ColorMode, opts.ForegroundRgba, opts.BackgroundRgba);
        int bpp = mode == PngColorMode.Rgb24 ? 3 : 4;
        var pixels = new byte[side * side * bpp];
        FillBackground(pixels, bpp, opts.BackgroundRgba);

        for (int my = 0; my < matrix.Size; my++)
        {
            for (int mx = 0; mx < matrix.Size; mx++)
            {
                if (!matrix[mx, my]) continue;
                FillRect(pixels, side, bpp, (mx + quiet) * scale, (my + quiet) * scale, scale, scale, opts.ForegroundRgba);
            }
        }
        return Encode(side, side, pixels, mode);
    }

    /// <summary>Renders a <see cref="DataMatrixSymbol"/> to PNG bytes.</summary>
    public static byte[] EncodeDataMatrix(DataMatrixSymbol symbol, DataMatrixPngOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        var opts = options ?? DataMatrixPngOptions.Default;
        int scale = Math.Clamp(opts.ModuleSize, 1, 64);
        int quiet = Math.Clamp(opts.QuietZoneModules, 0, 16);
        int width = (symbol.Width + quiet * 2) * scale;
        int height = (symbol.Height + quiet * 2) * scale;

        var mode = ResolveColorMode(opts.ColorMode, opts.ForegroundRgba, opts.BackgroundRgba);
        int bpp = mode == PngColorMode.Rgb24 ? 3 : 4;
        var pixels = new byte[width * height * bpp];
        FillBackground(pixels, bpp, opts.BackgroundRgba);

        for (int my = 0; my < symbol.Height; my++)
        {
            for (int mx = 0; mx < symbol.Width; mx++)
            {
                if (!symbol[mx, my]) continue;
                FillRect(pixels, width, bpp, (mx + quiet) * scale, (my + quiet) * scale, scale, scale, opts.ForegroundRgba);
            }
        }
        return Encode(width, height, pixels, mode);
    }

    /// <summary>Renders a 1D <see cref="BarcodeData"/> symbol to PNG bytes (with optional 5×7 bitmap human-readable text).</summary>
    public static byte[] EncodeBarcode(BarcodeData barcode, BarcodePngOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(barcode);
        var opts = options ?? BarcodePngOptions.Default;
        int modW = Math.Clamp(opts.ModuleWidth, 1, 16);
        int barH = Math.Clamp(opts.BarHeight, 8, 1024);
        int quiet = Math.Clamp(opts.QuietZoneModules, 0, 64);
        int topPad = Math.Max(4, modW * 2);
        string text = barcode.DisplayText ?? barcode.Value;
        bool drawText = opts.IncludeText && !string.IsNullOrEmpty(text);
        int textScale = Math.Max(1, Math.Min(3, modW));
        int textAreaH = drawText ? (7 * textScale + 8) : topPad;

        int width = (barcode.ModuleCount + quiet * 2) * modW;
        int height = topPad + barH + textAreaH;

        var mode = ResolveColorMode(opts.ColorMode, opts.ForegroundRgba, opts.BackgroundRgba);
        int bpp = mode == PngColorMode.Rgb24 ? 3 : 4;
        var pixels = new byte[width * height * bpp];
        FillBackground(pixels, bpp, opts.BackgroundRgba);

        var modules = barcode.RawModules;
        int x = 0;
        while (x < modules.Length)
        {
            if (modules[x] == 0) { x++; continue; }
            int start = x;
            while (x < modules.Length && modules[x] != 0) x++;
            FillRect(pixels, width, bpp, (start + quiet) * modW, topPad, (x - start) * modW, barH, opts.ForegroundRgba);
        }

        if (drawText)
        {
            int charAdvance = 6 * textScale;
            int totalTextW = text.Length * charAdvance - textScale;
            int textX = Math.Max(2, (width - totalTextW) / 2);
            int textY = topPad + barH + 4;
            DrawBitmapText(pixels, width, height, bpp, text, textX, textY, textScale, opts.ForegroundRgba);
        }

        return Encode(width, height, pixels, mode);
    }

    /// <summary>Computes IEEE 802.3 CRC-32 checksum over <paramref name="data"/>.</summary>
    public static uint ComputeCrc32(ReadOnlySpan<byte> data)
        => UpdateCrc(0xFFFFFFFFu, data) ^ 0xFFFFFFFFu;

    /// <summary>Computes RFC 1950 Adler-32 checksum over <paramref name="data"/>.</summary>
    public static uint ComputeAdler32(ReadOnlySpan<byte> data)
    {
        const uint mod = 65521;
        uint s1 = 1;
        uint s2 = 0;
        for (int i = 0; i < data.Length; i++)
        {
            s1 += data[i];
            if (s1 >= mod) s1 -= mod;
            s2 += s1;
            if (s2 >= mod) s2 -= mod;
        }
        return (s2 << 16) | s1;
    }

    /// <summary>Packs R, G, B, A bytes into big-endian RGBA uint (<c>0xRRGGBBAA</c>).</summary>
    public static uint PackRgba(byte r, byte g, byte b, byte a = 255)
        => ((uint)r << 24) | ((uint)g << 16) | ((uint)b << 8) | a;

    private static PngColorMode ResolveColorMode(PngColorMode? explicitMode, uint fg, uint bg)
    {
        if (explicitMode.HasValue) return explicitMode.Value;
        return ((fg & 0xFF) < 255 || (bg & 0xFF) < 255) ? PngColorMode.Rgba32 : PngColorMode.Rgb24;
    }

    private static void FillBackground(byte[] pixels, int bpp, uint rgba)
    {
        byte r = (byte)(rgba >> 24);
        byte g = (byte)(rgba >> 16);
        byte b = (byte)(rgba >> 8);
        byte a = (byte)(rgba & 0xFF);
        if (bpp == 3)
        {
            for (int i = 0; i < pixels.Length; i += 3)
            {
                pixels[i] = r;
                pixels[i + 1] = g;
                pixels[i + 2] = b;
            }
        }
        else
        {
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = r;
                pixels[i + 1] = g;
                pixels[i + 2] = b;
                pixels[i + 3] = a;
            }
        }
    }

    private static void FillRect(byte[] pixels, int width, int bpp, int x, int y, int w, int h, uint rgba)
    {
        byte r = (byte)(rgba >> 24);
        byte g = (byte)(rgba >> 16);
        byte b = (byte)(rgba >> 8);
        byte a = (byte)(rgba & 0xFF);
        int maxY = y + h;
        int maxX = x + w;
        for (int py = y; py < maxY; py++)
        {
            int rowStart = py * width * bpp;
            for (int px = x; px < maxX; px++)
            {
                int idx = rowStart + px * bpp;
                pixels[idx] = r;
                pixels[idx + 1] = g;
                pixels[idx + 2] = b;
                if (bpp == 4) pixels[idx + 3] = a;
            }
        }
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf, (uint)data.Length);
        output.Write(buf);
        output.Write(type);
        if (data.Length > 0) output.Write(data);

        uint crc = UpdateCrc(0xFFFFFFFFu, type);
        if (data.Length > 0) crc = UpdateCrc(crc, data);
        BinaryPrimitives.WriteUInt32BigEndian(buf, crc ^ 0xFFFFFFFFu);
        output.Write(buf);
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        var table = s_crcTable;
        for (int i = 0; i < data.Length; i++)
        {
            crc = table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        }
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    private static void DrawBitmapText(byte[] pixels, int imgW, int imgH, int bpp, string text, int startX, int startY, int scale, uint rgba)
    {
        int cx = startX;
        for (int i = 0; i < text.Length; i++)
        {
            var glyph = GetGlyph5x7(char.ToUpperInvariant(text[i]));
            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                for (int col = 0; col < 5; col++)
                {
                    if (((bits >> (4 - col)) & 1) == 0) continue;
                    int px = cx + col * scale;
                    int py = startY + row * scale;
                    if (px < 0 || py < 0 || px + scale > imgW || py + scale > imgH) continue;
                    FillRect(pixels, imgW, bpp, px, py, scale, scale, rgba);
                }
            }
            cx += 6 * scale;
        }
    }

    // Minimal 5x7 uppercase/digit/symbol bitmap font (pure data, zero font dependency).
    private static ReadOnlySpan<byte> GetGlyph5x7(char c) => c switch
    {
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
        'A' => [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'B' => [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        'C' => [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        'D' => [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        'E' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        'F' => [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        'G' => [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0E],
        'H' => [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        'I' => [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        'J' => [0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C],
        'K' => [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        'L' => [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        'M' => [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        'N' => [0x11, 0x11, 0x19, 0x15, 0x13, 0x11, 0x11],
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
        '-' => [0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00],
        '.' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C],
        ':' => [0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00],
        '/' => [0x00, 0x01, 0x02, 0x04, 0x08, 0x10, 0x00],
        '+' => [0x00, 0x04, 0x04, 0x1F, 0x04, 0x04, 0x00],
        '$' => [0x04, 0x0F, 0x14, 0x0E, 0x05, 0x1E, 0x04],
        '%' => [0x18, 0x19, 0x02, 0x04, 0x08, 0x13, 0x03],
        '*' => [0x00, 0x04, 0x15, 0x0E, 0x15, 0x04, 0x00],
        ' ' => [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00],
        _ => [0x00, 0x0E, 0x11, 0x11, 0x11, 0x0E, 0x00],
    };
}
