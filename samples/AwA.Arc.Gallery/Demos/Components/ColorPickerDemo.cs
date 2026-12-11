using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UiColor = AwAUI.Color;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="ColorPicker"/>, overriding <c>"color-picker"</c>
/// with an interactive Playground (2D SV pad, Hue &amp; Alpha rails, HEX/RGB/HSL/OKLCH format switcher,
/// live WCAG contrast ratio &amp; AA/AAA badge, Copy → Check, curated + saved swatches, and motion compliance),
/// a live Arc theme accent studio, and a compact custom palette demo.
/// </summary>
public static partial class ColorPickerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("color-picker", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "ColorPicker",
            [
                new PlaygroundKnob(
                    "Format",
                    PlaygroundKnobKind.Choice,
                    "Hex",
                    Group: "Format",
                    Choices:
                    [
                        new("Hex", "HEX"),
                        new("Rgb", "RGB"),
                        new("Hsl", "HSL"),
                        new("Oklch", "OKLCH"),
                    ]),
                new PlaygroundKnob("ShowAlpha", PlaygroundKnobKind.Switch, true, Group: "Rails"),
                new PlaygroundKnob("ShowContrast", PlaygroundKnobKind.Switch, true, Group: "Readout"),
                new PlaygroundKnob("ShowCopyButton", PlaygroundKnobKind.Switch, true, Group: "Field"),
                new PlaygroundKnob("ShowOklchInfo", PlaygroundKnobKind.Switch, true, Group: "Readout"),
                new PlaygroundKnob("AllowSaveSwatches", PlaygroundKnobKind.Switch, true, Group: "Swatches"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, toasts) => new PlaygroundHost
            {
                Format = ParseFormat(KnobString(values, "Format", "Hex")),
                ShowAlpha = KnobBool(values, "ShowAlpha", true),
                ShowContrast = KnobBool(values, "ShowContrast", true),
                ShowCopyButton = KnobBool(values, "ShowCopyButton", true),
                ShowOklchInfo = KnobBool(values, "ShowOklchInfo", true),
                AllowSaveSwatches = KnobBool(values, "AllowSaveSwatches", true),
                Motion = ParseMotion(KnobString(values, "Motion", "Full")),
                Toasts = toasts,
            },
            values =>
            {
                string format = KnobString(values, "Format", "Hex");
                bool alpha = KnobBool(values, "ShowAlpha", true);
                bool contrast = KnobBool(values, "ShowContrast", true);
                bool copy = KnobBool(values, "ShowCopyButton", true);
                bool oklch = KnobBool(values, "ShowOklchInfo", true);
                bool save = KnobBool(values, "AllowSaveSwatches", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<ColorPicker Label=\"Accent\" DefaultColor=\"@Color.Parse(&quot;#2F6BFF&quot;)\"");
                if (!string.Equals(format, "Hex", StringComparison.Ordinal)) sb.Append($" DefaultFormat=\"ColorPickerFormat.{format}\"");
                if (!alpha) sb.Append(" ShowAlpha=\"false\"");
                if (!contrast) sb.Append(" ShowContrast=\"false\"");
                if (!copy) sb.Append(" ShowCopyButton=\"false\"");
                if (!oklch) sb.Append(" ShowOklchInfo=\"false\"");
                if (save) sb.Append(" AllowSaveSwatches=\"true\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string format = KnobString(values, "Format", "Hex");
                bool alpha = KnobBool(values, "ShowAlpha", true);
                bool contrast = KnobBool(values, "ShowContrast", true);
                bool copy = KnobBool(values, "ShowCopyButton", true);
                bool oklch = KnobBool(values, "ShowOklchInfo", true);
                bool save = KnobBool(values, "AllowSaveSwatches", true);

                var sb = new StringBuilder();
                sb.AppendLine("new ColorPicker");
                sb.AppendLine("{");
                sb.AppendLine("    Label = \"Accent\",");
                sb.AppendLine("    DefaultColor = Color.Parse(\"#2F6BFF\"),");
                if (!string.Equals(format, "Hex", StringComparison.Ordinal)) sb.AppendLine($"    DefaultFormat = ColorPickerFormat.{format},");
                if (!alpha) sb.AppendLine("    ShowAlpha = false,");
                if (!contrast) sb.AppendLine("    ShowContrast = false,");
                if (!copy) sb.AppendLine("    ShowCopyButton = false,");
                if (!oklch) sb.AppendLine("    ShowOklchInfo = false,");
                if (save) sb.AppendLine("    AllowSaveSwatches = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive ColorPicker",
                    "Full 2D Saturation/Value color pad, spectrum Hue & Alpha checkerboard rails, HEX/RGB/HSL/OKLCH format switcher with tolerant parser, live WCAG contrast readout (AAA/AA/AA large/Fails), Copy → Check, and curated + saved swatches — rendered on retained DrawingSurfaces with 0 per-frame DOM rebuilds during 60/120Hz drags.",
                    toasts => new PlaygroundHost { Toasts = toasts },
                    """
                    new ColorPicker
                    {
                        Label = "Accent",
                        DefaultColor = Color.Parse("#2F6BFF"),
                        ShowAlpha = true,
                        ShowContrast = true,
                        AllowSaveSwatches = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    <ColorPicker Label="Accent" DefaultColor="@Color.Parse(&quot;#2F6BFF&quot;)" AllowSaveSwatches="true" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Live theme accent studio",
                    "Drag the 2D pad or Hue rail and apply the picked color directly as the live OKLCH accent seed for the entire gallery.",
                    toasts => new ThemeAccentStudio { Toasts = toasts },
                    """
                    new ColorPicker
                    {
                        Color = _picked.Value,
                        ColorChanged = c => _picked.Value = c,
                        Label = "Theme Accent",
                        ShowAlpha = false,
                    };
                    """,
                    AwauiCode: """
                    <ColorPicker Color="@_picked.Value" ColorChanged="c => _picked.Value = c" Label="Theme Accent" ShowAlpha="false" />
                    """),
                new ComponentDemoSection(
                    "Custom editorial palette & dark contrast",
                    "Supply a curated Swatches list and an explicit dark ContrastBackground to verify AAA/AA legibility for dark-surface tokens.",
                    toasts => new EditorialPaletteDemo { Toasts = toasts },
                    """
                    new ColorPicker
                    {
                        DefaultColor = Color.Parse("#38BDF8"),
                        ContrastBackground = Color.Parse("#0F172A"),
                        AgainstBackgroundText = "on Slate 900",
                        Swatches = editorialSwatches,
                    };
                    """,
                    AwauiCode: """
                    <ColorPicker DefaultColor="@Color.Parse(&quot;#38BDF8&quot;)" ContrastBackground="@Color.Parse(&quot;#0F172A&quot;)" AgainstBackgroundText="on Slate 900" />
                    """),
            ],
            [
                new("Color", "Color?", "null", "Controlled selected color. Leave null for uncontrolled mode."),
                new("DefaultColor", "Color?", "Arc Blue", "Initial color when uncontrolled."),
                new("ColorChanged", "Action<Color>?", "null", "Callback invoked when the selected color changes."),
                new("Format", "ColorPickerFormat?", "null", "Controlled value field format (Hex, Rgb, Hsl, Oklch)."),
                new("DefaultFormat", "ColorPickerFormat", "Hex", "Initial value field format when uncontrolled."),
                new("FormatChanged", "Action<ColorPickerFormat>?", "null", "Callback invoked when the active format cycles."),
                new("ShowAlpha", "bool", "true", "Shows or hides the Alpha/Opacity slider with checkerboard backdrop."),
                new("ShowContrast", "bool", "true", "Shows or hides the live WCAG 2.1 contrast sample, ratio counter, and grade pill."),
                new("ContrastBackground", "Color?", "null", "Explicit background for WCAG contrast; when null, provides a Light/Dark toggle."),
                new("ShowCopyButton", "bool", "true", "Shows or hides the Copy → Check button next to the value input."),
                new("ShowOklchInfo", "bool", "true", "Displays the live OKLCH (L, C, H) numeric readout strip."),
                new("Swatches", "IReadOnlyList<Color>?", "8 Arc accents", "Curated preset swatches displayed with active ring."),
                new("AllowSaveSwatches", "bool", "false", "Enables the dashed '+' save-swatch button and reorderable/removable saved swatches row."),
                new("MaxSwatches", "int", "7", "Maximum saved swatches retained (newest first)."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides global motion level (Full, Reduced, Off)."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ColorPickerFormat ParseFormat(string value) => value switch
    {
        "Rgb" => ColorPickerFormat.Rgb,
        "Hsl" => ColorPickerFormat.Hsl,
        "Oklch" => ColorPickerFormat.Oklch,
        _ => ColorPickerFormat.Hex,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private sealed partial class PlaygroundHost : Component
    {
        private readonly State<UiColor> _color = new(UiColor.Parse("#2F6BFF"));
        private readonly State<IReadOnlyList<ColorSwatch>> _saved = new(new[]
        {
            ColorSwatch.Create(UiColor.Parse("#2F6BFF")),
            ColorSwatch.Create(UiColor.Parse("#10B981")),
            ColorSwatch.Create(UiColor.Parse("#F59E0B")),
        });

        public ColorPickerFormat Format { get; set; } = ColorPickerFormat.Hex;
        public bool ShowAlpha { get; set; } = true;
        public bool ShowContrast { get; set; } = true;
        public bool ShowCopyButton { get; set; } = true;
        public bool ShowOklchInfo { get; set; } = true;
        public bool AllowSaveSwatches { get; set; } = true;
        public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;
        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new Div
        {
            Class = "flex flex-col items-center gap-3",
            Children =
            [
                new ColorPicker
                {
                    Label = "Accent",
                    DefaultColor = _color.Peek(),
                    DefaultFormat = Format,
                    ShowAlpha = ShowAlpha,
                    ShowContrast = ShowContrast,
                    ShowCopyButton = ShowCopyButton,
                    ShowOklchInfo = ShowOklchInfo,
                    AllowSaveSwatches = AllowSaveSwatches,
                    SavedSwatches = AllowSaveSwatches ? _saved.Value : null,
                    SavedSwatchesChanged = AllowSaveSwatches ? next => _saved.Value = next : null,
                    MotionLevelOverride = Motion,
                    OnCopy = text => Toasts?.Show("Copied color", text, ToastTone.Success, 1600),
                },
            ],
        };
    }

    private sealed partial class ThemeAccentStudio : Component
    {
        private readonly State<UiColor> _picked = new(ArcPalette.GetSeed(ArcAccentPreset.Violet));

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var chosen = _picked.Value;
            string hex = Oklch.ToCssHex(chosen);
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new ColorPicker
                    {
                        Label = "Theme Accent",
                        Color = chosen,
                        ColorChanged = next => _picked.Value = next,
                        ShowAlpha = false,
                        OnCopy = text => Toasts?.Show("Copied", text, ToastTone.Success, 1500),
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    var c = _picked.Peek();
                                    ArcTheme.Apply(t => t.Accent(c));
                                    Toasts?.Show("Accent applied", $"Seed updated to {Oklch.ToCssHex(c)}", ToastTone.Success);
                                },
                                Children = [new UIText($"Apply {hex} to theme")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    var blue = ArcPalette.GetSeed(ArcAccentPreset.Blue);
                                    _picked.Value = blue;
                                    ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
                                },
                                Children = [new UIText("Reset to Blue")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class EditorialPaletteDemo : Component
    {
        private static readonly UiColor[] EditorialSwatches =
        [
            UiColor.Parse("#38BDF8"),
            UiColor.Parse("#34D399"),
            UiColor.Parse("#FBBF24"),
            UiColor.Parse("#FB7185"),
            UiColor.Parse("#A78BFA"),
            UiColor.Parse("#F8FAFC"),
        ];

        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new ColorPicker
        {
            Label = "Dark Token",
            DefaultColor = UiColor.Parse("#38BDF8"),
            ContrastBackground = UiColor.Parse("#0F172A"),
            AgainstBackgroundText = "on Slate 900",
            Swatches = EditorialSwatches,
            ShowOklchInfo = true,
            OnCopy = text => Toasts?.Show("Copied token", text, ToastTone.Info, 1400),
        };
    }
}
