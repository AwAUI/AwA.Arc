using System.Runtime.CompilerServices;
using AwA.Arc.Barcode;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.QrCode;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class BarcodeScannerInputDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("barcode-scanner-input", BuildSpec);

    public static ComponentPageSpec BuildSpec()
    {
        ArcQrCodeControls.Register();
        return new(
            [
                new(
                    "HID wedge & validated scanner input",
                    "Detects rapid scanner keystroke bursts, strips prefixes/suffixes, validates symbology check digits, suppresses duplicates, and keeps scan history.",
                    toasts => new BarcodeScannerInput
                    {
                        Class = "w-full max-w-lg",
                        ExpectedSymbology = BarcodeSymbology.Code128,
                        Placeholder = "Scan or type Code 128 and press Enter...",
                        OnScan = rec => toasts.Show(new ToastOptions { Title = "Scanned", Description = rec.Value, Tone = ToastTone.Success, DurationMs = 2000 }),
                        OnDuplicateScan = rec => toasts.Show(new ToastOptions { Title = "Duplicate suppressed", Description = rec.Value, Tone = ToastTone.Warning, DurationMs = 2000 }),
                        OnInvalidScan = rec => toasts.Show(new ToastOptions { Title = "Invalid barcode", Description = rec.ErrorMessage ?? rec.Value, Tone = ToastTone.Danger, DurationMs = 2200 }),
                    },
                    """
                    using AwA.Arc.Barcode;
                    using AwA.Arc.QrCode;

                    ArcQrCodeControls.Register();
                    new BarcodeScannerInput
                    {
                        ExpectedSymbology = BarcodeSymbology.Code128,
                        ShowCameraButton = true,
                        ShowHistory = true,
                        OnScan = record => HandleScan(record.Value),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("ExpectedSymbology", "BarcodeSymbology?", "null", "Optional symbology validation via BarcodeEncoder.TryEncode."),
                new("BurstThresholdMs", "double", "50", "Maximum inter-keystroke delay classified as HID wedge burst."),
                new("Prefix / Suffix", "string?", "null", "Control prefixes/suffixes stripped from raw scans (e.g. ]C1)."),
                new("DuplicateCooldown", "TimeSpan", "2s", "Suppression window for duplicate accepted values."),
                new("CameraProvider", "IBarcodeCameraProvider?", "null", "Optional platform camera scanner integration."),
                new("OnScan / OnInvalidScan / OnDuplicateScan", "Action<BarcodeScanRecord>?", "null", "Lifecycle callbacks for scan outcomes."),
            ]);
    }
}
