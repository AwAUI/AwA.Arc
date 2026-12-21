using System;
using System.Collections.Generic;
using AwA.Arc.Barcode;
using AwA.Arc.DataMatrix;
using AwA.Arc.Qr;

namespace AwA.Arc.Reporting;

/// <summary>Encodes barcode/2D matrix payloads for reporting using <c>AwA.Arc.QrCode</c> encoders.</summary>
internal static class ReportBarcodeHelper
{
    internal readonly record struct EncodedBarcode(
        bool Success,
        bool[]? Modules,
        int Width,
        int Height,
        string DisplayText,
        string? Error);

    internal static EncodedBarcode Encode(ReportBarcodeType type, string? rawValue)
    {
        string value = rawValue ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return new EncodedBarcode(false, null, 0, 0, string.Empty, "Barcode value is empty.");
        }

        switch (type)
        {
            case ReportBarcodeType.QrCode:
            {
                QrEncodeResult result = QrEncoder.TryEncode(value, QrErrorCorrectionLevel.Medium);
                if (!result.IsSuccess || result.Matrix is null)
                {
                    return new EncodedBarcode(false, null, 0, 0, value, $"QR encode error: {result.Error}");
                }
                QrMatrix m = result.Matrix;
                int s = m.Size;
                bool[] bits = new bool[s * s];
                for (int y = 0; y < s; y++)
                {
                    int row = y * s;
                    for (int x = 0; x < s; x++)
                    {
                        bits[row + x] = m.GetModule(x, y);
                    }
                }
                return new EncodedBarcode(true, bits, s, s, value, null);
            }
            case ReportBarcodeType.DataMatrix:
            {
                DataMatrixEncodeResult result = DataMatrixEncoder.TryEncode(value);
                if (!result.IsSuccess || result.Symbol is null)
                {
                    return new EncodedBarcode(false, null, 0, 0, value, result.ErrorMessage ?? "DataMatrix encode error.");
                }
                DataMatrixSymbol sym = result.Symbol;
                int w = sym.Width;
                int h = sym.Height;
                bool[] bits = new bool[w * h];
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        bits[row + x] = sym.GetModule(x, y);
                    }
                }
                return new EncodedBarcode(true, bits, w, h, value, null);
            }
            case ReportBarcodeType.Ean13:
                return EncodeLinear(BarcodeSymbology.Ean13, value);
            case ReportBarcodeType.Code39:
                return EncodeLinear(BarcodeSymbology.Code39, value);
            default:
                return EncodeLinear(BarcodeSymbology.Code128, value);
        }
    }

    private static EncodedBarcode EncodeLinear(BarcodeSymbology symbology, string value)
    {
        BarcodeEncodeResult result = BarcodeEncoder.TryEncode(value, symbology);
        if (!result.IsSuccess || result.Data is null)
        {
            return new EncodedBarcode(false, null, 0, 0, value, result.ErrorMessage ?? "Barcode encode error.");
        }
        BarcodeData data = result.Data;
        int n = data.ModuleCount;
        bool[] bits = new bool[n];
        for (int i = 0; i < n; i++)
        {
            bits[i] = data[i];
        }
        return new EncodedBarcode(true, bits, n, 1, data.DisplayText, null);
    }
}
