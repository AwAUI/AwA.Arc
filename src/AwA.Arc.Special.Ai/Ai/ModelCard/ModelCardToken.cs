using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, breakpoint, and motion tokens for <see cref="ModelCard"/>
/// (1:1 port of official <c>TKCode.Arc.ModelCardToken</c> and <c>ModelCardTheme.axaml</c>).
/// </summary>
internal static class ModelCardTokens
{
    // Card & section geometry
    public const float CardMaxWidth = 640f;
    public const float CardPadding = 20f;
    public const float NarrowCardPadding = 16f;
    public const float SectionGap = 18f;

    // Container breakpoints (exact ModelCard.Update.cs)
    public const float NarrowWidth = 480f;
    public const float CompactWidth = 420f;
    public const float TinyWidth = 360f;
    public const float CompareWideWidth = 520f;

    // Header mark & typography
    public const float MarkSize = 36f;
    public const float MarkGlyphSize = 20f;
    public const float MarkCornerRadius = 10f;
    public const float MarkTintAlpha = 0.14f;
    public const float MonogramFontSize = 15f;
    public const float HeaderGap = 12f;
    public const float NameFontSize = 16f;
    public const float NameLineHeight = 22f;
    public const float ProviderFontSize = 13f;
    public const float ProviderLineHeight = 18f;

    // Summary & modality chips
    public const float SummaryFontSize = 14f;
    public const float SummaryLineHeight = 20f;
    public const float ChipHeight = 26f;
    public const float ChipPadX = 9f;
    public const float ChipGlyphSize = 13f;
    public const float ChipGlyphGap = 5f;
    public const float ChipFontSize = 12f;
    public const float ChipGap = 6f;
    public const float ChipDash = 3f;

    // Section headings, labels & spec cells
    public const float HeadingFontSize = 13f;
    public const float HeadingLineHeight = 18f;
    public const float LabelFontSize = 12f;
    public const float LabelLineHeight = 16f;
    public const float ValueFontSize = 18f;
    public const float ValueLineHeight = 24f;
    public const float CellPadX = 12f;
    public const float CellPadY = 10f;
    public const float CellGap = 8f;
    public const float StackedRowHeight = 36f;
    public const float GaugeHeight = 4f;

    // Cost estimator
    public const float CostFontSize = 22f;
    public const float CostLineHeight = 28f;
    public const float CostWidth = 136f;
    public const float SliderHeight = 44f;
    public const float SliderTrackHeight = 4f;
    public const float SliderThumbRadius = 8f;

    // Benchmarks
    public const int BenchmarkRows = 3;
    public const float BenchmarkRowHeight = 34f;
    public const float StackedBenchmarkRowHeight = 48f;
    public const float BenchmarkNameWidth = 128f;
    public const float BenchmarkScoreWidth = 64f;
    public const float BarHeight = 6f;
    public const float RowPadX = 8f;
    public const float DotSize = 8f;
    public const float ReadoutLineHeight = 18f;
    public const float DimmedOpacity = 0.50f;

    // Compare table
    public const float CompareHeaderHeight = 24f;
    public const float CompareRowHeight = 34f;
    public const float StackedCompareRowHeight = 52f;
    public const float CompareLabelWidth = 148f;
    public const float MiniBarWidth = 36f;
    public const float MiniBarHeight = 4f;

    // Footer & loading
    public const float IdFontSize = 12f;
    public const float FooterGap = 8f;
    public const float SkeletonPulseOpacity = 0.50f;

    // Motion timings (exact TKCode.Arc measured timings)
    public const double PanelFadeOutSec = 0.100;
    public const double PanelFadeInSec = 0.160;
    public const double TextFadeOutSec = 0.100;
    public const double TextFadeInSec = 0.160;
    public const double NumberRollSec = 0.220;
    public const double BarStaggerSec = 0.040;
    public const double HoverFadeSec = 0.160;
    public const double PulsePeriodSec = 1.600;
    public const double CopyHoldSec = 1.500;

    /// <summary>Critically damped 0.24 s spring for bar fill slides (zero bounce).</summary>
    public static readonly SpringSpec BarSlideSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Snappy spring for slider thumb & micro-interactions.</summary>
    public static readonly SpringSpec ThumbSpring = SpringSpec.FromVisual(0.18, 0.0);
}
