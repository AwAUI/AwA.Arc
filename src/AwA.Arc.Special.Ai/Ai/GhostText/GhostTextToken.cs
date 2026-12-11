using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, and motion timing tokens of <see cref="GhostText"/>
/// matching official <c>TKCode.Arc.GhostTextToken</c> and <c>TKCode.Arc.GhostTextMotion</c> 1:1.
/// </summary>
internal static class GhostTextTokens
{
    // Typography & field geometry (1:1 with GhostTextToken.cs)
    public const float TextFontSize = 14f;
    public const float TextLineHeight = 22f;

    public const float EditorPadX = 14f;
    public const float EditorPadTop = 12f;
    public const float EditorPadBottom = 4f;

    public const float PlainEditorPadX = 0f;
    public const float PlainEditorPadY = 4f;

    public const float SingleLinePadLeft = 14f;
    public const float SingleLinePadRight = 8f;
    public const float SingleLineHeight = 44f;

    public const float LabelFontSize = 12f;
    public const float LabelPadX = 14f;
    public const float LabelPadTop = 10f;

    public const float FooterHeight = 40f;
    public const float FooterPadLeft = 14f;
    public const float FooterPadRight = 8f;
    public const float FooterGap = 10f;
    public const float FooterFontSize = 12f;

    public const float ChipHeight = 24f;
    public const float ChipPadX = 8f;
    public const float ChipFontSize = 12f;
    public const float ChipGap = 5f;
    public const float MarkSize = 12f;

    public const float KeyHeight = 18f;
    public const float KeyPadX = 5f;
    public const float KeyFontSize = 11f;
    public const float KeyRadius = 5f;
    public const float HintGap = 10f;

    public const float DisabledOpacity = 0.55f;
    public const float NarrowWidth = 520f;
    public const float CaretWidth = 1.5f;

    // Motion durations in seconds (1:1 with GhostTextMotion.cs)
    /// <summary>Each streamed chunk fades in, opacity only (140 ms).</summary>
    public const double ChunkFadeInSec = 0.140;

    /// <summary>Escape and leaving the field fade the ghost out (110 ms).</summary>
    public const double FadeOutSec = 0.110;

    /// <summary>Accepted text eases from the ghost ink to the text ink in place (200 ms).</summary>
    public const double InkMergeSec = 0.200;

    /// <summary>The field's height follows the text, ghost included (180 ms, bounce-free tween).</summary>
    public const double HeightTweenSec = 0.180;

    /// <summary>The chip's width follows its content, anchored to its right edge (200 ms, bounce-free tween).</summary>
    public const double ChipWidthTweenSec = 0.200;

    /// <summary>Chip states crossfade: old out in 100 ms, new in over 160 ms.</summary>
    public const double ChipOutSec = 0.100;
    public const double ChipInSec = 0.160;

    /// <summary>How long a key cap stays pressed (scale 0.92 + darken) when fired (160 ms).</summary>
    public const double KeyPressSec = 0.160;

    /// <summary>How long the chip reads "Accepted" before returning to the model's name (1400 ms).</summary>
    public const double AcceptedHoldSec = 1.400;

    /// <summary>Hover fill transition on chip / shell border (140 ms).</summary>
    public const double HoverSec = 0.140;

    /// <summary>Caret blink full period (1.06 s = 530 ms on / 530 ms off).</summary>
    public const double CaretBlinkPeriodSec = 1.06;

    /// <summary>Shimmer sweep period while Thinking (1.4 s).</summary>
    public const double ShimmerPeriodSec = 1.40;

    /// <summary>Standard ease-out cubic curve matching ArcEasings.Standard.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Exit ease curve matching ArcEasings.Exit.</summary>
    public static double EaseExit(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t * t;
    }
}
