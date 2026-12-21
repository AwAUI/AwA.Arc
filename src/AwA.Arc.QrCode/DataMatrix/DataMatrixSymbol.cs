using System;
using AwA.Arc.Qr;

namespace AwA.Arc.DataMatrix;

/// <summary>Reason why Data Matrix ECC 200 encoding failed.</summary>
public enum DataMatrixEncodeError
{
    None = 0,
    Empty = 1,
    DataTooLong = 2,
}

/// <summary>Immutable ISO/IEC 16022 Data Matrix (ECC 200) symbol grid.</summary>
public sealed class DataMatrixSymbol
{
    private readonly byte[] _cells;

    internal DataMatrixSymbol(int width, int height, int dataRegionsX, int dataRegionsY, byte[] cells)
    {
        Width = width;
        Height = height;
        DataRegionsX = dataRegionsX;
        DataRegionsY = dataRegionsY;
        _cells = cells;
    }

    public int Width { get; }
    public int Height { get; }
    public int DataRegionsX { get; }
    public int DataRegionsY { get; }
    internal ReadOnlySpan<byte> RawCells => _cells;

    public bool this[int x, int y] => GetModule(x, y);

    public bool GetModule(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return false;
        return _cells[y * Width + x] != 0;
    }

    public string ToSvg(DataMatrixSvgOptions? options = null) => DataMatrixSvgExporter.ToSvg(this, options);

    public byte[] ToPng(DataMatrixPngOptions? options = null) => PngEncoder.EncodeDataMatrix(this, options);
}

/// <summary>Result returned by <see cref="DataMatrixEncoder.TryEncode"/>.</summary>
public readonly record struct DataMatrixEncodeResult(
    bool IsSuccess,
    DataMatrixSymbol? Symbol,
    DataMatrixEncodeError Error,
    string? ErrorMessage)
{
    public static DataMatrixEncodeResult Success(DataMatrixSymbol symbol) => new(true, symbol, DataMatrixEncodeError.None, null);
    public static DataMatrixEncodeResult Failure(DataMatrixEncodeError error, string message) => new(false, null, error, message);
}
