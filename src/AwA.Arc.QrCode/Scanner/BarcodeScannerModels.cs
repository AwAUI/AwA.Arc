using System;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Barcode;

namespace AwA.Arc.QrCode;

/// <summary>Input source classification for a barcode scan event.</summary>
public enum BarcodeScanSource
{
    Keyboard = 0,
    /// <summary>Detected via rapid HID wedge scanner keystroke burst.</summary>
    Scanner = 1,
    /// <summary>Captured through <see cref="IBarcodeCameraProvider"/>.</summary>
    Camera = 2,
    /// <summary>Submitted programmatically or via explicit submit button.</summary>
    Manual = 3,
}

/// <summary>Validation and deduplication outcome of a scan event.</summary>
public enum BarcodeScanStatus
{
    Accepted = 0,
    Invalid = 1,
    Duplicate = 2,
}

/// <summary>Lifecycle state of the pluggable camera barcode scanner.</summary>
public enum BarcodeCameraState
{
    Idle = 0,
    CheckingPermission = 1,
    PermissionDenied = 2,
    Scanning = 3,
    Timeout = 4,
    Unsupported = 5,
    Error = 6,
}

/// <summary>Permission result returned by <see cref="IBarcodeCameraProvider.RequestPermissionAsync"/>.</summary>
public enum BarcodeCameraPermissionResult
{
    Granted = 0,
    Denied = 1,
    Unsupported = 2,
}

/// <summary>Result payload produced by <see cref="IBarcodeCameraProvider.ScanAsync"/>.</summary>
public sealed record BarcodeCameraScanResult(
    BarcodeCameraState State,
    string? Value = null,
    BarcodeSymbology? Symbology = null,
    string? ErrorMessage = null);

/// <summary>Recorded entry in <see cref="BarcodeScannerInput"/> scan history.</summary>
public sealed record BarcodeScanRecord(
    string Id,
    string Value,
    DateTimeOffset Timestamp,
    BarcodeScanSource Source,
    BarcodeScanStatus Status,
    string? ErrorMessage = null,
    BarcodeSymbology? Symbology = null);

/// <summary>
/// Platform-agnostic camera scanning abstraction for <see cref="BarcodeScannerInput"/>.
/// Implementations can wrap native camera APIs without adding platform dependencies to <c>AwA.Arc.QrCode</c>.
/// </summary>
public interface IBarcodeCameraProvider
{
    /// <summary>Whether camera scanning is supported on the current host/device.</summary>
    bool IsSupported { get; }

    /// <summary>Requests camera permission prior to scanning.</summary>
    Task<BarcodeCameraPermissionResult> RequestPermissionAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts a camera scan session with the requested timeout.</summary>
    Task<BarcodeCameraScanResult> ScanAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}
