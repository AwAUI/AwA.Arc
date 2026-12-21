using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="AwAUI.UI.DrawingSurface"/> renderer for <see cref="PageViewer"/> (1:1 port of
/// <c>TKCode.Arc/Media/PageViewer/PageViewerPresenter.cs</c>).
/// <para>
/// Draws ONLY the visible pages queried in O(log n) from <see cref="PageLayoutEngine"/>: neutral canvas backdrop,
/// multi-layer realistic elevation shadows, crisp <c>#FFFFFF</c> white paper sheets, rotation-aware base + detail
/// bitmaps from <see cref="PageRenderScheduler"/>, still 270° loading placeholder rings (zero idle timers),
/// and <see cref="PageLayer"/> overlays clipped to each page.
/// </para>
/// </summary>
internal sealed class PageViewerPresenter
{
    private static readonly Stroke s_paperBorderStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter);
    private static readonly Stroke s_placeholderStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusRingStroke = new(2f, StrokeCap.Butt, StrokeJoin.Miter);

    private readonly PathBuilder _placeholderBuilder = new();
    private VectorPath? _placeholderArc;

    /// <summary>Number of visible pages painted during the last frame (for virtualization verification).</summary>
    public int LastPaintedPageCount { get; private set; }

    /// <summary>First visible page index painted during the last frame.</summary>
    public int LastFirstVisiblePage { get; private set; }

    /// <summary>Last visible page index painted during the last frame (-1 when empty).</summary>
    public int LastLastVisiblePage { get; private set; } = -1;

    /// <summary>Paints the viewport surface directly into <paramref name="dc"/>.</summary>
    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        float scale,
        PageLayoutEngine layout,
        PageRenderScheduler scheduler,
        IReadOnlyList<PageViewerPage>? rawPages,
        IReadOnlyList<PageLayer> layers,
        double offsetX,
        double offsetY,
        int rotationDegrees,
        bool isFocused,
        in PageViewerTokens.Palette palette,
        TextEngine? textEngine = null)
    {
        float safeScale = scale > 0.1f ? scale : 1f;
        var viewportSize = contentBox.Size;

        dc.Save();
        dc.ClipRect(contentBox);

        // 1. Neutral canvas backdrop
        dc.FillRect(contentBox, palette.CanvasBackdrop);

        // 2. Visible page range in O(log n)
        var (first, last) = layout.GetVisibleRange(offsetY, offsetY + viewportSize.Height, viewportSize.Height);
        LastFirstVisiblePage = first;
        LastLastVisiblePage = last;

        if (last >= first && layout.PageCount > 0)
        {
            int painted = 0;
            for (int page = first; page <= last; page++)
            {
                var contentRect = layout.GetPageRect(page, viewportSize);
                var screenRect = new Rect(
                    contentBox.X + (float)(contentRect.X - offsetX),
                    contentBox.Y + (float)(contentRect.Y - offsetY),
                    contentRect.Width,
                    contentRect.Height);

                var snapped = Snap(screenRect, safeScale);

                // Realistic multi-layer paper elevation shadow (ambient + key)
                DrawPaperShadow(dc, snapped, in palette);

                // Crisp white paper sheet (always #FFFFFF in both Light and Dark themes)
                var paperRr = new RoundRect(snapped, 4f);
                dc.FillRoundRect(paperRr, palette.PaperFill);

                // Clipped page content (bitmap + detail + placeholder + layers)
                dc.Save();
                dc.ClipRoundRect(paperRr);

                scheduler.GetBitmaps(page, out var baseEntry, out var detail, out var thumbEntry);
                Bitmap? directBmp = null;
                bool hasCustomNode = false;
                bool hasTitleFallback = false;

                if (rawPages is not null && (uint)page < (uint)rawPages.Count)
                {
                    var rawPage = rawPages[page];
                    if (rawPage.Image is { IsDisposed: false } img)
                    {
                        directBmp = img;
                    }
                    hasCustomNode = rawPage.Content is not null;
                    hasTitleFallback = rawPage.Title is not null;
                }

                if (baseEntry is not null || detail is not null || directBmp is not null || thumbEntry is not null)
                {
                    DrawPageBitmaps(dc, snapped, baseEntry, detail, directBmp, thumbEntry, rotationDegrees);
                }
                else if (!hasCustomNode && !hasTitleFallback)
                {
                    // Still 270° placeholder ring (TKCode.Arc spec: zero idle timers)
                    DrawPlaceholder(dc, snapped, palette.PlaceholderInk);
                }
                else if (!hasCustomNode && hasTitleFallback)
                {
                    // Subtle typographic paper header rule (accessible text rendered in virtualized overlay)
                    float pad = MathF.Min(24f, snapped.Width * 0.08f);
                    float ruleY = snapped.Y + MathF.Min(48f, snapped.Height * 0.16f);
                    if (snapped.Width > pad * 2f + 16f && snapped.Height > 72f)
                    {
                        dc.FillRect(new Rect(snapped.X + pad, ruleY, snapped.Width - pad * 2f, 1f), palette.PaperRule);
                    }
                }

                // PageLayer overlays in list order, clipped to page
                if (layers.Count > 0)
                {
                    var layerCtx = new PageLayerContext(page, snapped, layout.Zoom, rotationDegrees);
                    for (int i = 0; i < layers.Count; i++)
                    {
                        var layer = layers[i];
                        layer.CurrentTextEngine = textEngine;
                        try
                        {
                            layer.Render(dc, in layerCtx);
                        }
                        finally
                        {
                            layer.CurrentTextEngine = null;
                        }
                    }
                }

                dc.Restore();

                // Crisp 1px hairline border around white paper sheet
                dc.StrokeRoundRect(paperRr, palette.PaperBorder, s_paperBorderStroke);
                painted++;
            }
            LastPaintedPageCount = painted;
        }
        else
        {
            LastPaintedPageCount = 0;
        }

        // 3. Inset keyboard focus ring (TKCode.Arc: FocusRingMargin = 2px inside clipped viewport)
        if (isFocused)
        {
            var focusRect = new Rect(
                contentBox.X + 2f,
                contentBox.Y + 2f,
                MathF.Max(0f, contentBox.Width - 4f),
                MathF.Max(0f, contentBox.Height - 4f));
            dc.StrokeRect(focusRect, palette.FocusRing, s_focusRingStroke);
        }

        dc.Restore();
    }

    private static void DrawPaperShadow(DrawingContext dc, Rect rect, in PageViewerTokens.Palette palette)
    {
        // Ambient soft halo
        var ambientRect = new Rect(rect.X - 2f, rect.Y + 1f, rect.Width + 4f, rect.Height + 4f);
        dc.FillRoundRect(new RoundRect(ambientRect, 6f), palette.PaperShadowAmbient);

        // Key directional drop shadow
        var keyRect = new Rect(rect.X - 1f, rect.Y + 3f, rect.Width + 2f, rect.Height + 3f);
        dc.FillRoundRect(new RoundRect(keyRect, 5f), palette.PaperShadowKey);
    }

    private static void DrawPageBitmaps(
        DrawingContext dc,
        Rect pageRect,
        PageBitmapEntry? baseEntry,
        PageBitmapEntry? detail,
        Bitmap? directBmp,
        PageBitmapEntry? thumbEntry,
        int rotationDegrees)
    {
        int rot = PageRotationHelper.Normalize(rotationDegrees);
        bool rotated = rot != 0;

        Rect drawDest = pageRect;
        if (rotated)
        {
            dc.Save();
            float cx = pageRect.X + pageRect.Width * 0.5f;
            float cy = pageRect.Y + pageRect.Height * 0.5f;
            float radians = rot * (MathF.PI / 180f);
            var mat = Matrix3x2.CreateRotation(radians, new Vector2(cx, cy));
            dc.Transform(in mat);

            if (PageRotationHelper.IsQuarterTurn(rot))
            {
                // Draw into unrotated box centered at (cx, cy) so after 90°/270° rotation it fills pageRect exactly
                float unrotW = pageRect.Height;
                float unrotH = pageRect.Width;
                drawDest = new Rect(cx - unrotW * 0.5f, cy - unrotH * 0.5f, unrotW, unrotH);
            }
        }

        if (baseEntry is not null && !baseEntry.Bitmap.IsDisposed)
        {
            DrawWhole(dc, baseEntry.Bitmap, drawDest);
        }
        else if (directBmp is not null && !directBmp.IsDisposed)
        {
            DrawWhole(dc, directBmp, drawDest);
        }
        else if (thumbEntry is not null && !thumbEntry.Bitmap.IsDisposed)
        {
            DrawWhole(dc, thumbEntry.Bitmap, drawDest);
        }

        if (detail is { Region: { } region } && !detail.Bitmap.IsDisposed)
        {
            DrawDetail(dc, detail, region, drawDest);
        }

        if (rotated)
        {
            dc.Restore();
        }
    }

    private static void DrawWhole(DrawingContext dc, Bitmap bitmap, Rect destination)
    {
        var src = new Rect(0f, 0f, bitmap.Width, bitmap.Height);
        dc.DrawImage(bitmap, src, destination, ImageSampling.Linear);
    }

    private static void DrawDetail(DrawingContext dc, PageBitmapEntry detail, PagePixelRect region, Rect page)
    {
        var target = detail.TargetSize;
        if (target.Width <= 0 || target.Height <= 0)
        {
            return;
        }
        float kx = page.Width / target.Width;
        float ky = page.Height / target.Height;
        var destination = new Rect(
            page.X + region.X * kx,
            page.Y + region.Y * ky,
            region.Width * kx,
            region.Height * ky);
        DrawWhole(dc, detail.Bitmap, destination);
    }

    private void DrawPlaceholder(DrawingContext dc, Rect page, Color ink)
    {
        if (_placeholderArc is null)
        {
            float r = (float)PageViewerTokens.PlaceholderRadius;
            _placeholderBuilder.Clear();
            // 270° clockwise arc from 12 o'clock (matches TKCode.Arc CreatePlaceholderArc)
            _placeholderBuilder.AddArc(new Point(0f, 0f), r, r, -MathF.PI * 0.5f, MathF.PI * 1.5f);
            _placeholderArc = _placeholderBuilder.ToPath();
        }

        float cx = page.X + page.Width * 0.5f;
        float cy = page.Y + page.Height * 0.5f;
        dc.Save();
        dc.Translate(cx, cy);
        dc.StrokePath(_placeholderArc, ink, s_placeholderStroke);
        dc.Restore();
    }

    private static Rect Snap(Rect rect, float scale)
    {
        float left = MathF.Round(rect.X * scale) / scale;
        float top = MathF.Round(rect.Y * scale) / scale;
        float right = MathF.Round(rect.Right * scale) / scale;
        float bottom = MathF.Round(rect.Bottom * scale) / scale;
        return new Rect(left, top, MathF.Max(1f, right - left), MathF.Max(1f, bottom - top));
    }
}
