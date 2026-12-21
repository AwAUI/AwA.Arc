using System.Runtime.CompilerServices;
using AwA.Arc.Barcode;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.QrCode;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class BarcodeDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("barcode", BuildSpec);

    public static ComponentPageSpec BuildSpec()
    {
        ArcQrCodeControls.Register();
        return new(
            [
                new(
                    "Linear barcode symbologies",
                    "Zero-dependency retained-vector barcodes supporting Code 128, Code 39, EAN-13/8, UPC-A, ITF, and Codabar with SVG/PNG export.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new AwA.Arc.QrCode.Barcode { Value = "AWA-ARC-2026", Symbology = BarcodeSymbology.Code128, Width = 240f, Height = 82f },
                            new AwA.Arc.QrCode.Barcode { Value = "400638133393", Symbology = BarcodeSymbology.Ean13, Width = 220f, Height = 82f },
                        ],
                    },
                    """
                    using AwA.Arc.Barcode;
                    using AwA.Arc.QrCode;

                    ArcQrCodeControls.Register();
                    new Barcode { Value = "AWA-ARC-2026", Symbology = BarcodeSymbology.Code128, Width = 240f, Height = 82f };
                    new Barcode { Value = "400638133393", Symbology = BarcodeSymbology.Ean13, Width = 220f, Height = 82f };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "string?", "null", "Payload encoded into bars (auto-computes check digits for EAN/UPC when omitted)."),
                new("Symbology", "BarcodeSymbology", "Code128", "Code128, Code128B, Code128C, Code39, Ean13, Ean8, UpcA, Itf, or Codabar."),
                new("Width / Height", "float", "260 / 84", "Surface size in logical pixels."),
                new("ShowText", "bool", "true", "Displays human-readable text beneath the bars."),
                new("ToSvg()", "string?", "—", "Exports the rendered barcode as an SVG document."),
            ]);
    }
}
