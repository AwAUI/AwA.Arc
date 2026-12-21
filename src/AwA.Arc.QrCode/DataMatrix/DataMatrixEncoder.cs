using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.DataMatrix;

/// <summary>
/// Pure .NET zero-dependency ISO/IEC 16022 Data Matrix (ECC 200) encoder supporting all 24 standard
/// square symbol sizes (10×10 through 144×144), ASCII + digit-pair compaction + extended byte encoding,
/// 253-state padding, GF(256) poly 0x12D Reed-Solomon ECC interleaving, Utah module placement,
/// and finder/timing alignment patterns.
/// </summary>
public static class DataMatrixEncoder
{
    private readonly record struct SymbolSpec(
        int Size,
        int RegionDataSize,
        int RegionsPerSide,
        int DataCodewords,
        int EccCodewords,
        int Blocks);

    // ISO/IEC 16022 Table 7 — all 24 square ECC 200 symbol sizes.
    private static readonly SymbolSpec[] s_squareSpecs =
    [
        new(10,   8, 1,    3,   5,  1),
        new(12,  10, 1,    5,   7,  1),
        new(14,  12, 1,    8,  10,  1),
        new(16,  14, 1,   12,  12,  1),
        new(18,  16, 1,   18,  14,  1),
        new(20,  18, 1,   22,  18,  1),
        new(22,  20, 1,   30,  20,  1),
        new(24,  22, 1,   36,  24,  1),
        new(26,  24, 1,   44,  28,  1),
        new(32,  14, 2,   62,  36,  1),
        new(36,  16, 2,   86,  42,  1),
        new(40,  18, 2,  114,  48,  1),
        new(44,  20, 2,  144,  56,  1),
        new(48,  22, 2,  174,  68,  1),
        new(52,  24, 2,  204,  84,  2),
        new(64,  14, 4,  280, 112,  2),
        new(72,  16, 4,  368, 144,  4),
        new(80,  18, 4,  456, 192,  4),
        new(88,  20, 4,  576, 224,  4),
        new(96,  22, 4,  696, 272,  4),
        new(104, 24, 4,  816, 336,  6),
        new(120, 18, 6, 1050, 408,  6),
        new(132, 20, 6, 1304, 496,  8),
        new(144, 22, 6, 1558, 620, 10),
    ];

    // GF(256) with Data Matrix ECC 200 primitive polynomial 0x12D (301).
    private static readonly byte[] s_gfExp = BuildGfExp();
    private static readonly byte[] s_gfLog = BuildGfLog(s_gfExp);

    public static DataMatrixSymbol Encode(string text)
    {
        var result = TryEncode(text);
        if (result.IsSuccess) return result.Symbol!;
        throw result.Error switch
        {
            DataMatrixEncodeError.Empty => new ArgumentException(result.ErrorMessage, nameof(text)),
            _ => new InvalidOperationException(result.ErrorMessage),
        };
    }

    public static DataMatrixEncodeResult TryEncode(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return DataMatrixEncodeResult.Failure(DataMatrixEncodeError.Empty, "Data Matrix payload cannot be empty.");
        }

        byte[] utf8 = Encoding.UTF8.GetBytes(text);
        return TryEncodeBytes(utf8);
    }

    public static DataMatrixEncodeResult TryEncodeBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return DataMatrixEncodeResult.Failure(DataMatrixEncodeError.Empty, "Data Matrix payload cannot be empty.");
        }

        // 1. ASCII mode encoding with digit-pair compaction and upper-shift for bytes >= 128.
        var data = new List<byte>(bytes.Length + 2);
        int i = 0;
        while (i < bytes.Length)
        {
            byte b = bytes[i];
            if (b >= (byte)'0' && b <= (byte)'9'
                && i + 1 < bytes.Length
                && bytes[i + 1] >= (byte)'0' && bytes[i + 1] <= (byte)'9')
            {
                int val = (b - (byte)'0') * 10 + (bytes[i + 1] - (byte)'0');
                data.Add((byte)(130 + val));
                i += 2;
            }
            else if (b < 128)
            {
                data.Add((byte)(b + 1));
                i++;
            }
            else
            {
                data.Add(235); // Upper Shift
                data.Add((byte)(b - 127));
                i++;
            }
        }

        // 2. Select smallest square ECC 200 symbol fitting the encoded codewords.
        int specIdx = -1;
        for (int s = 0; s < s_squareSpecs.Length; s++)
        {
            if (data.Count <= s_squareSpecs[s].DataCodewords)
            {
                specIdx = s;
                break;
            }
        }
        if (specIdx < 0)
        {
            return DataMatrixEncodeResult.Failure(DataMatrixEncodeError.DataTooLong, "Payload exceeds maximum square Data Matrix ECC 200 capacity (1,558 codewords).");
        }

        var spec = s_squareSpecs[specIdx];

        // 3. Pad to spec.DataCodewords with 129 followed by ISO/IEC 16022 253-state randomization.
        if (data.Count < spec.DataCodewords)
        {
            data.Add(129);
            while (data.Count < spec.DataCodewords)
            {
                int pos = data.Count + 1; // 1-based codeword position
                int r = (149 * pos) % 253 + 1;
                int tmp = 129 + r;
                data.Add((byte)(tmp <= 254 ? tmp : tmp - 254));
            }
        }

        // 4. Compute interleaved Reed-Solomon ECC codewords (roots alpha^1 .. alpha^eccPerBlock).
        int totalCodewords = spec.DataCodewords + spec.EccCodewords;
        var allCodewords = new byte[totalCodewords];
        data.CopyTo(allCodewords, 0);

        int numBlocks = spec.Blocks;
        int eccPerBlock = spec.EccCodewords / numBlocks;
        var poly = BuildRsGenerator(eccPerBlock);
        var blockData = new List<byte>((spec.DataCodewords + numBlocks - 1) / numBlocks);
        var ecc = new byte[eccPerBlock];

        for (int b = 0; b < numBlocks; b++)
        {
            blockData.Clear();
            for (int idx = b; idx < spec.DataCodewords; idx += numBlocks)
            {
                blockData.Add(allCodewords[idx]);
            }
            ComputeRsRemainder(blockData, poly, ecc);
            for (int k = 0; k < eccPerBlock; k++)
            {
                allCodewords[spec.DataCodewords + b + k * numBlocks] = ecc[k];
            }
        }

        // 5. Place codewords into the data mapping matrix using ISO/IEC 16022 Annex F Utah algorithm.
        int mapSize = spec.RegionDataSize * spec.RegionsPerSide;
        var mapping = new sbyte[mapSize * mapSize];
        Array.Fill(mapping, (sbyte)-1);
        PlaceCodewords(mapping, mapSize, mapSize, allCodewords);

        // 6. Assemble final symbol grid with solid L finder edges and alternating timing borders per data region.
        int size = spec.Size;
        var cells = new byte[size * size];
        int regData = spec.RegionDataSize;
        int regFull = regData + 2;

        for (int ry = 0; ry < spec.RegionsPerSide; ry++)
        {
            int dstY0 = ry * regFull;
            int mapY0 = ry * regData;
            for (int rx = 0; rx < spec.RegionsPerSide; rx++)
            {
                int dstX0 = rx * regFull;
                int mapX0 = rx * regData;

                // Top alternating timing row & bottom solid finder row.
                for (int x = 0; x < regFull; x++)
                {
                    cells[dstY0 * size + dstX0 + x] = (byte)((x & 1) == 0 ? 1 : 0);
                    cells[(dstY0 + regFull - 1) * size + dstX0 + x] = 1;
                }
                // Left solid finder col & right alternating timing col.
                for (int y = 0; y < regFull; y++)
                {
                    cells[(dstY0 + y) * size + dstX0] = 1;
                    cells[(dstY0 + y) * size + dstX0 + regFull - 1] = (byte)((y & 1) == 1 ? 1 : 0);
                }

                // Interior data modules.
                for (int y = 0; y < regData; y++)
                {
                    int srcRow = (mapY0 + y) * mapSize + mapX0;
                    int dstRow = (dstY0 + 1 + y) * size + dstX0 + 1;
                    for (int x = 0; x < regData; x++)
                    {
                        cells[dstRow + x] = mapping[srcRow + x] == 1 ? (byte)1 : (byte)0;
                    }
                }
            }
        }

        return DataMatrixEncodeResult.Success(new DataMatrixSymbol(size, size, spec.RegionsPerSide, spec.RegionsPerSide, cells));
    }

    private static void PlaceCodewords(sbyte[] map, int nrow, int ncol, byte[] codewords)
    {
        int row = 4;
        int col = 0;
        int cwIdx = 0;

        do
        {
            if (row == nrow && col == 0)
            {
                Corner1(map, nrow, ncol, codewords[cwIdx++]);
            }
            if (row == nrow - 2 && col == 0 && (ncol % 4) != 0)
            {
                Corner2(map, nrow, ncol, codewords[cwIdx++]);
            }
            if (row == nrow - 2 && col == 0 && (ncol % 8) == 4)
            {
                Corner3(map, nrow, ncol, codewords[cwIdx++]);
            }
            if (row == nrow + 4 && col == 2 && (ncol % 8) == 0)
            {
                Corner4(map, nrow, ncol, codewords[cwIdx++]);
            }

            // Sweep upward-right diagonally.
            do
            {
                if (row < nrow && col >= 0 && map[row * ncol + col] < 0)
                {
                    Utah(map, nrow, ncol, row, col, codewords[cwIdx++]);
                }
                row -= 2;
                col += 2;
            } while (row >= 0 && col < ncol);
            row += 1;
            col += 3;

            // Sweep downward-left diagonally.
            do
            {
                if (row >= 0 && col < ncol && map[row * ncol + col] < 0)
                {
                    Utah(map, nrow, ncol, row, col, codewords[cwIdx++]);
                }
                row += 2;
                col -= 2;
            } while (row < nrow && col >= 0);
            row += 3;
            col += 1;
        } while (row < nrow || col < ncol);

        // Unfilled lower-right 2x2 fixed corner pattern (e.g. 12x12, 16x16, 20x20, 24x24).
        if (map[(nrow - 1) * ncol + (ncol - 1)] < 0)
        {
            map[(nrow - 1) * ncol + (ncol - 1)] = 1;
            map[(nrow - 2) * ncol + (ncol - 2)] = 1;
        }
    }

    private static void SetModule(sbyte[] map, int nrow, int ncol, int row, int col, int value, int bitMask)
    {
        if (row < 0)
        {
            row += nrow;
            col += 4 - ((nrow + 4) % 8);
        }
        if (col < 0)
        {
            col += ncol;
            row += 4 - ((ncol + 4) % 8);
        }
        map[row * ncol + col] = (value & bitMask) != 0 ? (sbyte)1 : (sbyte)0;
    }

    private static void Utah(sbyte[] map, int nrow, int ncol, int row, int col, byte cw)
    {
        SetModule(map, nrow, ncol, row - 2, col - 2, cw, 0x80);
        SetModule(map, nrow, ncol, row - 2, col - 1, cw, 0x40);
        SetModule(map, nrow, ncol, row - 1, col - 2, cw, 0x20);
        SetModule(map, nrow, ncol, row - 1, col - 1, cw, 0x10);
        SetModule(map, nrow, ncol, row - 1, col,     cw, 0x08);
        SetModule(map, nrow, ncol, row,     col - 2, cw, 0x04);
        SetModule(map, nrow, ncol, row,     col - 1, cw, 0x02);
        SetModule(map, nrow, ncol, row,     col,     cw, 0x01);
    }

    private static void Corner1(sbyte[] map, int nrow, int ncol, byte cw)
    {
        SetModule(map, nrow, ncol, nrow - 1, 0,        cw, 0x80);
        SetModule(map, nrow, ncol, nrow - 1, 1,        cw, 0x40);
        SetModule(map, nrow, ncol, nrow - 1, 2,        cw, 0x20);
        SetModule(map, nrow, ncol, 0,        ncol - 2, cw, 0x10);
        SetModule(map, nrow, ncol, 0,        ncol - 1, cw, 0x08);
        SetModule(map, nrow, ncol, 1,        ncol - 1, cw, 0x04);
        SetModule(map, nrow, ncol, 2,        ncol - 1, cw, 0x02);
        SetModule(map, nrow, ncol, 3,        ncol - 1, cw, 0x01);
    }

    private static void Corner2(sbyte[] map, int nrow, int ncol, byte cw)
    {
        SetModule(map, nrow, ncol, nrow - 3, 0,        cw, 0x80);
        SetModule(map, nrow, ncol, nrow - 2, 0,        cw, 0x40);
        SetModule(map, nrow, ncol, nrow - 1, 0,        cw, 0x20);
        SetModule(map, nrow, ncol, 0,        ncol - 4, cw, 0x10);
        SetModule(map, nrow, ncol, 0,        ncol - 3, cw, 0x08);
        SetModule(map, nrow, ncol, 0,        ncol - 2, cw, 0x04);
        SetModule(map, nrow, ncol, 0,        ncol - 1, cw, 0x02);
        SetModule(map, nrow, ncol, 1,        ncol - 1, cw, 0x01);
    }

    private static void Corner3(sbyte[] map, int nrow, int ncol, byte cw)
    {
        SetModule(map, nrow, ncol, nrow - 3, 0,        cw, 0x80);
        SetModule(map, nrow, ncol, nrow - 2, 0,        cw, 0x40);
        SetModule(map, nrow, ncol, nrow - 1, 0,        cw, 0x20);
        SetModule(map, nrow, ncol, 0,        ncol - 2, cw, 0x10);
        SetModule(map, nrow, ncol, 0,        ncol - 1, cw, 0x08);
        SetModule(map, nrow, ncol, 1,        ncol - 1, cw, 0x04);
        SetModule(map, nrow, ncol, 2,        ncol - 1, cw, 0x02);
        SetModule(map, nrow, ncol, 3,        ncol - 1, cw, 0x01);
    }

    private static void Corner4(sbyte[] map, int nrow, int ncol, byte cw)
    {
        SetModule(map, nrow, ncol, nrow - 1, 0,        cw, 0x80);
        SetModule(map, nrow, ncol, nrow - 1, ncol - 1, cw, 0x40);
        SetModule(map, nrow, ncol, 0,        ncol - 3, cw, 0x20);
        SetModule(map, nrow, ncol, 0,        ncol - 2, cw, 0x10);
        SetModule(map, nrow, ncol, 0,        ncol - 1, cw, 0x08);
        SetModule(map, nrow, ncol, 1,        ncol - 3, cw, 0x04);
        SetModule(map, nrow, ncol, 1,        ncol - 2, cw, 0x02);
        SetModule(map, nrow, ncol, 1,        ncol - 1, cw, 0x01);
    }

    private static byte[] BuildGfExp()
    {
        var exp = new byte[512];
        int v = 1;
        for (int i = 0; i < 255; i++)
        {
            exp[i] = (byte)v;
            exp[i + 255] = (byte)v;
            v <<= 1;
            if ((v & 0x100) != 0) v ^= 0x12D;
        }
        exp[510] = exp[0];
        exp[511] = exp[1];
        return exp;
    }

    private static byte[] BuildGfLog(byte[] exp)
    {
        var log = new byte[256];
        for (int i = 0; i < 255; i++) log[exp[i]] = (byte)i;
        return log;
    }

    private static byte GfMul(byte a, byte b)
        => (a == 0 || b == 0) ? (byte)0 : s_gfExp[s_gfLog[a] + s_gfLog[b]];

    // Generator polynomial: prod_{i=1..degree} (x - alpha^i), stored highest-term first (leading 1 implicit at index degree).
    private static byte[] BuildRsGenerator(int degree)
    {
        var g = new byte[degree + 1];
        g[0] = 1;
        byte root = 2; // alpha^1
        for (int i = 1; i <= degree; i++)
        {
            g[i] = 1;
            for (int j = i - 1; j > 0; j--)
            {
                g[j] = (byte)(g[j - 1] ^ GfMul(g[j], root));
            }
            g[0] = GfMul(g[0], root);
            root = GfMul(root, 2);
        }
        return g;
    }

    private static void ComputeRsRemainder(List<byte> data, byte[] gen, byte[] remainder)
    {
        int degree = remainder.Length;
        Array.Clear(remainder, 0, degree);
        for (int i = 0; i < data.Count; i++)
        {
            byte factor = (byte)(data[i] ^ remainder[0]);
            for (int j = 0; j < degree - 1; j++)
            {
                remainder[j] = (byte)(remainder[j + 1] ^ GfMul(gen[degree - 1 - j], factor));
            }
            remainder[degree - 1] = GfMul(gen[0], factor);
        }
    }
}
