using System;
using System.Collections.Generic;

namespace AwA.Arc.Qr;

/// <summary>
/// Pure .NET ISO/IEC 18004 QR Code (Model 2) encoder supporting versions 1–40, error correction levels L/M/Q/H,
/// automatic Numeric / Alphanumeric / UTF-8 Byte segmentation, error-correction boosting, and optimal mask selection.
/// </summary>
public static class QrEncoder
{
    public const int MinVersion = 1;
    public const int MaxVersion = 40;

    private static readonly sbyte[][] s_eccCodewordsPerBlock =
    [
        [-1,  7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
        [-1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28],
        [-1, 13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
        [-1, 17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
    ];

    private static readonly sbyte[][] s_numErrorCorrectionBlocks =
    [
        [-1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 4,  4,  4,  4,  4,  6,  6,  6,  6,  7,  8,  8,  9,  9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25],
        [-1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5,  5,  8,  9,  9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49],
        [-1, 1, 1, 2, 2, 4, 4, 6, 6, 8, 8,  8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68],
        [-1, 1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81],
    ];

    private static readonly int[] s_formatBits = [1, 0, 3, 2];

    public static QrMatrix Encode(string text, QrErrorCorrectionLevel errorCorrectionLevel = QrErrorCorrectionLevel.Medium, QrEncodeOptions? options = null)
        => UnwrapOrThrow(TryEncode(text, errorCorrectionLevel, options));

    public static QrMatrix EncodeBytes(ReadOnlySpan<byte> data, QrErrorCorrectionLevel errorCorrectionLevel = QrErrorCorrectionLevel.Medium, QrEncodeOptions? options = null)
        => UnwrapOrThrow(TryEncodeBytes(data, errorCorrectionLevel, options));

    public static QrEncodeResult TryEncode(string? text, QrErrorCorrectionLevel errorCorrectionLevel = QrErrorCorrectionLevel.Medium, QrEncodeOptions? options = null)
    {
        if (string.IsNullOrEmpty(text)) return QrEncodeResult.Failure(QrEncodeError.Empty);
        var opts = options ?? QrEncodeOptions.Default;
        var validation = ValidateOptions(opts);
        if (validation != QrEncodeError.None) return QrEncodeResult.Failure(validation);

        int minPayloadBits = QrSegmentEncoder.EstimateMinBitsLowerBound(text);
        if (minPayloadBits > GetNumDataCodewords(opts.MaxVersion, errorCorrectionLevel) * 8)
            return QrEncodeResult.Failure(QrEncodeError.DataTooLong);

        int startVersion = opts.MinVersion;
        while (startVersion <= opts.MaxVersion && GetNumDataCodewords(startVersion, errorCorrectionLevel) * 8 < minPayloadBits)
            startVersion++;

        List<QrSegment>? seg0 = null, seg1 = null, seg2 = null;
        int chosenVersion = -1, dataUsedBits = 0;
        List<QrSegment>? chosenSegments = null;

        for (int ver = startVersion; ver <= opts.MaxVersion; ver++)
        {
            List<QrSegment> segs = ver <= 9
                ? (seg0 ??= QrSegmentEncoder.BuildSegments(text, 0, opts.IncludeUtf8Eci))
                : ver <= 26
                    ? (seg1 ??= QrSegmentEncoder.BuildSegments(text, 1, opts.IncludeUtf8Eci))
                    : (seg2 ??= QrSegmentEncoder.BuildSegments(text, 2, opts.IncludeUtf8Eci));

            int bits = QrSegmentEncoder.GetTotalBits(segs, ver);
            int capacityBits = GetNumDataCodewords(ver, errorCorrectionLevel) * 8;
            if (bits >= 0 && bits <= capacityBits)
            {
                chosenVersion = ver;
                dataUsedBits = bits;
                chosenSegments = segs;
                break;
            }
        }

        if (chosenVersion < 0 || chosenSegments is null)
            return QrEncodeResult.Failure(QrEncodeError.DataTooLong);

        return EncodeSegmentsInternal(chosenSegments, chosenVersion, dataUsedBits, errorCorrectionLevel, opts);
    }

    public static QrEncodeResult TryEncodeBytes(ReadOnlySpan<byte> data, QrErrorCorrectionLevel errorCorrectionLevel = QrErrorCorrectionLevel.Medium, QrEncodeOptions? options = null)
    {
        if (data.IsEmpty) return QrEncodeResult.Failure(QrEncodeError.Empty);
        var opts = options ?? QrEncodeOptions.Default;
        var validation = ValidateOptions(opts);
        if (validation != QrEncodeError.None) return QrEncodeResult.Failure(validation);

        int rawBits = data.Length * 8;
        if (rawBits + 12 > GetNumDataCodewords(opts.MaxVersion, errorCorrectionLevel) * 8)
            return QrEncodeResult.Failure(QrEncodeError.DataTooLong);

        var segments = new List<QrSegment>(1) { QrSegment.MakeBytes(data) };
        int chosenVersion = -1, dataUsedBits = 0;

        for (int ver = opts.MinVersion; ver <= opts.MaxVersion; ver++)
        {
            int bits = QrSegmentEncoder.GetTotalBits(segments, ver);
            int capacityBits = GetNumDataCodewords(ver, errorCorrectionLevel) * 8;
            if (bits >= 0 && bits <= capacityBits)
            {
                chosenVersion = ver;
                dataUsedBits = bits;
                break;
            }
        }

        if (chosenVersion < 0) return QrEncodeResult.Failure(QrEncodeError.DataTooLong);
        return EncodeSegmentsInternal(segments, chosenVersion, dataUsedBits, errorCorrectionLevel, opts);
    }

    internal static int GetNumRawDataModules(int version)
    {
        int result = (16 * version + 128) * version + 64;
        if (version >= 2)
        {
            int numAlign = version / 7 + 2;
            result -= (25 * numAlign - 10) * numAlign - 55;
            if (version >= 7) result -= 36;
        }
        return result;
    }

    internal static int GetNumDataCodewords(int version, QrErrorCorrectionLevel ecc)
    {
        int level = (int)ecc;
        return GetNumRawDataModules(version) / 8 - s_eccCodewordsPerBlock[level][version] * s_numErrorCorrectionBlocks[level][version];
    }

    internal static int GetEccCodewordsPerBlock(int version, QrErrorCorrectionLevel ecc) => s_eccCodewordsPerBlock[(int)ecc][version];
    internal static int GetNumErrorCorrectionBlocks(int version, QrErrorCorrectionLevel ecc) => s_numErrorCorrectionBlocks[(int)ecc][version];

    internal static int[] GetAlignmentPatternPositions(int version)
    {
        if (version == 1) return [];
        int numAlign = version / 7 + 2;
        int step = version == 32 ? 26 : (version * 4 + numAlign * 2 + 1) / (numAlign * 2 - 2) * 2;
        var result = new int[numAlign];
        result[0] = 6;
        for (int i = numAlign - 1, pos = version * 4 + 10; i >= 1; i--, pos -= step) result[i] = pos;
        return result;
    }

    private static QrEncodeError ValidateOptions(QrEncodeOptions opts)
    {
        if (opts.MinVersion < MinVersion || opts.MaxVersion > MaxVersion || opts.MinVersion > opts.MaxVersion)
            return QrEncodeError.InvalidVersionRange;
        if (opts.MaskPattern is { } mask && (mask < 0 || mask > 7))
            return QrEncodeError.InvalidMaskPattern;
        return QrEncodeError.None;
    }

    private static QrMatrix UnwrapOrThrow(QrEncodeResult result)
    {
        if (result.IsSuccess) return result.Matrix!;
        throw result.Error switch
        {
            QrEncodeError.Empty => new ArgumentException("QR code payload cannot be empty."),
            QrEncodeError.InvalidVersionRange => new ArgumentOutOfRangeException("options", "QR code version must be in 1..40 with MinVersion <= MaxVersion."),
            QrEncodeError.InvalidMaskPattern => new ArgumentOutOfRangeException("options", "QR code mask pattern must be in 0..7."),
            QrEncodeError.DataTooLong => new InvalidOperationException("Payload exceeds QR code capacity for the specified version range and error correction level."),
            _ => new InvalidOperationException($"QR encoding failed: {result.Error}."),
        };
    }

    private static QrEncodeResult EncodeSegmentsInternal(
        List<QrSegment> segments, int version, int dataUsedBits, QrErrorCorrectionLevel ecc, QrEncodeOptions opts)
    {
        if (opts.BoostErrorCorrection)
        {
            for (int candidate = (int)QrErrorCorrectionLevel.High; candidate > (int)ecc; candidate--)
            {
                var level = (QrErrorCorrectionLevel)candidate;
                if (dataUsedBits <= GetNumDataCodewords(version, level) * 8)
                {
                    ecc = level;
                    break;
                }
            }
        }

        int dataCapacityBytes = GetNumDataCodewords(version, ecc);
        int dataCapacityBits = dataCapacityBytes * 8;
        var bb = new QrBitBuffer(dataCapacityBytes);
        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            bb.AppendBits(seg.ModeBits, 4);
            int ccBits = seg.GetCharCountBits(version);
            if (ccBits > 0) bb.AppendBits(seg.NumChars, ccBits);
            bb.AppendBuffer(seg.Data);
        }

        bb.AppendBits(0, Math.Min(4, dataCapacityBits - bb.BitLength));
        bb.AppendBits(0, (8 - (bb.BitLength & 7)) & 7);
        for (int padByte = 0xEC; bb.BitLength < dataCapacityBits; padByte ^= 0xEC ^ 0x11)
        {
            bb.AppendBits(padByte, 8);
        }

        byte[] allCodewords = AddEccAndInterleave(bb.AsByteSpan(), version, ecc);
        int size = version * 4 + 17;
        var cells = new byte[size * size];

        DrawFunctionPatterns(cells, version, size, ecc);
        DrawCodewords(cells, size, allCodewords);

        int mask;
        if (opts.MaskPattern is { } forcedMask)
        {
            mask = forcedMask;
            ApplyMask(cells, size, mask);
            DrawFormatBits(cells, size, ecc, mask);
        }
        else
        {
            int bestMask = 0, minPenalty = int.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                ApplyMask(cells, size, m);
                DrawFormatBits(cells, size, ecc, m);
                int penalty = QrMaskEvaluator.ComputePenaltyScore(cells, size);
                if (penalty < minPenalty)
                {
                    minPenalty = penalty;
                    bestMask = m;
                }
                if (m < 7 || bestMask != 7) ApplyMask(cells, size, m);
            }
            mask = bestMask;
            if (mask != 7)
            {
                ApplyMask(cells, size, mask);
                DrawFormatBits(cells, size, ecc, mask);
            }
        }

        return QrEncodeResult.Success(new QrMatrix(version, ecc, mask, size, cells));
    }

    private static byte[] AddEccAndInterleave(ReadOnlySpan<byte> data, int version, QrErrorCorrectionLevel ecc)
    {
        int numBlocks = GetNumErrorCorrectionBlocks(version, ecc);
        int blockEccLen = GetEccCodewordsPerBlock(version, ecc);
        int rawCodewords = GetNumRawDataModules(version) / 8;
        int numShortBlocks = numBlocks - rawCodewords % numBlocks;
        int shortBlockLen = rawCodewords / numBlocks;
        int shortDataLen = shortBlockLen - blockEccLen;
        int totalDataLen = rawCodewords - numBlocks * blockEccLen;

        byte[] rsDiv = ReedSolomon.ComputeDivisor(blockEccLen);
        Span<byte> eccScratch = stackalloc byte[blockEccLen];
        var result = new byte[rawCodewords];

        for (int b = 0, k = 0; b < numBlocks; b++)
        {
            int dataLen = shortDataLen + (b < numShortBlocks ? 0 : 1);
            var blockData = data.Slice(k, dataLen);
            k += dataLen;

            for (int i = 0; i < shortDataLen; i++) result[i * numBlocks + b] = blockData[i];
            if (dataLen > shortDataLen) result[shortDataLen * numBlocks + (b - numShortBlocks)] = blockData[shortDataLen];

            ReedSolomon.ComputeRemainder(blockData, rsDiv, eccScratch);
            for (int i = 0; i < blockEccLen; i++) result[totalDataLen + i * numBlocks + b] = eccScratch[i];
        }
        return result;
    }

    private static void SetFunctionModule(byte[] cells, int size, int x, int y, bool isDark, QrModuleRole role)
        => cells[y * size + x] = QrMatrix.Pack(isDark, role, isFunction: true);

    private static void DrawFunctionPatterns(byte[] cells, int version, int size, QrErrorCorrectionLevel ecc)
    {
        for (int i = 0; i < size; i++)
        {
            bool dark = (i & 1) == 0;
            SetFunctionModule(cells, size, 6, i, dark, QrModuleRole.Timing);
            SetFunctionModule(cells, size, i, 6, dark, QrModuleRole.Timing);
        }

        DrawFinderPattern(cells, size, 3, 3);
        DrawFinderPattern(cells, size, size - 4, 3);
        DrawFinderPattern(cells, size, 3, size - 4);

        int[] alignPos = GetAlignmentPatternPositions(version);
        int numAlign = alignPos.Length;
        for (int i = 0; i < numAlign; i++)
        {
            for (int j = 0; j < numAlign; j++)
            {
                if ((i == 0 && j == 0) || (i == 0 && j == numAlign - 1) || (i == numAlign - 1 && j == 0)) continue;
                DrawAlignmentPattern(cells, size, alignPos[i], alignPos[j]);
            }
        }

        DrawFormatBits(cells, size, ecc, 0);
        DrawVersion(cells, version, size);
    }

    private static void DrawFinderPattern(byte[] cells, int size, int cx, int cy)
    {
        for (int dy = -4; dy <= 4; dy++)
        {
            int yy = cy + dy;
            if ((uint)yy >= (uint)size) continue;
            int absDy = Math.Abs(dy);
            for (int dx = -4; dx <= 4; dx++)
            {
                int xx = cx + dx;
                if ((uint)xx >= (uint)size) continue;
                int dist = Math.Max(Math.Abs(dx), absDy);
                bool isDark = dist != 2 && dist != 4;
                var role = dist <= 1 ? QrModuleRole.FinderInner : QrModuleRole.FinderOuter;
                SetFunctionModule(cells, size, xx, yy, isDark, role);
            }
        }
    }

    private static void DrawAlignmentPattern(byte[] cells, int size, int cx, int cy)
    {
        for (int dy = -2; dy <= 2; dy++)
        {
            int absDy = Math.Abs(dy);
            for (int dx = -2; dx <= 2; dx++)
            {
                int dist = Math.Max(Math.Abs(dx), absDy);
                SetFunctionModule(cells, size, cx + dx, cy + dy, dist != 1, QrModuleRole.Alignment);
            }
        }
    }

    private static void DrawFormatBits(byte[] cells, int size, QrErrorCorrectionLevel ecc, int mask)
    {
        int data = (s_formatBits[(int)ecc] << 3) | mask;
        int rem = data;
        for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
        int bits = ((data << 10) | rem) ^ 0x5412;

        for (int i = 0; i <= 5; i++) SetFunctionModule(cells, size, 8, i, ((bits >> i) & 1) != 0, QrModuleRole.Format);
        SetFunctionModule(cells, size, 8, 7, ((bits >> 6) & 1) != 0, QrModuleRole.Format);
        SetFunctionModule(cells, size, 8, 8, ((bits >> 7) & 1) != 0, QrModuleRole.Format);
        SetFunctionModule(cells, size, 7, 8, ((bits >> 8) & 1) != 0, QrModuleRole.Format);
        for (int i = 9; i < 15; i++) SetFunctionModule(cells, size, 14 - i, 8, ((bits >> i) & 1) != 0, QrModuleRole.Format);

        for (int i = 0; i < 8; i++) SetFunctionModule(cells, size, size - 1 - i, 8, ((bits >> i) & 1) != 0, QrModuleRole.Format);
        for (int i = 8; i < 15; i++) SetFunctionModule(cells, size, 8, size - 15 + i, ((bits >> i) & 1) != 0, QrModuleRole.Format);
        SetFunctionModule(cells, size, 8, size - 8, true, QrModuleRole.Format);
    }

    private static void DrawVersion(byte[] cells, int version, int size)
    {
        if (version < 7) return;
        int rem = version;
        for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
        int bits = (version << 12) | rem;

        for (int i = 0; i < 18; i++)
        {
            bool bit = ((bits >> i) & 1) != 0;
            int a = size - 11 + i % 3;
            int b = i / 3;
            SetFunctionModule(cells, size, a, b, bit, QrModuleRole.Version);
            SetFunctionModule(cells, size, b, a, bit, QrModuleRole.Version);
        }
    }

    private static void DrawCodewords(byte[] cells, int size, byte[] data)
    {
        int bitIdx = 0, totalBits = data.Length * 8;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;
            bool upward = ((right + 1) & 2) == 0;
            for (int vert = 0; vert < size; vert++)
            {
                int y = upward ? size - 1 - vert : vert;
                int rowOffset = y * size;
                for (int j = 0; j < 2; j++)
                {
                    int idx = rowOffset + (right - j);
                    if ((cells[idx] & QrMatrix.FunctionBit) == 0 && bitIdx < totalBits)
                    {
                        if (((data[bitIdx >> 3] >> (7 - (bitIdx & 7))) & 1) != 0) cells[idx] = QrMatrix.DarkBit;
                        bitIdx++;
                    }
                }
            }
        }
    }

    private static void ApplyMask(byte[] cells, int size, int mask)
    {
        switch (mask)
        {
            case 0:
                for (int y = 0; y < size; y++)
                    for (int x = y & 1; x < size; x += 2)
                        if ((cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                break;
            case 1:
                for (int y = 0; y < size; y += 2)
                    for (int x = 0; x < size; x++)
                        if ((cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                break;
            case 2:
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x += 3)
                        if ((cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                break;
            case 3:
                for (int y = 0; y < size; y++)
                    for (int x = (3 - (y % 3)) % 3; x < size; x += 3)
                        if ((cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                break;
            case 4:
                for (int y = 0; y < size; y++)
                {
                    int yHalf = (y >> 1) & 1;
                    for (int x = 0; x < size; x++)
                        if (((x / 3 + yHalf) & 1) == 0 && (cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                }
                break;
            case 5:
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int xy = x * y;
                        if (((xy & 1) + xy % 3) == 0 && (cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                    }
                break;
            case 6:
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int xy = x * y;
                        if ((((xy & 1) + xy % 3) & 1) == 0 && (cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                    }
                break;
            case 7:
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        if (((((x + y) & 1) + (x * y) % 3) & 1) == 0 && (cells[y * size + x] & QrMatrix.FunctionBit) == 0) cells[y * size + x] ^= QrMatrix.DarkBit;
                break;
        }
    }
}
