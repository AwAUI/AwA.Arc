using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-craft, zero-DOM-rebuild vector &amp; typography renderer for <see cref="Streamgraph"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>Streamgraph.cs</c>, <c>ChartCategoryAxis</c>,
/// and <c>ChartTooltip</c> visuals 1:1.
/// </summary>
internal sealed class StreamgraphRenderer
{
    private const float GapStrokeWidth = 2.0f;
    private const float CrosshairStrokeWidth = 1.0f;
    private const float TooltipRadius = 14.0f;
    private const float TooltipPadX = 12.0f;
    private const float TooltipPadY = 10.0f;
    private const float TooltipLineGap = 4.0f;
    private const float TooltipMinWidth = 156.0f;
    private const float TooltipMaxWidth = 256.0f;
    private const float HaloRadius = 1.5f;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gapStroke = new(GapStrokeWidth, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_crosshairStroke = new(CrosshairStrokeWidth);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Light & dark floating shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 12f, 32f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 36f, 0f, Color.FromRgba(0, 0, 0, 88));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 48));

    // 12-point circular offset kernel for uniform surface halo behind direct labels
    private static readonly Point[] s_haloOffsets = BuildHaloOffsets();

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Tabular);

    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private TextEngine? _lastTextEngine;

    private readonly Dictionary<uint, Color> _tintCache = new();
    private Color _cachedSurface;
    private bool _tintValid;

    private static Point[] BuildHaloOffsets()
    {
        const int count = 12;
        var pts = new Point[count];
        for (int i = 0; i < count; i++)
        {
            double angle = (i * 2.0 * Math.PI) / count;
            pts[i] = new Point((float)(Math.Cos(angle) * HaloRadius), (float)(Math.Sin(angle) * HaloRadius));
        }
        return pts;
    }

    public readonly struct LayerVisual
    {
        public required string Key { get; init; }
        public required string Name { get; init; }
        public required Color BaseColor { get; init; }
        public required double Presence { get; init; }
        public required VectorPath? Path { get; init; }
        public required bool HasDirectLabel { get; init; }
        public required double LabelX { get; init; }
        public required double LabelY { get; init; }
        public required double LabelOpacity { get; init; }
    }

    public readonly struct TooltipRow
    {
        public required Color Swatch { get; init; }
        public required string Name { get; init; }
        public required string Value { get; init; }
        public required double Emphasis { get; init; } // 1 = active, -1 = dimmed, 0 = normal
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required double PlotHeight { get; init; }
        public required bool HasData { get; init; }
        public required int VisibleLayerCount { get; init; }
        public required string EmptyMessage { get; init; }
        public required LayerVisual[] Layers { get; init; }
        public required string? ActiveSeriesKey { get; init; }
        public required double Isolate { get; init; }
        public required double CrosshairX { get; init; }
        public required double CrosshairShown { get; init; }
        public required bool ShowDirectLabels { get; init; }
        public required bool ShowXAxis { get; init; }
        public required IReadOnlyList<string>? Labels { get; init; }
        public required List<int> AxisPicks { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required double TooltipOpacity { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required string TooltipTitle { get; init; }
        public required List<TooltipRow> TooltipRows { get; init; }
    }

    public TextLayout GetLayout(TextEngine engine, string text, float size, bool medium = false, float maxWidth = float.PositiveInfinity, bool tabular = false)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 512)
        {
            _textCache.Clear();
        }

        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, size, medium, maxWKey, tabular);
        if (!_textCache.TryGetValue(key, out var layout))
        {
            var style = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = size,
                FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
            };
            float widthLimit = maxWKey > 0 ? maxWKey : float.PositiveInfinity;
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, widthLimit);
            _textCache[key] = layout;
        }
        return layout;
    }

    /// <summary>Measures the floating tooltip card size matching TKCode.Arc <c>ChartTooltip.Measure</c>.</summary>
    public Size MeasureTooltip(
        TextEngine engine,
        ArcDesignTokens tokens,
        string title,
        List<TooltipRow> rows,
        double availableWidth)
    {
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
        double maxWidth = Math.Max(60.0, Math.Min(TooltipMaxWidth, availableWidth));

        double contentW = 0.0;
        double contentH = 0.0;
        int lineCount = 0;

        if (!string.IsNullOrEmpty(title))
        {
            var titleLayout = GetLayout(engine, title, sizeXS, medium: false, tabular: true);
            contentW = Math.Max(contentW, titleLayout.Width);
            contentH += sizeXS * 1.4 + 2.0;
            lineCount++;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var nameLayout = GetLayout(engine, row.Name, sizeSM, medium: false);
            var valLayout = GetLayout(engine, row.Value, sizeSM, medium: true, tabular: true);
            double rowW = 10.0 + 8.0 + nameLayout.Width + 16.0 + valLayout.Width;
            double rowH = sizeSM * 1.4;
            contentW = Math.Max(contentW, rowW);
            contentH += rowH + (lineCount > 0 ? TooltipLineGap : 0.0);
            lineCount++;
        }

        double minW = Math.Min(TooltipMinWidth, maxWidth);
        double finalW = Math.Clamp(contentW + TooltipPadX * 2.0, minW, maxWidth);
        double finalH = contentH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(finalW), (float)Math.Ceiling(finalH));
    }

    /// <summary>Builds a closed ribbon <see cref="VectorPath"/> from top (left-to-right) and bottom (right-to-left) points.</summary>
    public static VectorPath? BuildBandPath(ReadOnlySpan<Point> top, ReadOnlySpan<Point> bottom)
    {
        int n = top.Length;
        if (n < 2 || bottom.Length < n)
        {
            return null;
        }
        var pb = new PathBuilder();
        pb.MoveTo(top[0]);
        for (int i = 1; i < n; i++)
        {
            pb.LineTo(top[i]);
        }
        for (int i = n - 1; i >= 0; i--)
        {
            pb.LineTo(bottom[i]);
        }
        pb.Close();
        return pb.ToPath();
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
        float ox = bounds.Left;
        float oy = bounds.Top;
        float width = bounds.Width;
        float plotH = (float)Math.Max(1.0, state.PlotHeight);

        EnsureTintCache(tokens.Surface);

        if (state.HasData && state.Layers.Length > 0)
        {
            DrawLayers(dc, ox, oy, in state);

            // Crosshair
            if (state.CrosshairShown > 0.001)
            {
                float cx = ox + MathF.Round((float)state.CrosshairX) + 0.5f;
                Color hairColor = Oklch.WithAlpha(tokens.Foreground, 0.5 * state.CrosshairShown);
                dc.DrawLine(new Point(cx, oy), new Point(cx, oy + plotH), hairColor, s_crosshairStroke);
            }

            // Direct inline layer labels with uniform surface halo
            if (state.ShowDirectLabels)
            {
                DrawDirectLabels(dc, textEngine, ox, oy, in state);
            }

            // Time / category axis under the plot
            if (state.ShowXAxis && state.Labels is { Count: > 0 } && state.AxisPicks.Count > 0)
            {
                DrawCategoryAxis(dc, textEngine, ox, oy, width, plotH, state.Labels, state.AxisPicks, tokens);
            }
        }

        // Empty or all-layers-hidden prompt
        if (!state.HasData || state.VisibleLayerCount == 0)
        {
            float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
            var msg = GetLayout(textEngine, state.EmptyMessage, sizeSM, medium: false);
            float mx = ox + (width - msg.Width) * 0.5f;
            float my = oy + (plotH - msg.Height) * 0.5f;
            msg.Paint(dc, new Point(MathF.Round(mx), MathF.Round(my)), new Paint(tokens.TextMuted));
        }

        // Focus ring around plot on keyboard focus
        if (state.ShowFocusRing)
        {
            var focusRect = new Rect(ox + 1f, oy + 1f, MathF.Max(2f, width - 2f), MathF.Max(2f, plotH - 2f));
            dc.StrokeRoundRect(new RoundRect(focusRect, 8f), tokens.FocusRing, s_focusRingStroke);
        }

        // Floating tooltip card
        if (state.TooltipOpacity > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, ox, oy, in state);
        }
    }

    private void DrawLayers(DrawingContext dc, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        var layers = state.Layers;
        string? active = state.ActiveSeriesKey;
        double isolate = Math.Clamp(state.Isolate, 0.0, 1.0);

        dc.Save();
        if (ox != 0f || oy != 0f)
        {
            dc.Translate(ox, oy);
        }

        // Draw non-active layers first, then active layer last so its 2px surface separator is completely crisp
        int activeIdx = -1;
        for (int s = 0; s < layers.Length; s++)
        {
            var layer = layers[s];
            if (layer.Path is null || layer.Presence <= 0.002)
            {
                continue;
            }
            bool isActive = active is not null && string.Equals(active, layer.Key, StringComparison.Ordinal);
            if (isActive)
            {
                activeIdx = s;
                continue;
            }

            double opacity = Math.Clamp(1.0 - 0.66 * isolate, 0.0, 1.0);
            Color fill = GetRestingTint(layer.BaseColor, tokens);
            Color effectiveFill = opacity >= 0.999 ? fill : Oklch.WithAlpha(fill, fill.A * opacity);

            dc.FillPath(layer.Path, effectiveFill);
            dc.StrokePath(layer.Path, tokens.Surface, s_gapStroke);
        }

        if (activeIdx >= 0)
        {
            var layer = layers[activeIdx];
            if (layer.Path is not null && layer.Presence > 0.002)
            {
                // Spotlighted layer uses full 100% series color (not 82% resting tint)
                dc.FillPath(layer.Path, layer.BaseColor);
                dc.StrokePath(layer.Path, tokens.Surface, s_gapStroke);
            }
        }

        dc.Restore();
    }

    private void DrawDirectLabels(DrawingContext dc, TextEngine engine, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        string? active = state.ActiveSeriesKey;
        double isolate = Math.Clamp(state.Isolate, 0.0, 1.0);
        var layers = state.Layers;

        for (int s = 0; s < layers.Length; s++)
        {
            var layer = layers[s];
            if (!layer.HasDirectLabel || layer.LabelOpacity <= 0.001 || layer.Presence <= 0.01)
            {
                continue;
            }

            double dim = active is not null && !string.Equals(active, layer.Key, StringComparison.Ordinal) ? isolate : 0.0;
            double opacity = Math.Clamp(layer.LabelOpacity * (1.0 - dim) * layer.Presence, 0.0, 1.0);
            if (opacity <= 0.01)
            {
                continue;
            }

            var text = GetLayout(engine, layer.Name, sizeXS, medium: true);
            float tx = ox + MathF.Round((float)(layer.LabelX - text.Width * 0.5));
            float ty = oy + MathF.Round((float)(layer.LabelY - text.Height * 0.5));

            // Uniform surface-colored halo (isolated layer prevents alpha stacking across the 12 radial offsets)
            var haloBounds = new Rect(tx - HaloRadius - 2f, ty - HaloRadius - 2f, text.Width + (HaloRadius + 2f) * 2f, text.Height + (HaloRadius + 2f) * 2f);
            dc.PushLayer(new LayerOptions((float)(0.85 * opacity), BlendMode.SrcOver, haloBounds));
            var surfacePaint = new Paint(tokens.Surface);
            for (int k = 0; k < s_haloOffsets.Length; k++)
            {
                var off = s_haloOffsets[k];
                text.Paint(dc, new Point(tx + off.X, ty + off.Y), surfacePaint);
            }
            dc.PopLayer();

            // Crisp foreground label on top
            Color fg = opacity >= 0.999 ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * opacity);
            text.Paint(dc, new Point(tx, ty), new Paint(fg));
        }
    }

    private void DrawCategoryAxis(
        DrawingContext dc,
        TextEngine engine,
        float ox,
        float oy,
        float plotWidth,
        float plotHeight,
        IReadOnlyList<string> labels,
        List<int> picks,
        ArcDesignTokens tokens)
    {
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        int last = labels.Count - 1;
        float top = oy + plotHeight + 8f;
        var mutedPaint = new Paint(tokens.TextMuted);

        for (int i = 0; i < picks.Count; i++)
        {
            int index = picks[i];
            if (index < 0 || index >= labels.Count) continue;
            string label = labels[index];
            if (string.IsNullOrEmpty(label)) continue;

            double share = last > 0 ? (double)index / last : 0.5;
            var text = GetLayout(engine, label, sizeXS, medium: false, tabular: true);
            float x = ox + MathF.Round((float)(share * plotWidth - share * text.Width));
            text.Paint(dc, new Point(x, top), mutedPaint);
        }
    }

    private void DrawTooltip(DrawingContext dc, TextEngine engine, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        double opacity = Math.Clamp(state.TooltipOpacity, 0.0, 1.0);
        var size = state.TooltipSize;
        float cardX = ox + MathF.Round(state.TooltipOrigin.X);
        float cardY = oy + MathF.Round(state.TooltipOrigin.Y);
        float scale = (float)(0.96 + 0.04 * opacity);
        float centerX = cardX + size.Width * 0.5f;
        float centerY = cardY + size.Height * 0.5f;

        var layerBounds = new Rect(cardX - 40f, cardY - 40f, size.Width + 80f, size.Height + 80f);
        dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, layerBounds));
        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            var m = Matrix3x2.CreateTranslation(-centerX, -centerY)
                  * Matrix3x2.CreateScale(scale, scale)
                  * Matrix3x2.CreateTranslation(centerX, centerY);
            dc.Transform(m);
        }

        var cardRect = new Rect(cardX, cardY, size.Width, size.Height);
        float radius = (float)Math.Min(TooltipRadius, tokens.RadiusPanel > 0 ? tokens.RadiusPanel : TooltipRadius);
        var rr = new RoundRect(cardRect, radius);

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_tipShadowDark1);
            dc.DrawBoxShadow(rr, s_tipShadowDark2);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_tipShadowLight1);
            dc.DrawBoxShadow(rr, s_tipShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, s_tooltipBorderStroke);

        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
        float x = cardX + TooltipPadX;
        float y = cardY + TooltipPadY;
        float innerW = MathF.Max(1f, size.Width - TooltipPadX * 2f + 1f);
        bool drewAny = false;

        if (!string.IsNullOrEmpty(state.TooltipTitle))
        {
            float h = sizeXS * 1.4f;
            var titleLayout = GetLayout(engine, state.TooltipTitle, sizeXS, medium: false, maxWidth: innerW, tabular: true);
            titleLayout.Paint(dc, new Point(x, y + (h - titleLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
            y += h + 2f;
            drewAny = true;
        }

        var rows = state.TooltipRows;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (drewAny)
            {
                y += TooltipLineGap;
            }
            drewAny = true;

            float h = sizeSM * 1.4f;
            double rowAlpha = row.Emphasis < 0 ? 0.5 : 1.0;

            // 10 × 2.5px rounded swatch bar (matching TKCode.Arc ChartTooltip LineKind.Row)
            float my = y + h * 0.5f;
            Color swatchCol = rowAlpha >= 0.999 ? row.Swatch : Oklch.WithAlpha(row.Swatch, row.Swatch.A * rowAlpha);
            dc.FillRoundRect(new RoundRect(new Rect(x, my - 1.25f, 10f, 2.5f), 1.25f), swatchCol);

            // Right-aligned tabular value
            var valLayout = GetLayout(engine, row.Value, sizeSM, medium: true, tabular: true);
            float valX = cardX + size.Width - TooltipPadX - valLayout.Width;
            Color valCol = rowAlpha >= 0.999 ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * rowAlpha);
            valLayout.Paint(dc, new Point(valX, y + (h - valLayout.Height) * 0.5f), new Paint(valCol));

            // Series name
            Color baseNameCol = row.Emphasis > 0 ? tokens.Foreground : tokens.TextSecondary;
            Color nameCol = rowAlpha >= 0.999 ? baseNameCol : Oklch.WithAlpha(baseNameCol, baseNameCol.A * rowAlpha);
            float nameMaxW = MathF.Max(1f, valX - 16f - (x + 18f) + 1f);
            var nameLayout = GetLayout(engine, row.Name, sizeSM, medium: row.Emphasis > 0, maxWidth: nameMaxW);
            nameLayout.Paint(dc, new Point(x + 18f, y + (h - nameLayout.Height) * 0.5f), new Paint(nameCol));

            y += h;
        }

        dc.Restore();
        dc.PopLayer();
    }

    private void EnsureTintCache(Color surface)
    {
        if (_tintValid && _cachedSurface == surface)
        {
            return;
        }
        _tintValid = true;
        _cachedSurface = surface;
        _tintCache.Clear();
    }

    private Color GetRestingTint(Color baseColor, ArcDesignTokens tokens)
    {
        uint key = PackColor(baseColor);
        if (!_tintCache.TryGetValue(key, out var tint))
        {
            tint = StreamgraphMath.RestingTint(baseColor, tokens);
            _tintCache[key] = tint;
        }
        return tint;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
