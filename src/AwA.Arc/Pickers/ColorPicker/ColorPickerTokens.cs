using AwA.Arc.Motion;
using UiColor = AwAUI.Color;

namespace AwA.Arc;

/// <summary>
/// 1:1 geometry constants and Light/Dark OKLCH palette tokens ported from <c>TKCode.Arc/Pickers/ColorPicker/ColorPickerToken.cs</c>.
/// </summary>
internal static class ColorPickerTokens
{
    public const float PanelWidth = 304f;
    public const float ContentWidth = 274f; // 304 - 2*15
    public const float AreaHeight = 164f;
    public const float AreaRadius = 16f;
    public const float TrackThickness = 14f;
    public const float SliderHitHeight = 22f;
    public const float ThumbRadius = 11f;
    public const float TrackEnd = 11f;
    public const float Stretch = 10f;
    public const float HeaderHeight = 44f;
    public const float ChipDiameter = 32f;
    public const float FieldHeight = 40f;
    public const float FieldRadius = 14f;
    public const float SampleWidth = 36f;
    public const float SampleHeight = 28f;
    public const float SampleRadius = 9f;
    public const float ContrastRowHeight = 32f;
    public const float GradeHeight = 22f;
    public const float SwatchSlot = 30f;

    /// <summary>Thumb follow spring when clicking/jumping/stepping (0.26s, bounce 0.22).</summary>
    public static readonly SpringSpec ThumbSpring = SpringSpec.FromVisual(0.26, 0.22);

    /// <summary>Stiff drag spring with zero bounce so the thumb stays glued to the pointer (0.1s, bounce 0).</summary>
    public static readonly SpringSpec DragSpring = SpringSpec.FromVisual(0.10, 0.0);

    /// <summary>Edge-kick spring when stepping past a limit with keyboard arrows (P13).</summary>
    public static readonly SpringSpec KickSpring = SpringSpec.FromVisual(0.32, 0.28);

    /// <summary>Thumb hold-scale spring (1.0 ↔ 1.2).</summary>
    public static readonly SpringSpec ScaleSpring = SpringSpec.FromVisual(0.18, 0.15);
}

internal readonly record struct ColorPickerPalette(
    bool IsDark,
    UiColor PanelFill,
    UiColor CheckerColor,
    UiColor CheckerBase,
    UiColor TrackHairline,
    UiColor ChipHairline,
    UiColor ThumbInnerLine,
    UiColor ThumbShadow,
    UiColor FocusRing,
    UiColor TextPrimary,
    UiColor TextMuted,
    UiColor GradePassFill,
    UiColor GradePassFg,
    UiColor GradeLargeFill,
    UiColor GradeLargeFg,
    UiColor GradeFailFill,
    UiColor GradeFailFg,
    UiColor DefaultContrastBg)
{
    public static ColorPickerPalette Resolve(ArcDesignTokens tokens)
    {
        bool dark = tokens.IsDark;
        return new ColorPickerPalette(
            IsDark: dark,
            PanelFill: dark ? tokens.SurfaceRaised : tokens.Surface,
            CheckerColor: dark ? Oklch.ToColor(0.42, 0, 0) : Oklch.ToColor(0.88, 0, 0),
            CheckerBase: dark ? Oklch.ToColor(0.30, 0, 0) : UiColor.White,
            TrackHairline: new UiColor(0f, 0f, 0f, dark ? 0.28f : 0.08f),
            ChipHairline: new UiColor(0f, 0f, 0f, dark ? 0.30f : 0.10f),
            ThumbInnerLine: new UiColor(0f, 0f, 0f, 0.12f),
            ThumbShadow: new UiColor(0f, 0f, 0f, 0.30f),
            FocusRing: tokens.FocusRing,
            TextPrimary: tokens.Foreground,
            TextMuted: tokens.TextMuted,
            GradePassFill: Oklch.WithAlpha(tokens.Success, 0.14),
            GradePassFg: tokens.Success,
            GradeLargeFill: Oklch.WithAlpha(tokens.Warning, 0.16),
            GradeLargeFg: tokens.Warning,
            GradeFailFill: Oklch.WithAlpha(tokens.Danger, 0.12),
            GradeFailFg: tokens.Danger,
            DefaultContrastBg: dark ? tokens.SurfaceRaised : UiColor.White);
    }
}
