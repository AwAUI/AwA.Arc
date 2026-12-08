using System;

namespace AwA.Arc.Qr;

/// <summary>Options controlling ISO/IEC 18004 QR Code encoding in <see cref="QrEncoder"/>.</summary>
public sealed record QrEncodeOptions
{
    public static QrEncodeOptions Default { get; } = new();
    public int MinVersion { get; init; } = QrEncoder.MinVersion;
    public int MaxVersion { get; init; } = QrEncoder.MaxVersion;
    public bool BoostErrorCorrection { get; init; } = true;
    public int? MaskPattern { get; init; }
    public bool IncludeUtf8Eci { get; init; }
}

/// <summary>Result of <see cref="QrEncoder.TryEncode"/> or <see cref="QrEncoder.TryEncodeBytes"/>.</summary>
public readonly struct QrEncodeResult
{
    private QrEncodeResult(QrMatrix? matrix, QrEncodeError error)
    {
        Matrix = matrix;
        Error = error;
    }

    public QrMatrix? Matrix { get; }
    public QrEncodeError Error { get; }
    public bool IsSuccess => Error == QrEncodeError.None && Matrix is not null;

    internal static QrEncodeResult Success(QrMatrix matrix) => new(matrix, QrEncodeError.None);
    internal static QrEncodeResult Failure(QrEncodeError error) => new(null, error);
}
