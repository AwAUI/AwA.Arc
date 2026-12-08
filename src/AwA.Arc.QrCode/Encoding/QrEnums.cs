namespace AwA.Arc.Qr;

/// <summary>Error correction level of a QR Code symbol (ISO/IEC 18004).</summary>
public enum QrErrorCorrectionLevel
{
    /// <summary>Recovers approximately 7% of codewords.</summary>
    Low = 0,
    /// <summary>Recovers approximately 15% of codewords (default).</summary>
    Medium = 1,
    /// <summary>Recovers approximately 25% of codewords.</summary>
    Quartile = 2,
    /// <summary>Recovers approximately 30% of codewords; recommended with centered icons.</summary>
    High = 3,
}

/// <summary>Reason why QR code encoding did not produce a matrix.</summary>
public enum QrEncodeError
{
    None = 0,
    Empty = 1,
    DataTooLong = 2,
    InvalidVersionRange = 3,
    InvalidMaskPattern = 4,
}

/// <summary>Functional role of a module in a <see cref="QrMatrix"/>.</summary>
public enum QrModuleRole : byte
{
    Data = 0,
    FinderOuter = 1,
    FinderInner = 2,
    Alignment = 3,
    Timing = 4,
    Format = 5,
    Version = 6,
}
