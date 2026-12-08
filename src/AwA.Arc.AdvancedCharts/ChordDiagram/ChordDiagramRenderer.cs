using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Cached outer ring arc item for <see cref="ChordDiagram"/>.</summary>
internal sealed class ChordArcDrawItem
{
    public required string Id;
    public required string Label;
    public int GroupIndex;
    public int CategoryIndex;
    public int ColorSlot;
    public Color? ExplicitColor;
    public VectorPath? Path;
    public (float Cx, float Cy, double OuterR, double InnerR, double Start, double End, double Corner) PathKey;
    public bool LabelFits;
}

/// <summary>Cached bilateral chord ribbon item for <see cref="ChordDiagram"/>.</summary>
internal sealed class ChordRibbonDrawItem
{
    public required string Key;
    public required string GroupAId;
    public required string GroupBId;
    public int RibbonIndex;
    public int GroupA;
    public int GroupB;
    public int DominantGroup;
    public int ColorCategoryIndex;
    public int ColorSlot;
    public Color? ExplicitColor;
    public int GroupACategoryIndex;
    public int GroupBCategoryIndex;
    public Color? GroupAExplicitColor;
    public Color? GroupBExplicitColor;
    public VectorPath? Path;
    public (float Cx, float Cy, double Radius, double SA0, double SA1, double TA0, double TA1) PathKey;
}

/// <summary>One row of the gliding in-ring tooltip matching TKCode.Arc's <c>ChartsBTipRow</c>.</summary>
internal sealed class ChordTooltipRow
{
    public string? LeftText { get; init; }
    public float LeftSize { get; init; }
    public FontWeight LeftWeight { get; init; } = FontWeight.Normal;
    public Color LeftColor { get; init; }
    public string? RightText { get; init; }
    public float RightSize { get; init; }
    public FontWeight RightWeight { get; init; } = FontWeight.Medium;
    public Color RightColor { get; init; }
    public bool RightTabular { get; init; }
    public Color? Swatch { get; init; }
    public bool RoundSwatch { get; init; } = true;
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="ChordDiagram"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>ChordDiagram.Render.cs</c> and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class ChordDiagramRenderer
{
    public const double RibbonRestOpacity = 0.36;
    public const double RibbonActiveOpacity = 0.68;
    public const double RibbonFocusedOpacity = 0.80;
    public const double RibbonSiblingOpacity = 0.24;
    public const double RibbonDimmedOpacity = 0.07;
    public const double ArcPartnerOpacity = 0.92;
    public const double ArcDimmedOpacity = 0.35;

    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 170.0;
    public const double TooltipMaxWidth = 250.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipSwatchSize = 10.0;
    public const double TooltipSwatchLead = 18.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_ribbonFocusStroke = new(1.25f);
    private static readonly Stroke s_isolatedRimStroke = new(1.5f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);

    // ShadowFloating tokens matching ArcDesignTokens.Compute (light & dark)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    // Cached static/focus paths
    private VectorPath? _emptyTrack;
    private (float Cx, float Cy, double OuterR, double InnerR) _emptyTrackKey;
    private VectorPath? _focusArcPath;
    private (float Cx, float Cy, double OuterR, double InnerR, double Start, double End, double Corner) _focusArcKey;

    // Cached text layouts (keyed without color so color/opacity changes never re-shape glyphs)
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout> _textCache = new();

    public readonly struct RingMetrics
    {
        public required Point Center { get; init; }
        public required double OuterRadius { get; init; }
        public required double InnerRadius { get; init; }
        public required double RibbonRadius { get; init; }
        public required double ArcCornerRadius { get; init; }
        public required double LabelGap { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required ChordLayoutModel Model { get; init; }
        public required IReadOnlyList<ChordArcDrawItem> ArcItems { get; init; }
        public required IReadOnlyList<ChordRibbonDrawItem> RibbonItems { get; init; }
        public required ReadOnlyMemory<double> SpringValues { get; init; }
        public required RingMetrics Metrics { get; init; }
        public required ChordRibbonColorMode RibbonColorMode { get; init; }
        public required string EmptyLabel { get; init; }
        public required int IsolatedGroup { get; init; }
        public required int FocusedRibbon { get; init; }
        public required double Dim { get; init; }
        public required double RingReveal { get; init; }
        public required double RibbonReveal { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required int KeyGroup { get; init; }
        public required int KeyRibbon { get; init; }
        public required IReadOnlyList<ChordTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public static Color SeriesColor(ArcDesignTokens tokens, int index) => ((((index % 4) + 4) % 4)) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        _ => tokens.Series4,
    };

    public static Color CategoryColor(ArcDesignTokens tokens, IReadOnlyList<ChordCategory> categories, int categoryIndex)
    {
        if (categoryIndex >= 0 && categoryIndex < categories.Count && categories[categoryIndex].Color is { } explicitColor)
        {
            return explicitColor;
        }
        return categoryIndex >= 0 && categoryIndex < 4
            ? SeriesColor(tokens, categoryIndex)
            : Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.42);
    }

    public static Color GroupColor(
        ArcDesignTokens tokens,
        ChordLayoutModel model,
        int categoryIndex,
        int colorSlot,
        Color? explicitColor = null)
    {
        if (explicitColor.HasValue)
        {
            return explicitColor.Value;
        }
        if (model.HasCategories)
        {
            return categoryIndex >= 0
                ? CategoryColor(tokens, model.Categories, categoryIndex)
                : Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.42);
        }
        var baseHue = SeriesColor(tokens, colorSlot % 4);
        return colorSlot < 4 ? baseHue : Oklch.MixOklab(tokens.Surface, baseHue, 0.68);
    }

    public static Color GroupColor(ArcDesignTokens tokens, ChordLayoutModel model, int groupIndex)
    {
        if (groupIndex >= 0 && groupIndex < model.Groups.Count)
        {
            var g = model.Groups[groupIndex];
            return GroupColor(tokens, model, g.CategoryIndex, g.Index, g.Source.Color);
        }
        return tokens.Series1;
    }

    public static RingMetrics ComputeMetrics(
        Rect surfaceBox,
        double typeXS,
        double arcThickness,
        double arcCornerRadius,
        double ribbonInset,
        double labelGap)
    {
        var center = surfaceBox.Center;
        double half = Math.Min(surfaceBox.Width, surfaceBox.Height) * 0.5;
        if (half <= 0.5)
        {
            return new RingMetrics
            {
                Center = center,
                OuterRadius = 0.0,
                InnerRadius = 0.0,
                RibbonRadius = 0.0,
                ArcCornerRadius = arcCornerRadius,
                LabelGap = labelGap,
            };
        }

        double desiredMargin = Math.Ceiling(typeXS * 1.4) + labelGap + 4.0;
        double margin = Math.Min(desiredMargin, half * 0.28);
        double outerRadius = Math.Max(8.0, half - margin);
        double thickness = Math.Min(Math.Max(4.0, arcThickness), outerRadius * 0.35);
        double innerRadius = Math.Max(4.0, outerRadius - thickness);
        double inset = Math.Min(Math.Max(0.0, ribbonInset), innerRadius * 0.2);
        double ribbonRadius = Math.Max(2.0, innerRadius - inset);

        return new RingMetrics
        {
            Center = center,
            OuterRadius = outerRadius,
            InnerRadius = innerRadius,
            RibbonRadius = ribbonRadius,
            ArcCornerRadius = arcCornerRadius,
            LabelGap = labelGap,
        };
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<ChordTooltipRow> rows)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        double innerMax = TooltipMaxWidth - TooltipPadX * 2.0;
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = row.RightText.Length * row.RightSize * 0.56;
                    rightH = row.RightSize * 1.3;
                }
            }

            double leftAvail = Math.Max(16.0, innerMax - lead - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail);
                    leftW = Math.Min(ll.Width, leftAvail);
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(row.LeftText.Length * row.LeftSize * 0.54, leftAvail);
                    leftH = row.LeftSize * 1.3;
                }
            }

            double rowW = lead + leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            if (rowW > maxRowW) maxRowW = rowW;
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)width, (float)height);
    }

    public void RefreshLabelFits(TextEngine? textEngine, ArcDesignTokens tokens, ChordLayoutModel model, IReadOnlyList<ChordArcDrawItem> arcItems, in RingMetrics metrics)
    {
        int liveCount = Math.Min(arcItems.Count, model.Groups.Count);
        float fontSize = (float)Math.Max(10.0, tokens.TypeXS);
        for (int i = 0; i < liveCount; i++)
        {
            var item = arcItems[i];
            var group = model.Groups[i];
            if (metrics.OuterRadius <= 0.0 || string.IsNullOrEmpty(item.Label) || group.SweepAngle <= 1e-6)
            {
                item.LabelFits = false;
                continue;
            }
            double textW;
            double textH;
            if (textEngine is not null)
            {
                var layout = GetLayout(textEngine, item.Label, fontSize, FontWeight.Medium, tabular: false, float.PositiveInfinity);
                textW = layout.Width;
                textH = layout.Height;
            }
            else
            {
                textW = item.Label.Length * fontSize * 0.56;
                textH = fontSize * 1.3;
            }
            double labelRadius = metrics.OuterRadius + metrics.LabelGap + textH * 0.5;
            item.LabelFits = ChordLayoutModel.DoesLabelFit(textW, group.SweepAngle, labelRadius);
        }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
        }

        var m = state.Metrics;
        if (m.OuterRadius <= 0.5)
        {
            return;
        }

        if (state.Model.IsEmpty)
        {
            DrawEmpty(dc, textEngine, state);
            return;
        }

        var values = state.SpringValues.Span;
        int arcBase = state.ArcItems.Count * ChordLayoutModel.ArcSlots;
        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        double ringReveal = Math.Clamp(state.RingReveal, 0.0, 1.0);
        double ribbonReveal = Math.Clamp(state.RibbonReveal, 0.0, 1.0);

        if (ribbonReveal > 0.001)
        {
            DrawRibbons(dc, state, values, arcBase, dim, ribbonReveal);
        }

        if (ringReveal > 0.001)
        {
            DrawArcs(dc, state, values, dim, ringReveal);
            DrawArcLabels(dc, textEngine, state, values, dim, ringReveal);
        }

        if (state.ShowFocusRing)
        {
            DrawFocusRing(dc, state, values);
        }

        if (state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, state);
        }
    }

    private void DrawEmpty(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        var tokens = state.Tokens;
        var m = state.Metrics;
        var key = (m.Center.X, m.Center.Y, m.OuterRadius, m.InnerRadius);
        if (_emptyTrack is null || _emptyTrackKey != key)
        {
            _emptyTrackKey = key;
            _emptyTrack = ChordLayoutModel.BuildSectorPath(m.Center, m.OuterRadius, m.InnerRadius, 0.0, ChordLayoutModel.Tau, 0.0);
        }
        if (_emptyTrack is not null)
        {
            dc.FillPath(_emptyTrack, Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.06));
        }

        if (!string.IsNullOrEmpty(state.EmptyLabel))
        {
            float room = (float)Math.Max(16.0, m.InnerRadius * 1.72);
            var layout = GetLayout(textEngine, state.EmptyLabel, (float)tokens.TypeSM, FontWeight.Normal, tabular: false, room);
            layout.Paint(
                dc,
                new Point(m.Center.X - layout.Width * 0.5f, m.Center.Y - layout.Height * 0.5f),
                new Paint(tokens.TextMuted));
        }
    }

    private void DrawRibbons(
        DrawingContext dc,
        in PaintState state,
        ReadOnlySpan<double> values,
        int arcBase,
        double dim,
        double ribbonReveal)
    {
        var ribbons = state.RibbonItems;
        int ribbonCount = ribbons.Count;
        double revealOpacity = Math.Clamp(ribbonReveal * 1.4, 0.0, 1.0);
        bool hasIsolation = dim > 0.001 && (state.IsolatedGroup >= 0 || state.FocusedRibbon >= 0);
        var m = state.Metrics;

        // Pass 0: rest / dimmed ribbons; Pass 1: isolated group's ribbons; Pass 2: focused ribbon on top.
        for (int pass = 0; pass < 3; pass++)
        {
            if (pass > 0 && !hasIsolation)
            {
                break;
            }

            for (int i = 0; i < ribbonCount; i++)
            {
                var item = ribbons[i];
                int at = arcBase + i * ChordLayoutModel.RibbonSlots;
                if (at + 4 >= values.Length)
                {
                    continue;
                }
                double alpha = Math.Clamp(values[at + 4], 0.0, 1.0);
                if (alpha <= 0.005)
                {
                    continue;
                }

                bool isFocused = item.RibbonIndex >= 0 && item.RibbonIndex == state.FocusedRibbon;
                bool isConnected = state.IsolatedGroup >= 0 && item.RibbonIndex >= 0
                    && (item.GroupA == state.IsolatedGroup || item.GroupB == state.IsolatedGroup);

                int targetPass = !hasIsolation ? 0 : isFocused ? 2 : isConnected ? 1 : 0;
                if (targetPass != pass)
                {
                    continue;
                }

                double sa0 = values[at];
                double sa1 = values[at + 1];
                double ta0 = values[at + 2];
                double ta1 = values[at + 3];

                if (ribbonReveal < 0.999)
                {
                    double midA = (sa0 + sa1) * 0.5;
                    double midB = (ta0 + ta1) * 0.5;
                    sa0 = Mix(midA, sa0, ribbonReveal);
                    sa1 = Mix(midA, sa1, ribbonReveal);
                    ta0 = Mix(midB, ta0, ribbonReveal);
                    ta1 = Mix(midB, ta1, ribbonReveal);
                }

                var path = EnsureRibbonPath(item, m.Center, m.RibbonRadius, sa0, sa1, ta0, ta1);
                if (path is null)
                {
                    continue;
                }

                double baseOpacity;
                if (!hasIsolation)
                {
                    baseOpacity = RibbonRestOpacity;
                }
                else if (isFocused)
                {
                    baseOpacity = Mix(RibbonRestOpacity, RibbonFocusedOpacity, dim);
                }
                else if (isConnected)
                {
                    double target = state.FocusedRibbon >= 0 ? RibbonSiblingOpacity : RibbonActiveOpacity;
                    baseOpacity = Mix(RibbonRestOpacity, target, dim);
                }
                else
                {
                    baseOpacity = Mix(RibbonRestOpacity, RibbonDimmedOpacity, dim);
                }

                Color dominantHue = GroupColor(state.Tokens, state.Model, item.ColorCategoryIndex, item.ColorSlot, item.ExplicitColor);
                double fillOpacity = alpha * revealOpacity * baseOpacity;

                if (fillOpacity > 0.003)
                {
                    if (state.RibbonColorMode == ChordRibbonColorMode.Gradient && item.GroupA >= 0 && item.GroupB >= 0)
                    {
                        Color hueA = GroupColor(state.Tokens, state.Model, item.GroupACategoryIndex, item.GroupA, item.GroupAExplicitColor);
                        Color hueB = GroupColor(state.Tokens, state.Model, item.GroupBCategoryIndex, item.GroupB, item.GroupBExplicitColor);
                        var pA = ChordLayoutModel.Polar(m.Center, m.RibbonRadius, (sa0 + sa1) * 0.5);
                        var pB = ChordLayoutModel.Polar(m.Center, m.RibbonRadius, (ta0 + ta1) * 0.5);
                        var brush = new LinearGradientBrush(
                            pA,
                            pB,
                            [
                                new GradientStop(0f, Oklch.WithAlpha(hueA, fillOpacity)),
                                new GradientStop(1f, Oklch.WithAlpha(hueB, fillOpacity)),
                            ]);
                        dc.FillPath(path, new Paint(brush));
                    }
                    else
                    {
                        dc.FillPath(path, Oklch.WithAlpha(dominantHue, fillOpacity));
                    }
                }

                if (isFocused && dim > 0.05)
                {
                    double strokeOpacity = alpha * revealOpacity * dim * 0.85;
                    if (strokeOpacity > 0.005)
                    {
                        dc.StrokePath(path, Oklch.WithAlpha(dominantHue, strokeOpacity), s_ribbonFocusStroke);
                    }
                }
            }
        }
    }

    private void DrawArcs(
        DrawingContext dc,
        in PaintState state,
        ReadOnlySpan<double> values,
        double dim,
        double ringReveal)
    {
        var m = state.Metrics;
        double frontier = ringReveal * ChordLayoutModel.Tau;
        bool hasIsolation = dim > 0.001 && (state.IsolatedGroup >= 0 || state.FocusedRibbon >= 0);

        for (int i = 0; i < state.ArcItems.Count; i++)
        {
            int at = i * ChordLayoutModel.ArcSlots;
            if (at + 2 >= values.Length)
            {
                continue;
            }
            double alpha = Math.Clamp(values[at + 2], 0.0, 1.0);
            if (alpha <= 0.005)
            {
                continue;
            }

            double start = values[at];
            double end = values[at + 1];
            if (ringReveal < 0.999)
            {
                if (frontier <= start)
                {
                    continue;
                }
                end = Math.Min(end, frontier);
            }
            if (end - start <= 1e-5)
            {
                continue;
            }

            var item = state.ArcItems[i];
            var path = EnsureArcPath(item, m.Center, m.OuterRadius, m.InnerRadius, start, end, m.ArcCornerRadius);
            if (path is null)
            {
                continue;
            }

            double opacity = ComputeArcOpacity(state.Model, item.GroupIndex, state.IsolatedGroup, state.FocusedRibbon, dim, hasIsolation);
            Color hue = GroupColor(state.Tokens, state.Model, item.CategoryIndex, item.ColorSlot, item.ExplicitColor);

            double arcAlpha = alpha * opacity;
            if (arcAlpha > 0.005)
            {
                dc.FillPath(path, Oklch.WithAlpha(hue, arcAlpha));
            }

            if (hasIsolation && item.GroupIndex >= 0 && item.GroupIndex == state.IsolatedGroup && state.FocusedRibbon < 0)
            {
                double rimAlpha = alpha * dim * 0.5;
                if (rimAlpha > 0.005)
                {
                    dc.StrokePath(path, Oklch.WithAlpha(state.Tokens.Foreground, rimAlpha), s_isolatedRimStroke);
                }
            }
        }
    }

    private void DrawArcLabels(
        DrawingContext dc,
        TextEngine textEngine,
        in PaintState state,
        ReadOnlySpan<double> values,
        double dim,
        double ringReveal)
    {
        var m = state.Metrics;
        double frontier = ringReveal * ChordLayoutModel.Tau;
        bool hasIsolation = dim > 0.001 && (state.IsolatedGroup >= 0 || state.FocusedRibbon >= 0);
        int liveCount = Math.Min(state.ArcItems.Count, state.Model.Groups.Count);
        float fontSize = (float)Math.Max(10.0, state.Tokens.TypeXS);

        for (int i = 0; i < liveCount; i++)
        {
            var item = state.ArcItems[i];
            if (string.IsNullOrEmpty(item.Label))
            {
                continue;
            }
            int at = i * ChordLayoutModel.ArcSlots;
            if (at + 2 >= values.Length)
            {
                continue;
            }
            double alpha = Math.Clamp(values[at + 2], 0.0, 1.0);
            if (alpha <= 0.5)
            {
                continue;
            }
            double start = values[at];
            double end = values[at + 1];
            double sweep = end - start;
            if (sweep <= 1e-4)
            {
                continue;
            }

            var layout = GetLayout(textEngine, item.Label, fontSize, FontWeight.Medium, tabular: false, float.PositiveInfinity);
            double labelRadius = m.OuterRadius + m.LabelGap + layout.Height * 0.5;
            bool fits = ChordLayoutModel.DoesLabelFit(layout.Width, sweep, labelRadius);
            item.LabelFits = fits;
            if (!fits)
            {
                continue;
            }

            double mid = (start + end) * 0.5;
            double revealAlpha = ringReveal >= 0.999 ? 1.0 : Math.Clamp((frontier - mid) / 0.35, 0.0, 1.0);
            if (revealAlpha <= 0.01)
            {
                continue;
            }

            var pos = ChordLayoutModel.Polar(m.Center, labelRadius, mid);
            // Tangent to the outer ring, flipped on the bottom half so labels never read upside down.
            double rotation = Math.Cos(mid) >= 0.0 ? mid : mid + Math.PI;
            double opacity = ComputeArcOpacity(state.Model, item.GroupIndex, state.IsolatedGroup, state.FocusedRibbon, dim, hasIsolation);
            double finalAlpha = alpha * revealAlpha * opacity;
            if (finalAlpha <= 0.01)
            {
                continue;
            }

            dc.Save();
            dc.Transform(Matrix3x2.CreateRotation((float)rotation) * Matrix3x2.CreateTranslation(pos.X, pos.Y));
            layout.Paint(
                dc,
                new Point(-layout.Width * 0.5f, -layout.Height * 0.5f),
                new Paint(Oklch.WithAlpha(state.Tokens.Foreground, finalAlpha)));
            dc.Restore();
        }
    }

    private void DrawFocusRing(DrawingContext dc, in PaintState state, ReadOnlySpan<double> values)
    {
        var m = state.Metrics;
        Color ringColor = state.Tokens.FocusRing;

        if (state.KeyRibbon >= 0 && state.KeyRibbon < state.RibbonItems.Count
            && state.RibbonItems[state.KeyRibbon].Path is { } ribbonPath)
        {
            dc.StrokePath(ribbonPath, ringColor, s_focusRingStroke);
            return;
        }

        if (state.KeyGroup >= 0 && state.KeyGroup < state.ArcItems.Count)
        {
            int at = state.KeyGroup * ChordLayoutModel.ArcSlots;
            if (at + 2 < values.Length && values[at + 1] - values[at] > 1e-5)
            {
                double outer = m.OuterRadius + 3.0;
                double inner = Math.Max(2.0, m.InnerRadius - 3.0);
                double corner = m.ArcCornerRadius + 2.0;
                var key = (m.Center.X, m.Center.Y, outer, inner, values[at], values[at + 1], corner);
                if (_focusArcKey != key)
                {
                    _focusArcKey = key;
                    _focusArcPath = ChordLayoutModel.BuildSectorPath(m.Center, outer, inner, values[at], values[at + 1], corner);
                }
                if (_focusArcPath is not null)
                {
                    dc.StrokePath(_focusArcPath, ringColor, s_focusRingStroke);
                    return;
                }
            }
        }

        float r = (float)(m.OuterRadius + 4.0);
        var circle = new PathBuilder().AddCircle(m.Center, r).ToPath();
        dc.StrokePath(circle, ringColor, s_focusRingStroke);
    }

    private void DrawTooltip(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        double presence = Math.Clamp(state.TooltipPresence, 0.0, 1.0);
        var rect = new Rect(state.TooltipOrigin.X, state.TooltipOrigin.Y, state.TooltipSize.Width, state.TooltipSize.Height);
        if (rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
        var rr = new RoundRect(rect, (float)TooltipRadius);
        float scale = (float)(0.96 + 0.04 * presence);
        var center = rect.Center;

        bool useLayer = presence < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
        }

        bool useScale = MathF.Abs(scale - 1f) > 0.0005f;
        if (useScale)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
        }

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_floatingShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_floatingShadowLight1);
            dc.DrawBoxShadow(rr, s_floatingShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), (float)TooltipRadius), tokens.Border, s_tooltipBorderStroke);

        double y = rect.Top + TooltipPadY;
        double rightEdge = rect.Right - TooltipPadX;
        double innerMax = Math.Max(16.0, rect.Width - TooltipPadX * 2.0);

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            y += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity)
                : null;

            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));
            double x = rect.Left + TooltipPadX;

            if (row.Swatch is { } swatch)
            {
                float sw = (float)TooltipSwatchSize;
                var swRect = new Rect((float)x, (float)(y + (rowH - sw) * 0.5), sw, sw);
                float swRad = row.RoundSwatch ? sw * 0.5f : 3f;
                dc.FillRoundRect(new RoundRect(swRect, swRad), swatch);
                x += TooltipSwatchLead;
            }

            if (leftLayout is not null)
            {
                leftLayout.Paint(dc, new Point((float)x, (float)(y + (rowH - leftLayout.Height) * 0.5)), new Paint(row.LeftColor));
            }

            if (rightLayout is not null)
            {
                rightLayout.Paint(
                    dc,
                    new Point((float)(rightEdge - rightLayout.Width), (float)(y + (rowH - rightLayout.Height) * 0.5)),
                    new Paint(row.RightColor));
            }

            y += rowH;
        }

        if (useScale)
        {
            dc.Restore();
        }
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static double ComputeArcOpacity(ChordLayoutModel model, int groupIndex, int isolatedGroup, int focusedRibbon, double dim, bool hasIsolation)
    {
        if (!hasIsolation || groupIndex < 0)
        {
            return 1.0;
        }
        if (focusedRibbon >= 0 && focusedRibbon < model.Ribbons.Count)
        {
            var ribbon = model.Ribbons[focusedRibbon];
            return ribbon.Connects(groupIndex) ? 1.0 : Mix(1.0, ArcDimmedOpacity, dim);
        }
        if (isolatedGroup < 0)
        {
            return 1.0;
        }
        if (groupIndex == isolatedGroup)
        {
            return 1.0;
        }
        if (groupIndex < model.Groups.Count && isolatedGroup < model.Groups.Count
            && (model.Flows[isolatedGroup, groupIndex] > 0.0 || model.Flows[groupIndex, isolatedGroup] > 0.0))
        {
            return Mix(1.0, ArcPartnerOpacity, dim);
        }
        return Mix(1.0, ArcDimmedOpacity, dim);
    }

    private static VectorPath? EnsureArcPath(
        ChordArcDrawItem item,
        Point center,
        double outerR,
        double innerR,
        double start,
        double end,
        double corner)
    {
        var key = (center.X, center.Y, outerR, innerR, start, end, corner);
        if (item.PathKey != key || item.Path is null)
        {
            item.PathKey = key;
            item.Path = ChordLayoutModel.BuildSectorPath(center, outerR, innerR, start, end, corner);
        }
        return item.Path;
    }

    private static VectorPath? EnsureRibbonPath(
        ChordRibbonDrawItem item,
        Point center,
        double ribbonR,
        double sa0,
        double sa1,
        double ta0,
        double ta1)
    {
        var key = (center.X, center.Y, ribbonR, sa0, sa1, ta0, ta1);
        if (item.PathKey != key || item.Path is null)
        {
            item.PathKey = key;
            item.Path = ChordLayoutModel.BuildRibbonPath(center, ribbonR, sa0, sa1, ta0, ta1);
        }
        return item.Path;
    }

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth)
    {
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, quantizedW);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 192)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }

    private static double Mix(double a, double b, double t) => a + (b - a) * t;
}
