using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UiColor = AwAUI.Color;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc color picker with accent swatches, live preview, custom hex input, and computed OKLCH (L, C, H) readout.</summary>
public sealed partial class ColorPicker : Component
{
    private static readonly UiColor[] s_defaultSwatches =
    [
        ArcPalette.GetSeed(ArcAccentPreset.Neutral),
        ArcPalette.GetSeed(ArcAccentPreset.Violet),
        ArcPalette.GetSeed(ArcAccentPreset.Blue),
        ArcPalette.GetSeed(ArcAccentPreset.Green),
        ArcPalette.GetSeed(ArcAccentPreset.Amber),
        ArcPalette.GetSeed(ArcAccentPreset.Orange),
        ArcPalette.GetSeed(ArcAccentPreset.Coral),
        ArcPalette.GetSeed(ArcAccentPreset.Rose),
    ];

    private static readonly UiColor s_fallbackColor = ArcPalette.GetSeed(ArcAccentPreset.Blue);

    private readonly ControllableState<UiColor> _color = new();
    private readonly State<string?> _hexDraft = new((string?)null);

    /// <summary>Controlled selected color. Leave null for uncontrolled mode.</summary>
    public UiColor? Color { get; set; }

    /// <summary>Initial color when uncontrolled.</summary>
    public UiColor? DefaultColor { get; set; }

    /// <summary>Callback invoked when the selected color changes.</summary>
    public Action<UiColor>? ColorChanged { get; set; }

    /// <summary>Optional custom swatch palette; defaults to Arc's eight accent presets.</summary>
    public IReadOnlyList<UiColor>? Swatches { get; set; }

    /// <summary>When true (default), displays live OKLCH lightness, chroma, and hue values.</summary>
    public bool ShowOklchInfo { get; set; } = true;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        var current = _color.Sync(Color, DefaultColor ?? s_fallbackColor, ColorChanged);
        var canonicalHex = Oklch.ToCssHex(current);
        var inputValue = _hexDraft.Value ?? canonicalHex;
        var palette = Swatches is { Count: > 0 } custom ? custom : s_defaultSwatches;

        var swatchButtons = new NodeList(palette.Count);
        for (int i = 0; i < palette.Count; i++)
        {
            var swatch = palette[i];
            var swatchHex = Oklch.ToCssHex(swatch);
            bool isSelected = ColorsClose(swatch, current);
            bool lightIcon = Oklch.Contrast(UiColor.White, swatch) >= 4.5;

            var btnChildren = new NodeList();
            if (isSelected)
            {
                btnChildren.Add(ArcParts.Glyph(
                    ArcIcons.Check,
                    ArcParts.Cn("size-3.5 pointer-events-none", lightIcon ? "text-white" : "text-black")));
            }

            var captured = swatch;
            var btn = new UIButton
            {
                AriaLabel = "Select color " + swatchHex,
                Class = ArcParts.Cn(
                    "flex size-7 items-center justify-center rounded-pill border border-border transition-transform hover:scale-110 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    isSelected ? "ring-2 ring-focus-ring ring-offset-2" : null),
                Style = "background-color: " + swatchHex + ";",
                OnClick = _ =>
                {
                    _hexDraft.Value = null;
                    _color.Set(captured);
                },
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-color-swatch";
            if (isSelected)
            {
                btn.Attributes["data-selected"] = "true";
            }
            swatchButtons.Add(btn);
        }

        var previewAndHex = new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "size-10 shrink-0 rounded-control border border-border shadow-resting",
                    Style = "background-color: " + canonicalHex + ";",
                    AriaLabel = "Selected color preview " + canonicalHex,
                },
                new UIInput
                {
                    Value = inputValue,
                    Placeholder = "#0562ef",
                    AriaLabel = "Hex color value",
                    Class = "h-10 min-w-0 flex-1 rounded-control border border-border bg-surface-muted px-3 font-mono text-sm text-foreground outline-none focus:border-accent focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnInput = e =>
                    {
                        var text = e.Value;
                        _hexDraft.Value = text;
                        if (TryParseHexInput(text, out var parsed))
                        {
                            _color.Set(parsed);
                        }
                    },
                    OnBlur = _ => _hexDraft.Value = null,
                    OnSubmit = e =>
                    {
                        if (TryParseHexInput(e.Value, out var parsed))
                        {
                            _color.Set(parsed);
                        }
                        _hexDraft.Value = null;
                    },
                },
            ],
        };

        var rootChildren = new NodeList
        {
            previewAndHex,
            new Div
            {
                Role = Role.Group,
                AriaLabel = "Color swatches",
                Class = "flex flex-wrap items-center gap-2",
                Children = swatchButtons,
            },
        };

        if (ShowOklchInfo)
        {
            var (l, c, h) = Oklch.FromColor(current);
            rootChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted px-3 py-2 text-xs tabular-nums",
                Children =
                [
                    new UIText("OKLCH") { Class = "font-semibold text-muted" },
                    new Div
                    {
                        Class = "flex items-center gap-3 font-mono text-secondary",
                        Children =
                        [
                            new UIText(string.Format(CultureInfo.InvariantCulture, "L {0:0.00}", l)),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "C {0:0.000}", c)),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "H {0:0}°", h)),
                        ],
                    },
                ],
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn(
                "flex w-[280px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
                Class),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-color-picker";
        return root;
    }

    private static bool TryParseHexInput(string? raw, out UiColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }
        var trimmed = raw.Trim();
        if (trimmed[0] != '#')
        {
            trimmed = "#" + trimmed;
        }
        return UiColor.TryParse(trimmed, out color);
    }

    private static bool ColorsClose(UiColor a, UiColor b)
        => string.Equals(Oklch.ToCssHex(a), Oklch.ToCssHex(b), StringComparison.OrdinalIgnoreCase);
}
