namespace AwA.Arc.Barcode;

/// <summary>Supported 1D linear barcode symbologies.</summary>
public enum BarcodeSymbology
{
    /// <summary>Code 128 automatic switching between Code Set B and Code Set C (ISO/IEC 15417).</summary>
    Code128 = 0,
    /// <summary>Code 128 Code Set B (ASCII 32..127).</summary>
    Code128B = 1,
    /// <summary>Code 128 Code Set C (even-length numeric digit pairs).</summary>
    Code128C = 2,
    /// <summary>Code 39 alphanumeric (ISO/IEC 16388).</summary>
    Code39 = 3,
    /// <summary>EAN-13 retail barcode (12 digits auto-check or 13 digits validated).</summary>
    Ean13 = 4,
    /// <summary>EAN-8 compact retail barcode (7 digits auto-check or 8 digits validated).</summary>
    Ean8 = 5,
    /// <summary>UPC-A North American retail barcode (11 digits auto-check or 12 digits validated).</summary>
    UpcA = 6,
    /// <summary>Interleaved 2 of 5 (even-length numeric digits, ISO/IEC 16390).</summary>
    Itf = 7,
    /// <summary>Codabar (digits and <c>- $ : / . +</c>, optional A–D start/stop delimiters).</summary>
    Codabar = 8,
}

/// <summary>Reason why linear barcode encoding failed.</summary>
public enum BarcodeEncodeError
{
    None = 0,
    Empty = 1,
    InvalidCharacter = 2,
    InvalidLength = 3,
    InvalidCheckDigit = 4,
    OddLength = 5,
}

/// <summary>Horizontal alignment for human-readable text/caption below barcodes and 2D codes.</summary>
public enum BarcodeTextAlignment
{
    Left = 0,
    Center = 1,
    Right = 2,
}
