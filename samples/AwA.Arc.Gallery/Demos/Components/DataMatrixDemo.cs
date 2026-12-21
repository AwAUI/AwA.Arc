using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.QrCode;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class DataMatrixDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("data-matrix", BuildSpec);

    public static ComponentPageSpec BuildSpec()
    {
        ArcQrCodeControls.Register();
        return new(
            [
                new(
                    "ECC 200 Data Matrix",
                    "Compact ISO/IEC 16022 2D barcode ideal for electronics labels, pharmaceuticals, and logistics tags.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new AwA.Arc.QrCode.DataMatrix { Value = "LOT-2026-12-A09", Size = 136f, Caption = "LOT-2026-12-A09" },
                            new AwA.Arc.QrCode.DataMatrix { Value = "https://awaui.com/arc", Size = 136f, ColorScheme = QrColorScheme.Adaptive, Caption = "Adaptive theme" },
                        ],
                    },
                    """
                    using AwA.Arc.QrCode;

                    ArcQrCodeControls.Register();
                    new DataMatrix
                    {
                        Value = "LOT-2026-12-A09",
                        Size = 136f,
                        Caption = "LOT-2026-12-A09",
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "string?", "null", "Text payload encoded into the ECC 200 symbol."),
                new("Size", "float", "160", "Square symbol dimension in logical pixels."),
                new("QuietZoneModules", "int", "2", "Quiet zone border thickness measured in modules."),
                new("ColorScheme", "QrColorScheme", "Scannable", "High-contrast Scannable or theme-reactive Adaptive palette."),
                new("Caption", "string?", "null", "Optional human-readable label beneath the symbol."),
            ]);
    }
}
