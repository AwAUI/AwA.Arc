using System;
using AwA.Arc.Fonts;
using AwA.Arc.Themes.Corners;
using AwA.Arc.Themes.Pixel;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryAppearancePanel: a rounded-26px popover containing
/// Mode (Light/Dark), Style (Arc/Pixel via <c>AwA.Arc.Themes.Pixel</c>), Font Family (Geist/System/Pixel via
/// <c>AwA.Arc.Fonts</c>), Density (Default/Compact), Corners (Default/Half/Square), 8 Accent dots, and Motion (Full/Reduced/Off).
/// </summary>
public sealed partial class GalleryAppearancePanel : Component
{
    private const string SystemFontStack = "Inter, -apple-system, \"SF Pro Text\", \"Segoe UI\", \"PingFang SC\", \"Microsoft YaHei\", sans-serif";
    private const string SystemMonoFontStack = "ui-monospace, SFMono-Regular, Menlo, \"Cascadia Mono\", Consolas, monospace";

    private static readonly ArcAccentPreset[] s_presets = Enum.GetValues<ArcAccentPreset>();
    private static readonly State<bool> s_isPixel = new(false);
    private static readonly State<string> s_fontFamily = new("geist");
    private static ArcCornerStyle s_savedCorners = ArcCornerStyle.Default;

    private static readonly SegmentedOption[] s_modeOptions =
    [
        new("light", "Light"),
        new("dark", "Dark"),
    ];

    private static readonly SegmentedOption[] s_styleOptions =
    [
        new("arc", "Arc"),
        new("pixel", "Pixel"),
    ];

    private static readonly SegmentedOption[] s_fontOptions =
    [
        new("geist", "Geist"),
        new("system", "System"),
        new("pixel", "Pixel"),
    ];

    private static readonly SegmentedOption[] s_densityOptions =
    [
        new("comfortable", "Default"),
        new("compact", "Compact"),
    ];

    private static readonly SegmentedOption[] s_cornerOptions =
    [
        new("default", "Default"),
        new("half", "Half"),
        new("square", "Square"),
    ];

    private static readonly SegmentedOption[] s_motionOptions =
    [
        new("full", "Full"),
        new("reduced", "Reduced"),
        new("off", "Off"),
    ];

    /// <summary>Optional target <see cref="UIRoot"/> supplied by <see cref="GalleryTopBar"/>.</summary>
    public UIRoot? TargetRoot { get; set; }

    /// <summary>Reactive indicator of whether the Arc Pixel theme is currently enabled.</summary>
    public static bool IsPixelActive => s_isPixel.Value;

    /// <summary>Reactive identifier of the selected font family preset (<c>geist</c>, <c>system</c>, or <c>pixel</c>).</summary>
    public static string ActiveFontFamily => s_fontFamily.Value;

    /// <summary>Idempotently registers all embedded <c>AwA.Arc.Fonts</c> collections (Geist, Geist Mono, Silkscreen, VT323) on <paramref name="root"/>.</summary>
    public static void EnsureFontsRegistered(UIRoot? root)
    {
        if (root is null) return;
        root.UseArcFonts();
        root.UseArcPixelFonts();
    }

    /// <summary>Switches Light/Dark appearance while keeping Pixel palette and Font Family overrides synchronized.</summary>
    public static void SetDark(UIRoot? root, bool isDark)
    {
        EnsureFontsRegistered(root);
        bool pixel = s_isPixel.Peek();
        string font = s_fontFamily.Peek();
        Reactive.Batch(() =>
        {
            ArcTheme.Apply(t =>
            {
                t.Dark(isDark);
                ApplyStyleAndFontOverrides(t, root, pixel, font);
            });
            ApplyRootRendering(root, pixel, font);
        });
    }

    /// <summary>Enables or disables <c>AwA.Arc.Themes.Pixel</c> and synchronizes <see cref="ArcPixelRendering"/>.</summary>
    public static void SetPixel(UIRoot? root, bool enabled)
    {
        EnsureFontsRegistered(root);
        string font = enabled ? "pixel" : (s_fontFamily.Peek() == "pixel" ? "geist" : s_fontFamily.Peek());
        Reactive.Batch(() =>
        {
            s_isPixel.Value = enabled;
            s_fontFamily.Value = font;
            ArcTheme.Apply(t => ApplyStyleAndFontOverrides(t, root, enabled, font));
            ApplyRootRendering(root, enabled, font);
        });
    }

    /// <summary>Switches the active gallery font family (<c>geist</c>, <c>system</c>, or <c>pixel</c>) via <c>AwA.Arc.Fonts</c>.</summary>
    public static void SetFontFamily(UIRoot? root, string fontKey)
    {
        EnsureFontsRegistered(root);
        bool pixel = s_isPixel.Peek();
        Reactive.Batch(() =>
        {
            s_fontFamily.Value = fontKey;
            ArcTheme.Apply(t => ApplyStyleAndFontOverrides(t, root, pixel, fontKey));
            ApplyRootRendering(root, pixel, fontKey);
        });
    }

    /// <summary>Updates corner radius scale; exits Pixel mode automatically when non-square corners are picked.</summary>
    public static void SetCorners(UIRoot? root, ArcCornerStyle corners)
    {
        s_savedCorners = corners;
        bool pixel = s_isPixel.Peek();
        Reactive.Batch(() =>
        {
            if (pixel && corners != ArcCornerStyle.Square)
            {
                s_isPixel.Value = false;
                pixel = false;
                if (s_fontFamily.Peek() == "pixel")
                {
                    s_fontFamily.Value = "geist";
                }
            }
            string font = s_fontFamily.Peek();
            ArcTheme.Apply(t => ApplyStyleAndFontOverrides(t, root, pixel, font));
            ApplyRootRendering(root, pixel, font);
        });
    }

    private static void ApplyStyleAndFontOverrides(ArcThemeBuilder t, UIRoot? root, bool isPixel, string fontKey)
    {
        var fontManager = root?.TextEngine?.Fonts;
        if (isPixel)
        {
            t.Pixel();
        }
        else
        {
            t.ClearPixel().Corners(s_savedCorners);
        }

        switch (fontKey)
        {
            case "pixel":
                t.UseArcPixelFonts(fontManager);
                break;
            case "system":
                t.CssVariable("--arc-font-body", SystemFontStack)
                    .CssVariable("--arc-font-display", SystemFontStack)
                    .CssVariable("--arc-font-mono", SystemMonoFontStack);
                break;
            default:
                t.UseArcFonts(fontManager);
                break;
        }
    }

    private static void ApplyRootRendering(UIRoot? root, bool isPixel, string fontKey)
    {
        if (root is null) return;
        ArcPixelRendering.Apply(root, isPixel);
        string bodyStack = fontKey switch
        {
            "pixel" => ArcFonts.PixelFontStack,
            "system" => SystemFontStack,
            _ => ArcFonts.GeistFontStack,
        };
        root.RootElement.SetStyleOverride("font-family", bodyStack);
    }

    protected override void OnMount()
    {
        EnsureFontsRegistered(TargetRoot ?? Root);
    }

    protected override Node Build()
    {
        var root = TargetRoot ?? Root;
        var theme = ArcThemeManager.Current;
        bool isDark = theme.Appearance == ArcAppearance.Dark;
        bool isPixel = s_isPixel.Value;
        string fontKey = s_fontFamily.Value;

        string modeVal = isDark ? "dark" : "light";
        string styleVal = isPixel ? "pixel" : "arc";
        string densityVal = theme.Density == ArcDensity.Compact ? "compact" : "comfortable";
        string cornerVal = isPixel
            ? "square"
            : theme.CornerFactor switch
            {
                0 => "square",
                double f when f > 0 && f < 1 => "half",
                _ => "default",
            };
        string motionVal = theme.MotionLevel switch
        {
            ArcMotionLevel.Reduced => "reduced",
            ArcMotionLevel.Off => "off",
            _ => "full",
        };

        var swatchNodes = new NodeList();
        foreach (var preset in s_presets)
        {
            var captured = preset;
            bool selected = !theme.AccentSeed.HasValue && theme.AccentPreset == preset;
            var colorHex = Oklch.ToCssHex(ArcPalette.Resolve(preset, isDark).Accent);

            var dot = new Span
            {
                Class = "block size-[18px] rounded-full pointer-events-none",
                Style = $"background-color: {colorHex};",
            };

            var btn = new UIButton
            {
                Class = selected
                    ? "inline-flex size-7 items-center justify-center rounded-full border-[1.5px] border-foreground bg-transparent hover:bg-surface-muted transition-colors cursor-pointer outline-none"
                    : "inline-flex size-7 items-center justify-center rounded-full border-[1.5px] border-transparent bg-transparent hover:bg-surface-muted transition-colors cursor-pointer outline-none",
                OnClick = _ => ArcTheme.Apply(t => t.Accent(captured)),
                Children = [dot],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = preset.ToString();
            btn.Attributes["title"] = preset.ToString();
            swatchNodes.Add(btn);
        }

        (string fontCollectionTag, string fontSpecimen) = fontKey switch
        {
            "pixel" => (ArcPixelFontCollection.CollectionKey, "Silkscreen · VT323 (OFL)"),
            "system" => ("system:ui", "Platform sans & monospace"),
            _ => (GeistFontCollection.CollectionKey, "Geist · Geist Mono (OFL)"),
        };

        return new Div
        {
            Class = "flex w-[300px] flex-col gap-3.5 rounded-[26px] border border-border bg-surface p-4 shadow-floating",
            Children =
            [
                Section("Mode", new SegmentedControl
                {
                    Size = ControlSize.Small,
                    FullWidth = true,
                    Options = s_modeOptions,
                    Value = modeVal,
                    ValueChanged = v => SetDark(root, v == "dark"),
                }),
                Section(
                    "Theme Style",
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        FullWidth = true,
                        Options = s_styleOptions,
                        Value = styleVal,
                        ValueChanged = v => SetPixel(root, v == "pixel"),
                    },
                    isPixel ? "Sweetie-16 · 0px" : "OKLCH · Smooth"),
                Section(
                    "Font Family",
                    new Div
                    {
                        Class = "flex flex-col gap-1.5",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                FullWidth = true,
                                Options = s_fontOptions,
                                Value = fontKey,
                                ValueChanged = v => SetFontFamily(root, v),
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between rounded-control bg-surface-muted/70 px-2.5 py-1 text-[11px] text-secondary",
                                Children =
                                [
                                    new UIText(fontCollectionTag) { Class = "font-mono text-foreground" },
                                    new UIText(fontSpecimen) { Class = "truncate" },
                                ],
                            },
                        ],
                    }),
                Section("Density", new SegmentedControl
                {
                    Size = ControlSize.Small,
                    FullWidth = true,
                    Options = s_densityOptions,
                    Value = densityVal,
                    ValueChanged = v => ArcTheme.Apply(t => t.Compact(v == "compact")),
                }),
                Section("Corners", new SegmentedControl
                {
                    Size = ControlSize.Small,
                    FullWidth = true,
                    Options = s_cornerOptions,
                    Value = cornerVal,
                    ValueChanged = v => SetCorners(root, v switch
                    {
                        "square" => ArcCornerStyle.Square,
                        "half" => ArcCornerStyle.Half,
                        _ => ArcCornerStyle.Default,
                    }),
                }),
                Section("Accent", new Div
                {
                    Class = "grid grid-cols-8 items-center justify-items-center gap-0.5",
                    Children = swatchNodes,
                }),
                Section("Motion", new SegmentedControl
                {
                    Size = ControlSize.Small,
                    FullWidth = true,
                    Options = s_motionOptions,
                    Value = motionVal,
                    ValueChanged = v => ArcTheme.Apply(t => t.Motion(v switch
                    {
                        "reduced" => ArcMotionLevel.Reduced,
                        "off" => ArcMotionLevel.Off,
                        _ => ArcMotionLevel.Full,
                    })),
                }),
            ],
        };
    }

    private static Node Section(string title, Node content, string? badge = null) => new Div
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children = badge is null
                    ? [new UIText(title) { Class = "text-xs font-medium text-muted" }]
                    :
                    [
                        new UIText(title) { Class = "text-xs font-medium text-muted" },
                        new Span
                        {
                            Class = "rounded-full bg-surface-muted px-2 py-0.5 font-mono text-[10px] text-secondary",
                            Children = [new UIText(badge)],
                        },
                    ],
            },
            content,
        ],
    };
}
