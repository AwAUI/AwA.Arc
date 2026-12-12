using System;

namespace AwA.Arc.Special.Ai;

/// <summary>What the AI behind an <see cref="AiSpark"/> is doing; each status has its own pose and motion.</summary>
public enum AiSparkStatus
{
    /// <summary>Ready: a slow breath of the whole mark while one diagonal at a time reaches out (see <see cref="AiSpark.Twinkle"/>).</summary>
    Idle = 0,

    /// <summary>Thinking: one crest ripples around the ring every 1.9 s while the mark turns at 26 degrees per second.</summary>
    Thinking = 1,

    /// <summary>Writing / Generating: a lub-dub heartbeat every 1.04 s, axes firing in sequence, turning at 46 degrees per second.</summary>
    Writing = 2,

    /// <summary>Official <c>TKCode.Arc</c> alias for <see cref="Writing"/>.</summary>
    Generating = Writing,

    /// <summary>Done: the rays gather toward the center and settle at rest while the spin glides home.</summary>
    Done = 3,

    /// <summary>Failed or aborted: one small decaying shake, shorter rays, dimmer diagonals and a muted danger tone.</summary>
    Error = 4,
}

/// <summary>The semantic color of an <see cref="AiSpark"/>; the diagonals and the core use a lighter tone of it.</summary>
public enum AiSparkTone
{
    /// <summary>The theme accent color.</summary>
    Accent = 0,

    /// <summary>The foreground text color.</summary>
    Foreground = 1,

    /// <summary>The muted text color.</summary>
    Muted = 2,

    /// <summary>A softened accent tone mixed toward the surface (backward-compatible Arc tone).</summary>
    Soft = 3,

    /// <summary>The inherited foreground color of the surrounding text.</summary>
    Inherit = 4,
}

/// <summary>Visual presentation variant of an <see cref="AiSpark"/>.</summary>
public enum AiSparkVariant
{
    /// <summary>The spark mark alone (24 px default).</summary>
    Mark = 0,

    /// <summary>The spark with a crossfading, busy-shimmering status label in a quiet bordered 28 px capsule (16 px mark).</summary>
    Pill = 1,

    /// <summary>The spark in a round, lightly tinted tile (32 px default; mark is 56% of the tile).</summary>
    Avatar = 2,

    /// <summary>An interactive 32 px capsule button pairing the spark mark with a crossfading label, hover/press feedback, and keyboard activation.</summary>
    Button = 3,

    /// <summary>A compact frameless inline spark + label designed to sit inside a line of text (14 px default mark).</summary>
    Inline = 4,
}

/// <summary>
/// Geometry and OKLab color-mixing tokens of <see cref="AiSpark"/>, matching official <c>TKCode.Arc.AiSparkToken</c> 1:1
/// in both Light and Dark appearances.
/// </summary>
public readonly record struct AiSparkTokens(
    float PillHeight,
    float PillCornerRadius,
    float PillPadLeft,
    float PillPadRight,
    float PillGap,
    float ButtonHeight,
    float ButtonCornerRadius,
    float ButtonPadLeft,
    float ButtonPadRight,
    float ButtonGap,
    float InlineGap,
    double AvatarMarkRatio,
    double AvatarTint,
    double SoftToneMix,
    double ErrorMuteMix,
    double RadialGlowAlpha,
    double ConicGlowAlpha)
{
    /// <summary>Default mark size in px for <see cref="AiSparkVariant.Mark"/>.</summary>
    public const float MarkDefaultSize = 24f;

    /// <summary>Default tile size in px for <see cref="AiSparkVariant.Avatar"/>.</summary>
    public const float AvatarDefaultSize = 32f;

    /// <summary>Default mark size in px inside <see cref="AiSparkVariant.Pill"/>.</summary>
    public const float PillDefaultSize = 16f;

    /// <summary>Default mark size in px inside <see cref="AiSparkVariant.Button"/>.</summary>
    public const float ButtonDefaultSize = 16f;

    /// <summary>Default mark size in px inside <see cref="AiSparkVariant.Inline"/>.</summary>
    public const float InlineDefaultSize = 14f;

    /// <summary>Resolves <see cref="AiSparkTokens"/> for the requested appearance.</summary>
    public static AiSparkTokens For(bool isDarkMode) => new(
        PillHeight: 28f,
        PillCornerRadius: 14f,
        PillPadLeft: 7f,
        PillPadRight: 11f,
        PillGap: 6f,
        ButtonHeight: 32f,
        ButtonCornerRadius: 16f,
        ButtonPadLeft: 10f,
        ButtonPadRight: 13f,
        ButtonGap: 7f,
        InlineGap: 5f,
        AvatarMarkRatio: 0.56,
        AvatarTint: isDarkMode ? 0.18 : 0.13,
        SoftToneMix: isDarkMode ? 0.38 : 0.42,
        ErrorMuteMix: 0.35,
        RadialGlowAlpha: isDarkMode ? 0.26 : 0.17,
        ConicGlowAlpha: isDarkMode ? 0.18 : 0.12);
}
