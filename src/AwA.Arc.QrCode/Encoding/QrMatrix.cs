using System;

namespace AwA.Arc.Qr;

/// <summary>
/// Immutable grid of dark and light modules produced by <see cref="QrEncoder"/>, together with each module's
/// structural role. Zero UI dependencies; thread-safe and exportable directly to SVG.
/// </summary>
public sealed class QrMatrix
{
    internal const byte DarkBit = 1 << 0;
    internal const int RoleShift = 1;
    internal const byte RoleMask = 0x07;
    internal const byte FunctionBit = 1 << 4;

    private readonly byte[] _cells;

    internal QrMatrix(int version, QrErrorCorrectionLevel errorCorrectionLevel, int maskPattern, int size, byte[] cells)
    {
        Version = version;
        ErrorCorrectionLevel = errorCorrectionLevel;
        MaskPattern = maskPattern;
        Size = size;
        _cells = cells;
    }

    public int Version { get; }
    public QrErrorCorrectionLevel ErrorCorrectionLevel { get; }
    public int MaskPattern { get; }
    public int Size { get; }
    internal ReadOnlySpan<byte> RawCells => _cells;

    public bool this[int x, int y] => GetModule(x, y);

    public bool GetModule(int x, int y)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size) return false;
        return (_cells[y * Size + x] & DarkBit) != 0;
    }

    public QrModuleRole GetModuleRole(int x, int y)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size) return QrModuleRole.Data;
        return (QrModuleRole)((_cells[y * Size + x] >> RoleShift) & RoleMask);
    }

    public bool IsFunctionModule(int x, int y)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size) return false;
        return (_cells[y * Size + x] & FunctionBit) != 0;
    }

    public bool IsFinderPattern(int x, int y)
    {
        var role = GetModuleRole(x, y);
        return role is QrModuleRole.FinderOuter or QrModuleRole.FinderInner;
    }

    internal static bool IsDarkCell(byte cell) => (cell & DarkBit) != 0;
    internal static bool IsFunctionCell(byte cell) => (cell & FunctionBit) != 0;
    internal static QrModuleRole RoleOf(byte cell) => (QrModuleRole)((cell >> RoleShift) & RoleMask);
    internal static bool IsFinderCell(byte cell) => RoleOf(cell) is QrModuleRole.FinderOuter or QrModuleRole.FinderInner;

    internal static byte Pack(bool isDark, QrModuleRole role, bool isFunction)
        => (byte)((isDark ? DarkBit : 0) | (((byte)role & RoleMask) << RoleShift) | (isFunction ? FunctionBit : 0));

    public string ToSvg(QrSvgOptions? options = null) => QrSvgExporter.ToSvg(this, options);

    /// <summary>Exports this QR matrix to a pure-.NET zero-dependency RFC 2083 PNG byte array.</summary>
    public byte[] ToPng(QrPngOptions? options = null) => PngEncoder.EncodeQr(this, options);
}
