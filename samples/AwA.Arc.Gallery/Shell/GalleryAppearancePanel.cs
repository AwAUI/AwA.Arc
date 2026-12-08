using System;
using System.Collections.Generic;
using AwA.Arc.Themes.Corners;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryAppearancePanel: a 292px rounded-26px popover containing
/// Mode (Light/Dark), Density (Default/Compact), Corners (Default/Half/Square), 8 Accent dots, and Motion (Full/Reduced/Off).
/// </summary>
public sealed partial class GalleryAppearancePanel : Component
{
    private static readonly ArcAccentPreset[] s_presets = Enum.GetValues<ArcAccentPreset>();

    private static readonly SegmentedOption[] s_modeOptions =
    [
        new("light", "Light"),
        new("dark", "Dark"),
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

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        bool isDark = theme.Appearance == ArcAppearance.Dark;

        string modeVal = isDark ? "dark" : "light";
        string densityVal = theme.Density == ArcDensity.Compact ? "compact" : "comfortable";
        string cornerVal = theme.CornerFactor switch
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

        return new Div
        {
            Class = "flex w-[292px] flex-col gap-4 rounded-[26px] border border-border bg-surface p-4 shadow-floating",
            Children =
            [
                Section("Mode", new SegmentedControl
                {
                    Size = ControlSize.Small,
                    FullWidth = true,
                    Options = s_modeOptions,
                    Value = modeVal,
                    ValueChanged = v => ArcTheme.Apply(t => t.Dark(v == "dark")),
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
                    ValueChanged = v => ArcTheme.Apply(t => t.Corners(v switch
                    {
                        "square" => ArcCornerStyle.Square,
                        "half" => ArcCornerStyle.Half,
                        _ => ArcCornerStyle.Default,
                    })),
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

    private static Node Section(string title, Node content) => new Div
    {
        Class = "flex flex-col gap-2",
        Children =
        [
            new UIText(title) { Class = "text-xs font-medium text-muted" },
            content,
        ],
    };
}
