using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Snapshot of live animation &amp; camera state painted by <see cref="InfiniteMoodboardPainter"/>.</summary>
internal readonly struct MoodboardRenderSnapshot
{
    public required IReadOnlyList<MoodboardItem> VisibleItems { get; init; }
    public required int RowStride { get; init; }
    public required float CellWidth { get; init; }
    public required float CellHeight { get; init; }
    public required float Gap { get; init; }
    public required Point PanOffset { get; init; }
    public required double Zoom { get; init; }
    public required Point Velocity { get; init; }
    public required Point TrailOffset { get; init; }
    public required double TiltRadians { get; init; }
    public required bool FullMotion { get; init; }
    public required bool IsDraggingBoard { get; init; }
    public required MoodboardCellKey? HoveredCell { get; init; }
    public required MoodboardCellKey? FocusedCell { get; init; }
    public required bool ShowFocusRing { get; init; }
    public required MoodboardItem? ShownExpandedItem { get; init; }
    public required int ShownExpandedVisibleIndex { get; init; }
    public required MoodboardCellKey? ExpandedCell { get; init; }
    public required bool IsSelectedOpen { get; init; }
    public required bool FliesOnExpansion { get; init; }
    public required double ExpansionProgress { get; init; }
    public required double ActivePullOffsetY { get; init; }
    public required Rect LiveHomeRect { get; init; }
    public required Rect ExpandedTargetRect { get; init; }
    public required Func<MoodboardItem, int, double> ResolveAspectRatio { get; init; }
    public required ArcDesignTokens Tokens { get; init; }
}

/// <summary>One visible tile's live screen-space placement recorded during paint for exact hit-testing.</summary>
internal readonly record struct MoodboardPaintedTile(
    MoodboardCellGeometry Geometry,
    MoodboardItem Item,
    Rect ScreenRect);

/// <summary>
/// High-fidelity <see cref="DrawingContext"/> renderer for <see cref="InfiniteMoodboard"/>:
/// world-locked spatial dot grid, culled toroidal tiles with depth-driven parallax trailing &amp; velocity tilt,
/// subtle peripheral vignette, receding Gaussian-blurred board layer, dimmed lightbox scrim, and
/// shared-element spring-morphing expanded photo card.
/// </summary>
internal static class InfiniteMoodboardPainter
{
    private const float BaseDotSpacing = 56f;
    private const float BoardBlurRadiusMax = 6f;
    private const float TileCornerRadius = 14f;
    private const float ExpandedCornerRadius = 16f;

    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly ConcurrentDictionary<int, Filter> s_blurCache = new();

    private static readonly BoxShadow s_restingLight1 = new(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.06f));
    private static readonly BoxShadow s_restingLight2 = new(0f, 4f, 12f, -2f, new Color(0f, 0f, 0f, 0.09f));
    private static readonly BoxShadow s_restingDark1 = new(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.34f));
    private static readonly BoxShadow s_restingDark2 = new(0f, 6f, 16f, -2f, new Color(0f, 0f, 0f, 0.38f));

    private static readonly BoxShadow s_raisedLight1 = new(0f, 2f, 6f, 0f, new Color(0f, 0f, 0f, 0.09f));
    private static readonly BoxShadow s_raisedLight2 = new(0f, 10f, 24f, -4f, new Color(0f, 0f, 0f, 0.15f));
    private static readonly BoxShadow s_raisedDark1 = new(0f, 2f, 8f, 0f, new Color(0f, 0f, 0f, 0.44f));
    private static readonly BoxShadow s_raisedDark2 = new(0f, 12f, 28f, -4f, new Color(0f, 0f, 0f, 0.50f));

    private static readonly BoxShadow s_floating1 = new(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.24f));
    private static readonly BoxShadow s_floating2 = new(0f, 20f, 44f, -6f, new Color(0f, 0f, 0f, 0.42f));

    public static Rect Paint(
        DrawingContext dc,
        Rect bounds,
        in MoodboardRenderSnapshot snap,
        List<MoodboardPaintedTile> paintedTilesOut)
    {
        paintedTilesOut.Clear();
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return default;
        }

        var tokens = snap.Tokens;
        bool isDark = tokens.IsDark;
        Color canvasSurface = tokens.SurfaceMuted;

        // Solid canvas mat underneath everything so receding board edges blend seamlessly.
        dc.FillRect(bounds, canvasSurface);

        double rawP = snap.ExpansionProgress;
        double clampedP = Math.Clamp(rawP, 0.0, 1.0);
        bool hasExpanded = snap.ShownExpandedItem is not null;
        double pullProgress = Math.Clamp(Math.Max(0.0, snap.ActivePullOffsetY) / 180.0, 0.0, 1.0);

        bool recedeBoard = hasExpanded && snap.FliesOnExpansion && clampedP > 0.001;
        bool dimReducedBoard = hasExpanded && !snap.FliesOnExpansion && clampedP > 0.001;

        bool pushedBoardLayer = false;
        float recedeScale = 1f;
        if (recedeBoard)
        {
            double boardProgress = clampedP * (1.0 - 0.6 * pullProgress);
            float blur = (float)(BoardBlurRadiusMax * boardProgress);
            recedeScale = (float)(1.0 - 0.035 * boardProgress);
            float boardOpacity = (float)(1.0 - 0.16 * boardProgress);
            Filter? filter = blur > 0.15f ? GetBlurFilter(blur) : null;
            dc.PushLayer(new LayerOptions(boardOpacity, BlendMode.SrcOver, bounds, filter));
            pushedBoardLayer = true;
        }
        else if (dimReducedBoard)
        {
            float boardOpacity = (float)(1.0 - 0.18 * clampedP);
            dc.PushLayer(new LayerOptions(boardOpacity, BlendMode.SrcOver, bounds));
            pushedBoardLayer = true;
        }

        dc.Save();
        if (MathF.Abs(recedeScale - 1f) > 0.0005f)
        {
            float cx = bounds.X + bounds.Width * 0.5f;
            float cy = bounds.Y + bounds.Height * 0.5f;
            var m = Matrix3x2.CreateTranslation(-cx, -cy)
                  * Matrix3x2.CreateScale(recedeScale, recedeScale)
                  * Matrix3x2.CreateTranslation(cx, cy);
            dc.Transform(in m);
        }

        // World-locked spatial dot grid.
        PaintDotGrid(dc, bounds, snap.PanOffset, snap.Zoom, tokens);

        // Culled toroidal tile field.
        PaintTiles(dc, bounds, in snap, paintedTilesOut);

        // Subtle peripheral edge vignette for atmospheric framing.
        PaintEdgeFade(dc, bounds, canvasSurface, isDark);

        dc.Restore();
        if (pushedBoardLayer)
        {
            dc.PopLayer();
        }

        // Expanded lightbox overlay (scrim + shared-element spring morphing photo).
        if (!hasExpanded || (!snap.IsSelectedOpen && clampedP <= 0.001))
        {
            return default;
        }

        Color baseScrim = isDark
            ? Color.FromRgba(0x09, 0x09, 0x0C, 0xDC)
            : Color.FromRgba(0x0C, 0x0C, 0x10, 0xCC);
        float scrimAlpha = (float)(baseScrim.A * clampedP * (1.0 - 0.72 * pullProgress));
        if (scrimAlpha > 0.002f)
        {
            dc.FillRect(bounds, new Color(baseScrim.R, baseScrim.G, baseScrim.B, scrimAlpha));
        }

        Rect targetRect = snap.ExpandedTargetRect;
        if (targetRect.Width <= 1f || targetRect.Height <= 1f)
        {
            return default;
        }

        Rect shownRect;
        float cornerRadius;
        float cardOpacity;
        if (snap.FliesOnExpansion)
        {
            double pullScale = 1.0 - 0.12 * pullProgress;
            Rect pulledTarget = InfiniteMoodboardPhysics.ScaleAroundCenter(targetRect, pullScale);
            pulledTarget = new Rect(
                pulledTarget.X,
                pulledTarget.Y + (float)snap.ActivePullOffsetY,
                pulledTarget.Width,
                pulledTarget.Height);
            shownRect = InfiniteMoodboardPhysics.LerpRect(snap.LiveHomeRect, pulledTarget, rawP);
            cornerRadius = TileCornerRadius + (ExpandedCornerRadius - TileCornerRadius) * (float)clampedP;
            cardOpacity = 1f;
        }
        else
        {
            shownRect = new Rect(
                targetRect.X,
                targetRect.Y + (float)snap.ActivePullOffsetY,
                targetRect.Width,
                targetRect.Height);
            cornerRadius = ExpandedCornerRadius;
            cardOpacity = (float)clampedP;
        }

        if (cardOpacity > 0.005f && shownRect.Width > 1f && shownRect.Height > 1f)
        {
            bool pushedCardOpacity = cardOpacity < 0.999f;
            if (pushedCardOpacity)
            {
                dc.PushLayer(new LayerOptions(cardOpacity, BlendMode.SrcOver, shownRect.Inflate(48f)));
            }

            var expandedShape = new RoundRect(shownRect, cornerRadius);
            float shadowWeight = (float)Math.Clamp(clampedP * (1.0 - 0.35 * pullProgress), 0.15, 1.0);
            dc.DrawBoxShadow(expandedShape, ScaleShadow(s_floating1, shadowWeight));
            dc.DrawBoxShadow(expandedShape, ScaleShadow(s_floating2, shadowWeight));

            dc.FillRoundRect(expandedShape, tokens.SurfaceMuted);
            dc.Save();
            dc.ClipRoundRect(expandedShape);
            InfiniteMoodboardArtwork.Paint(dc, shownRect, snap.ShownExpandedItem!, snap.ShownExpandedVisibleIndex, tokens);
            dc.Restore();

            // Subtle crisp rim so dark photos read against the dark scrim.
            var rimShape = new RoundRect(shownRect.Inflate(-0.5f), MathF.Max(0f, cornerRadius - 0.5f));
            dc.StrokeRoundRect(rimShape, Oklch.WithAlpha(Color.White, isDark ? 0.14 : 0.18), s_hairlineStroke);

            if (pushedCardOpacity)
            {
                dc.PopLayer();
            }
        }

        return shownRect;
    }

    private static void PaintDotGrid(
        DrawingContext dc,
        Rect bounds,
        Point panOffset,
        double zoom,
        ArcDesignTokens tokens)
    {
        float spacing = MathF.Max(18f, BaseDotSpacing * (float)zoom);
        Color dotColor = Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.09 : 0.08);
        if (dotColor.A <= 0.002f)
        {
            return;
        }

        float startX = ModF(panOffset.X, spacing);
        float startY = ModF(panOffset.Y, spacing);
        float dotSize = Math.Clamp(2f * (float)Math.Sqrt(zoom), 1.5f, 3f);
        float half = dotSize * 0.5f;

        for (float y = bounds.Y + startY - spacing; y <= bounds.Bottom + spacing; y += spacing)
        {
            if (y + half < bounds.Y || y - half > bounds.Bottom)
            {
                continue;
            }
            for (float x = bounds.X + startX - spacing; x <= bounds.Right + spacing; x += spacing)
            {
                if (x + half < bounds.X || x - half > bounds.Right)
                {
                    continue;
                }
                dc.FillRect(new Rect(x - half, y - half, dotSize, dotSize), dotColor);
            }
        }
    }

    private static void PaintTiles(
        DrawingContext dc,
        Rect bounds,
        in MoodboardRenderSnapshot snap,
        List<MoodboardPaintedTile> paintedTilesOut)
    {
        int count = snap.VisibleItems.Count;
        if (count == 0)
        {
            return;
        }

        double zoom = Math.Clamp(snap.Zoom, 0.4, 2.5);
        double cellW = snap.CellWidth;
        double cellH = snap.CellHeight;
        double gap = snap.Gap;
        double pitchX = cellW + gap;
        double pitchY = cellH + gap;

        double overscanX = pitchX * 1.1;
        double overscanY = pitchY * 1.35;

        double worldMinX = (-snap.PanOffset.X) / zoom - overscanX;
        double worldMaxX = (bounds.Width - snap.PanOffset.X) / zoom + overscanX;
        double worldMinY = (-snap.PanOffset.Y) / zoom - overscanY;
        double worldMaxY = (bounds.Height - snap.PanOffset.Y) / zoom + overscanY;

        int minCx = (int)Math.Floor(worldMinX / pitchX);
        int maxCx = (int)Math.Ceiling(worldMaxX / pitchX);
        int minCy = (int)Math.Floor(worldMinY / pitchY);
        int maxCy = (int)Math.Ceiling(worldMaxY / pitchY);

        // Hard safety clamp against absurd cell counts on extreme zoom-out.
        if (maxCx - minCx > 40)
        {
            int mid = (minCx + maxCx) / 2;
            minCx = mid - 20;
            maxCx = mid + 20;
        }
        if (maxCy - minCy > 40)
        {
            int mid = (minCy + maxCy) / 2;
            minCy = mid - 20;
            maxCy = mid + 20;
        }

        bool fullMotion = snap.FullMotion;
        Point trail = fullMotion ? snap.TrailOffset : Point.Zero;
        double baseTilt = fullMotion ? snap.TiltRadians : 0.0;
        double velLen = InfiniteMoodboardPhysics.Hypot(snap.Velocity.X, snap.Velocity.Y);
        double speedScale = fullMotion ? 1.0 - Math.Min(0.025, velLen * 0.00001) : 1.0;

        bool hideHome = snap.FliesOnExpansion && snap.ShownExpandedItem is not null && snap.ExpansionProgress > 0.001;
        var tokens = snap.Tokens;
        bool isDark = tokens.IsDark;
        Color tileBorderColor = Oklch.WithAlpha(tokens.Border, isDark ? 0.60 : 0.78);
        float radius = (float)(TileCornerRadius * Math.Clamp(zoom, 0.75, 1.18));
        Rect cullBounds = bounds.Inflate(44f);

        // Render non-hovered tiles first, then hovered tile on top so hover lift never clips under a neighbor.
        MoodboardPaintedTile? deferredHovered = null;

        for (int cy = minCy; cy <= maxCy; cy++)
        {
            for (int cx = minCx; cx <= maxCx; cx++)
            {
                int visibleIndex = InfiniteMoodboardTiling.ItemIndexForCell(cx, cy, count, snap.RowStride);
                var item = snap.VisibleItems[visibleIndex];
                double ratio = snap.ResolveAspectRatio(item, visibleIndex);
                var geom = InfiniteMoodboardTiling.ComputeCell(cx, cy, count, snap.RowStride, cellW, cellH, gap, ratio);

                double parallaxX = (geom.Depth - 1.0) * trail.X;
                double parallaxY = (geom.Depth - 1.0) * trail.Y;
                float screenX = (float)(geom.WorldRect.X * zoom + snap.PanOffset.X + parallaxX) + bounds.X;
                float screenY = (float)(geom.WorldRect.Y * zoom + snap.PanOffset.Y + parallaxY) + bounds.Y;
                float w = (float)(geom.WorldRect.Width * zoom);
                float h = (float)(geom.WorldRect.Height * zoom);
                var screenRect = new Rect(screenX, screenY, w, h);

                if (screenRect.Right < cullBounds.Left || screenRect.Left > cullBounds.Right ||
                    screenRect.Bottom < cullBounds.Top || screenRect.Top > cullBounds.Bottom)
                {
                    continue;
                }

                var painted = new MoodboardPaintedTile(geom, item, screenRect);
                paintedTilesOut.Add(painted);

                if (hideHome && snap.ExpandedCell.HasValue && geom.Cell == snap.ExpandedCell.Value)
                {
                    continue;
                }

                bool isHovered = !snap.IsDraggingBoard
                                 && !snap.IsSelectedOpen
                                 && item.IsEnabled
                                 && snap.HoveredCell.HasValue
                                 && geom.Cell == snap.HoveredCell.Value;
                if (isHovered)
                {
                    deferredHovered = painted;
                    continue;
                }

                DrawSingleTile(
                    dc,
                    in painted,
                    radius,
                    tileBorderColor,
                    speedScale,
                    baseTilt,
                    isHovered: false,
                    isFocused: snap.ShowFocusRing && snap.FocusedCell.HasValue && geom.Cell == snap.FocusedCell.Value && !snap.IsSelectedOpen,
                    fullMotion,
                    tokens);
            }
        }

        if (deferredHovered is { } hoveredTile)
        {
            DrawSingleTile(
                dc,
                in hoveredTile,
                radius,
                tileBorderColor,
                speedScale,
                baseTilt,
                isHovered: true,
                isFocused: snap.ShowFocusRing && snap.FocusedCell.HasValue && hoveredTile.Geometry.Cell == snap.FocusedCell.Value && !snap.IsSelectedOpen,
                fullMotion,
                tokens);
        }
    }

    private static void DrawSingleTile(
        DrawingContext dc,
        in MoodboardPaintedTile tile,
        float radius,
        Color tileBorderColor,
        double speedScale,
        double baseTilt,
        bool isHovered,
        bool isFocused,
        bool fullMotion,
        ArcDesignTokens tokens)
    {
        var rect = tile.ScreenRect;
        var geom = tile.Geometry;
        var item = tile.Item;

        double hoverScale = fullMotion && isHovered ? 1.022 : 1.0;
        double scale = speedScale * hoverScale;
        double tilt = baseTilt * (0.65 + 0.55 * geom.Depth);
        bool hasTransform = Math.Abs(scale - 1.0) >= 0.0005 || Math.Abs(tilt) >= 0.0003;
        bool disabled = !item.IsEnabled;

        dc.Save();
        if (hasTransform)
        {
            float cx = rect.X + rect.Width * 0.5f;
            float cy = rect.Y + rect.Height * 0.5f;
            var m = Matrix3x2.CreateTranslation(-cx, -cy)
                  * Matrix3x2.CreateScale((float)scale, (float)scale)
                  * Matrix3x2.CreateRotation((float)tilt)
                  * Matrix3x2.CreateTranslation(cx, cy);
            dc.Transform(in m);
        }

        bool pushedDisabled = disabled;
        if (pushedDisabled)
        {
            dc.PushLayer(new LayerOptions(0.45f, BlendMode.SrcOver, rect.Inflate(24f)));
        }

        var shape = new RoundRect(rect, radius);
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(shape, isHovered ? s_raisedDark1 : s_restingDark1);
            dc.DrawBoxShadow(shape, isHovered ? s_raisedDark2 : s_restingDark2);
        }
        else
        {
            dc.DrawBoxShadow(shape, isHovered ? s_raisedLight1 : s_restingLight1);
            dc.DrawBoxShadow(shape, isHovered ? s_raisedLight2 : s_restingLight2);
        }

        dc.FillRoundRect(shape, tokens.SurfaceMuted);

        dc.Save();
        dc.ClipRoundRect(shape);
        InfiniteMoodboardArtwork.Paint(dc, rect, item, geom.VisibleIndex, tokens);
        dc.Restore();

        // Hairline card rim matching TKCode.Arc EdgeThickness + TileBorderColor.
        var borderShape = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        dc.StrokeRoundRect(borderShape, tileBorderColor, s_hairlineStroke);

        if (pushedDisabled)
        {
            dc.PopLayer();
        }

        if (isFocused)
        {
            var focusRect = rect.Inflate(3f);
            dc.StrokeRoundRect(new RoundRect(focusRect, radius + 3f), tokens.FocusRing, s_focusStroke);
        }

        dc.Restore();
    }

    private static void PaintEdgeFade(DrawingContext dc, Rect bounds, Color mat, bool isDark)
    {
        float fadeAlpha = isDark ? 0.22f : 0.14f;
        float depth = MathF.Min(22f, MathF.Min(bounds.Width, bounds.Height) * 0.08f);
        if (depth < 4f)
        {
            return;
        }
        Color edge = ArcSpecialParts.WithAlpha(mat, fadeAlpha);
        Color clear = ArcSpecialParts.WithAlpha(mat, 0f);

        dc.FillRect(
            new Rect(bounds.X, bounds.Y, bounds.Width, depth),
            new Paint(new LinearGradientBrush(
                new Point(bounds.X, bounds.Y),
                new Point(bounds.X, bounds.Y + depth),
                [new GradientStop(0f, edge), new GradientStop(1f, clear)])));

        dc.FillRect(
            new Rect(bounds.X, bounds.Bottom - depth, bounds.Width, depth),
            new Paint(new LinearGradientBrush(
                new Point(bounds.X, bounds.Bottom),
                new Point(bounds.X, bounds.Bottom - depth),
                [new GradientStop(0f, edge), new GradientStop(1f, clear)])));

        dc.FillRect(
            new Rect(bounds.X, bounds.Y, depth, bounds.Height),
            new Paint(new LinearGradientBrush(
                new Point(bounds.X, bounds.Y),
                new Point(bounds.X + depth, bounds.Y),
                [new GradientStop(0f, edge), new GradientStop(1f, clear)])));

        dc.FillRect(
            new Rect(bounds.Right - depth, bounds.Y, depth, bounds.Height),
            new Paint(new LinearGradientBrush(
                new Point(bounds.Right, bounds.Y),
                new Point(bounds.Right - depth, bounds.Y),
                [new GradientStop(0f, edge), new GradientStop(1f, clear)])));
    }

    private static float ModF(float value, float modulus)
    {
        float r = value % modulus;
        return r < 0f ? r + modulus : r;
    }

    private static BoxShadow ScaleShadow(in BoxShadow s, float alpha)
        => alpha >= 0.999f
            ? s
            : new BoxShadow(s.OffsetX, s.OffsetY, s.Blur, s.Spread, ArcSpecialParts.WithAlpha(s.Color, s.Color.A * alpha), s.Inset);

    private static Filter GetBlurFilter(float blurPx)
    {
        int key = Math.Clamp((int)MathF.Round(blurPx * 10f), 1, 200);
        return s_blurCache.GetOrAdd(key, static k => new Filter(FilterOperation.Blur(k / 10f)));
    }
}
