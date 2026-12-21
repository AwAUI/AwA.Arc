using System;
using AwA.Arc.Qr;

namespace AwA.Arc.Barcode;

/// <summary>Immutable 1D barcode module sequence produced by <see cref="BarcodeEncoder"/>.</summary>
public sealed class BarcodeData
{
    private readonly byte[] _modules;

    internal BarcodeData(BarcodeSymbology symbology, string value, string displayText, char? checkDigit, byte[] modules)
    {
        Symbology = symbology;
        Value = value;
        DisplayText = displayText;
        CheckDigit = checkDigit;
        _modules = modules;
    }

    public BarcodeSymbology Symbology { get; }
    public string Value { get; }
    public string DisplayText { get; }
    public char? CheckDigit { get; }
    public int ModuleCount => _modules.Length;
    internal ReadOnlySpan<byte> RawModules => _modules;

    /// <summary>Returns true when module <paramref name="index"/> is a dark bar.</summary>
    public bool this[int index] => (uint)index < (uint)_modules.Length && _modules[index] != 0;

    public string ToSvg(BarcodeSvgOptions? options = null) => BarcodeSvgExporter.ToSvg(this, options);

    public byte[] ToPng(BarcodePngOptions? options = null) => PngEncoder.EncodeBarcode(this, options);
}

/// <summary>Result returned by <see cref="BarcodeEncoder.TryEncode"/>.</summary>
public readonly record struct BarcodeEncodeResult(
    bool IsSuccess,
    BarcodeData? Data,
    BarcodeEncodeError Error,
    string? ErrorMessage)
{
    public static BarcodeEncodeResult Success(BarcodeData data) => new(true, data, BarcodeEncodeError.None, null);
    public static BarcodeEncodeResult Failure(BarcodeEncodeError error, string message) => new(false, null, error, message);
}
