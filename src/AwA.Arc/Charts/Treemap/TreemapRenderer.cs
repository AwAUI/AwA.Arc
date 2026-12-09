using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-craft, zero-DOM-rebuild vector &amp; typography renderer for <see cref="Treemap"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>TreemapStage</c>, stepped 5-swatch color scale,
/// and <c>ChartsBTooltip</c> floating readout card 1:1.
/// </summary>
internal sealed class TreemapRenderer
{
    private const float TooltipRadius = 14.0f;
    private const float TooltipPadX = 12.0f;
    private const float TooltipPadY = 10.0f;
    private const float TooltipRowGap = 2.0f;
    private const float TooltipColumnGap = 12.0f;
    private const float TooltipMinWidth = 160.0f;
    private const float TooltipMaxWidth = 256.0f;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_activeStroke = new(2.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_parentStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);

    // Floating shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 12f, 32f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 36f, 0f, Color.FromRgba(0, 0, 0, 88));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 48));

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Tabular, bool Ellipsis);

    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private TextEngine? _lastTextEngine;

    public readonly struct DrawnTile
    {
        public required string Id { get; init; }
        public required string Label { get; init; }
        public required string FormattedValue { get; init; }
        public required Rect Rect { get; init; }
        public required double Opacity { get; init; }
        public required double Dim { get; init; }
        public required int Level { get; init; }
        public required bool IsHeader { get; init; }
        public required Color Hue { get; init; }
        public required Color Fill { get; init; }
        public required bool IsActive { get; init; }
        public required bool IsActiveParent { get; init; }
    }

    public readonly struct TooltipLine
    {
        public required string Left { get; init; }
        public string? Right { get; init; }
        public required bool IsPrimary { get; init; }
        public bool RightMedium { get; init; }
        public bool Tabular { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required float StageHeight { get; init; }
        public required float StageRadius { get; init; }
        public required float FigureGap { get; init; }
        public required bool IsEmpty { get; init; }
        public required string EmptyLabel { get; init; }
        public required bool IsAnimating { get; init; }
        public required IReadOnlyList<DrawnTile> Tiles { get; init; }
        public required bool ShowStageFocusRing { get; init; }
        public required bool IsColored { get; init; }
        public required string ColorLabel { get; init; }
        public required string ColorLoText { get; init; }
        public required string ColorHiText { get; init; }
        public required Color ColorScaleHue { get; init; }
        public required double TooltipOpacity { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required IReadOnlyList<TooltipLine> TooltipLines { get; init; }
    }

    public TextLayout GetLayout(
        TextEngine engine,
        string text,
        float size,
        bool medium = false,
        float maxWidth = float.PositiveInfinity,
        bool tabular = false,
        bool ellipsis = false)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 1024)
        {
            _textCache.Clear();
        }

        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, size, medium, maxWKey, tabular, ellipsis && maxWKey > 0);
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
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                Ellipsis = ellipsis && maxWKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            };
            layout = engine.CreateLayout(text, para, widthLimit);
            _textCache[key] = layout;
        }
        return layout;
    }

    public Size MeasureTooltip(
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<TooltipLine> lines,
        double availableWidth)
    {
        if (lines.Count == 0)
        {
            return default;
        }

        float sizeXS = ResolveTypeXS(tokens);
        float sizeSM = ResolveTypeSM(tokens);
        double maxW = Math.Max(80.0, Math.Min(TooltipMaxWidth, availableWidth));
        double innerMax = Math.Max(20.0, maxW - TooltipPadX * 2.0);

        double contentW = 0.0;
        double contentH = 0.0;

        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            float fontSize = line.IsPrimary ? sizeSM : sizeXS;
            float minH = line.IsPrimary ? sizeSM * 1.35f : sizeXS * 1.5f;

            double rightW = 0.0;
            float rightH = 0f;
            if (!string.IsNullOrEmpty(line.Right))
            {
                var rl = GetLayout(engine, line.Right, fontSize, medium: line.RightMedium, tabular: true);
                rightW = rl.Width;
                rightH = rl.Height;
            }

            double leftAvail = string.IsNullOrEmpty(line.Right)
                ? innerMax
                : Math.Max(16.0, innerMax - rightW - TooltipColumnGap);
            var ll = GetLayout(engine, line.Left, fontSize, medium: false, maxWidth: (float)leftAvail, tabular: line.Tabular, ellipsis: true);

            double rowW = ll.Width + (string.IsNullOrEmpty(line.Right) ? 0.0 : TooltipColumnGap + rightW);
            double rowH = Math.Max(minH, Math.Max(ll.Height, rightH));
            contentW = Math.Max(contentW, rowW);
            contentH += (i > 0 ? TooltipRowGap : 0.0) + rowH;
        }

        double minW = Math.Min(TooltipMinWidth, maxW);
        double finalW = Math.Clamp(contentW + TooltipPadX * 2.0, minW, maxW);
        double finalH = contentH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(finalW), (float)Math.Ceiling(finalH));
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
        float stageH = MathF.Max(1f, state.StageHeight);
        var stageRect = new Rect(ox, oy, width, stageH);

        if (state.IsEmpty)
        {
            float sizeSM = ResolveTypeSM(tokens);
            var emptyLayout = GetLayout(textEngine, state.EmptyLabel, sizeSM, medium: false);
            float ex = ox + (width - emptyLayout.Width) * 0.5f;
            float ey = oy + (stageH - emptyLayout.Height) * 0.5f;
            emptyLayout.Paint(dc, new Point(MathF.Round(ex), MathF.Round(ey)), new Paint(tokens.TextMuted));
            return;
        }

        float stageRad = MathF.Min(state.StageRadius, MathF.Min(width, stageH) * 0.5f);

        // 1. Clipped tile stage (rounded to StageRadius = 12)
        dc.Save();
        dc.ClipRoundRect(new RoundRect(stageRect, stageRad));

        var tiles = state.Tiles;
        for (int i = 0; i < tiles.Count; i++)
        {
            var tile = tiles[i];
            var r = tile.Rect;
            if (tile.Opacity < 0.01 || r.Width < 0.5f || r.Height < 0.5f)
            {
                continue;
            }

            var shifted = new Rect(ox + r.Left, oy + r.Top, r.Width, r.Height);
            float baseRad = tile.IsHeader ? 8f : 6f;
            float rad = MathF.Min(baseRad, MathF.Min(r.Width, r.Height) * 0.5f);
            double effectiveOpacity = Math.Clamp(tile.Opacity * (1.0 - 0.5 * tile.Dim), 0.0, 1.0);
            if (effectiveOpacity < 0.01)
            {
                continue;
            }

            bool labelled = r.Width > (float)TreemapMath.MinLabelWidth && r.Height > (float)TreemapMath.MinLabelHeight;
            bool outlined = tile.IsActive || tile.IsActiveParent;

            if (!labelled && !outlined)
            {
                Color flatFill = effectiveOpacity >= 0.999
                    ? tile.Fill
                    : Oklch.WithAlpha(tile.Fill, tile.Fill.A * effectiveOpacity);
                dc.FillRoundRect(new RoundRect(shifted, rad), flatFill);
                continue;
            }

            bool pushLayer = effectiveOpacity < 0.999;
            if (pushLayer)
            {
                dc.PushLayer(new LayerOptions((float)effectiveOpacity, BlendMode.SrcOver, Inflate(shifted, 2f)));
            }

            dc.FillRoundRect(new RoundRect(shifted, rad), tile.Fill);

            if (labelled)
            {
                DrawTileLabels(dc, textEngine, shifted, in tile, tokens, state.IsAnimating);
            }

            if (tile.IsActive)
            {
                var ringRect = Deflate(shifted, 1f);
                if (ringRect.Width > 0.5f && ringRect.Height > 0.5f)
                {
                    dc.StrokeRoundRect(new RoundRect(ringRect, MathF.Max(0f, rad - 1f)), tokens.Foreground, s_activeStroke);
                }
            }
            else if (tile.IsActiveParent)
            {
                var ringRect = Deflate(shifted, 0.5f);
                if (ringRect.Width > 0.5f && ringRect.Height > 0.5f)
                {
                    dc.StrokeRoundRect(new RoundRect(ringRect, MathF.Max(0f, rad - 0.5f)), Oklch.WithAlpha(tile.Hue, 0.7), s_parentStroke);
                }
            }

            if (pushLayer)
            {
                dc.PopLayer();
            }
        }

        dc.Restore();

        // 2. Stage keyboard focus ring when stage is focused and no individual tile is active yet
        if (state.ShowStageFocusRing)
        {
            var focusRect = Deflate(stageRect, 1f);
            dc.StrokeRoundRect(new RoundRect(focusRect, MathF.Max(0f, stageRad - 1f)), tokens.FocusRing, s_activeStroke);
        }

        // 3. Stepped 5-swatch color scale beneath the stage (never a gradient)
        if (state.IsColored)
        {
            DrawColorScale(dc, textEngine, ox, oy + stageH + state.FigureGap, in state);
        }

        // 4. Floating tabular tooltip (drawn outside stage clip so ShadowFloating never hard-clips)
        if (state.TooltipOpacity > 0.001 && state.TooltipLines.Count > 0)
        {
            DrawTooltip(dc, textEngine, ox, oy, in state);
        }
    }

    private void DrawTileLabels(
        DrawingContext dc,
        TextEngine engine,
        Rect rect,
        in DrawnTile tile,
        ArcDesignTokens tokens,
        bool isAnimating)
    {
        float sizeXS = ResolveTypeXS(tokens);
        Color fg = TreemapMath.AutoContrastForeground(tile.Fill, tokens);
        var fgPaint = new Paint(fg);

        var clipRect = Deflate(rect, 1f);
        if (clipRect.Width <= 1f || clipRect.Height <= 1f)
        {
            return;
        }

        dc.Save();
        dc.ClipRect(clipRect);

        if (tile.IsHeader)
        {
            var valLayout = GetLayout(engine, tile.FormattedValue, sizeXS, medium: false, tabular: true);
            float labelRoom = isAnimating
                ? MathF.Max(0f, rect.Width - 16f - 8f - sizeXS * 3f)
                : MathF.Max(0f, rect.Width - 16f - 8f - valLayout.Width);
            var labelLayout = GetLayout(
                engine,
                tile.Label,
                sizeXS,
                medium: true,
                maxWidth: isAnimating ? float.PositiveInfinity : MathF.Max(1f, labelRoom),
                ellipsis: !isAnimating);

            float y = rect.Top + 3f + (16f - labelLayout.Height) * 0.5f;
            labelLayout.Paint(dc, new Point(MathF.Round(rect.Left + 8f), MathF.Round(y)), fgPaint);

            float valX = rect.Right - 8f - valLayout.Width;
            if (valX > rect.Left + 8f + 16f)
            {
                float vy = rect.Top + 3f + (16f - valLayout.Height) * 0.5f;
                valLayout.Paint(dc, new Point(MathF.Round(valX), MathF.Round(vy)), new Paint(Oklch.WithAlpha(fg, fg.A * 0.60)));
            }
        }
        else
        {
            float padX = tile.Level == 2 ? 7f : 8f;
            float padY = tile.Level == 2 ? 5f : 6f;
            float room = MathF.Max(1f, rect.Width - padX * 2f);

            var nameLayout = GetLayout(
                engine,
                tile.Label,
                sizeXS,
                medium: true,
                maxWidth: isAnimating ? float.PositiveInfinity : room,
                ellipsis: !isAnimating);

            float ny = rect.Top + padY + (16f - nameLayout.Height) * 0.5f;
            nameLayout.Paint(dc, new Point(MathF.Round(rect.Left + padX), MathF.Round(ny)), fgPaint);

            if (rect.Height > (float)TreemapMath.MinValueHeight)
            {
                var valLayout = GetLayout(
                    engine,
                    tile.FormattedValue,
                    sizeXS,
                    medium: false,
                    maxWidth: isAnimating ? float.PositiveInfinity : room,
                    tabular: true,
                    ellipsis: !isAnimating);
                float vy = rect.Top + padY + 17f + (16f - valLayout.Height) * 0.5f;
                valLayout.Paint(dc, new Point(MathF.Round(rect.Left + padX), MathF.Round(vy)), new Paint(Oklch.WithAlpha(fg, fg.A * 0.72)));
            }
        }

        dc.Restore();
    }

    private void DrawColorScale(DrawingContext dc, TextEngine engine, float ox, float y, in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = ResolveTypeXS(tokens);
        float height = MathF.Ceiling(sizeXS * 1.5f);
        float x = ox;

        var labelLayout = GetLayout(engine, state.ColorLabel, sizeXS, medium: false);
        labelLayout.Paint(dc, new Point(MathF.Round(x), MathF.Round(y + (height - labelLayout.Height) * 0.5f)), new Paint(tokens.TextSecondary));
        x += labelLayout.Width + 12f;

        var loLayout = GetLayout(engine, state.ColorLoText, sizeXS, medium: false, tabular: true);
        loLayout.Paint(dc, new Point(MathF.Round(x), MathF.Round(y + (height - loLayout.Height) * 0.5f)), new Paint(tokens.TextMuted));
        x += loLayout.Width + 8f;

        float swatchY = y + (height - 10f) * 0.5f;
        for (int i = 0; i < TreemapMath.ColorSteps; i++)
        {
            Color fill = TreemapMath.MixIn(state.ColorScaleHue, TreemapMath.StepShare(i), tokens.Surface);
            dc.FillRoundRect(new RoundRect(new Rect(x + i * 20f, swatchY, 18f, 10f), 3f), fill);
        }
        x += TreemapMath.ColorSteps * 20f - 2f + 8f;

        var hiLayout = GetLayout(engine, state.ColorHiText, sizeXS, medium: false, tabular: true);
        hiLayout.Paint(dc, new Point(MathF.Round(x), MathF.Round(y + (height - hiLayout.Height) * 0.5f)), new Paint(tokens.TextMuted));
    }

    private void DrawTooltip(DrawingContext dc, TextEngine engine, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        double opacity = Math.Clamp(state.TooltipOpacity, 0.0, 1.0);
        var size = state.TooltipSize;
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }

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
        dc.StrokeRoundRect(new RoundRect(Deflate(cardRect, 0.5f), MathF.Max(0f, radius - 0.5f)), tokens.Border, s_tooltipBorderStroke);

        float sizeXS = ResolveTypeXS(tokens);
        float sizeSM = ResolveTypeSM(tokens);
        float x = cardX + TooltipPadX;
        float rightEdge = cardX + size.Width - TooltipPadX;
        float innerW = MathF.Max(16f, size.Width - TooltipPadX * 2f);
        float y = cardY + TooltipPadY;

        var lines = state.TooltipLines;
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                y += TooltipRowGap;
            }
            var line = lines[i];
            float fontSize = line.IsPrimary ? sizeSM : sizeXS;
            float minH = line.IsPrimary ? sizeSM * 1.35f : sizeXS * 1.5f;

            TextLayout? rightLayout = null;
            if (!string.IsNullOrEmpty(line.Right))
            {
                rightLayout = GetLayout(engine, line.Right, fontSize, medium: line.RightMedium, tabular: true);
            }

            float leftMax = rightLayout is not null
                ? MathF.Max(16f, innerW - rightLayout.Width - TooltipColumnGap)
                : innerW;
            var leftLayout = GetLayout(engine, line.Left, fontSize, medium: false, maxWidth: leftMax, tabular: line.Tabular, ellipsis: true);

            float rowH = MathF.Max(minH, MathF.Max(leftLayout.Height, rightLayout?.Height ?? 0f));
            Color textColor = line.IsPrimary ? tokens.Foreground : tokens.TextMuted;

            leftLayout.Paint(dc, new Point(MathF.Round(x), MathF.Round(y + (rowH - leftLayout.Height) * 0.5f)), new Paint(textColor));

            if (rightLayout is not null)
            {
                float rx = rightEdge - rightLayout.Width;
                Color rightColor = line.IsPrimary ? tokens.Foreground : tokens.TextSecondary;
                rightLayout.Paint(dc, new Point(MathF.Round(rx), MathF.Round(y + (rowH - rightLayout.Height) * 0.5f)), new Paint(rightColor));
            }

            y += rowH;
        }

        dc.Restore();
        dc.PopLayer();
    }

    private static float ResolveTypeXS(ArcDesignTokens tokens)
        => (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);

    private static float ResolveTypeSM(ArcDesignTokens tokens)
        => (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 14.0);

    private static Rect Deflate(Rect r, float amount)
        => new(r.Left + amount, r.Top + amount, MathF.Max(0f, r.Width - amount * 2f), MathF.Max(0f, r.Height - amount * 2f));

    private static Rect Inflate(Rect r, float amount)
        => new(r.Left - amount, r.Top - amount, r.Width + amount * 2f, r.Height + amount * 2f);
}
