using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Pro;

/// <summary>
/// Retained <see cref="DrawingSurface"/> vector &amp; text painters for <see cref="AvatarUpload"/>:
/// circular avatar display stage (photo/preset, initials/person fallback, hover camera scrim,
/// 90% upload inset, crisp radial progress ring, expanding settle pulse) and the 256 px interactive
/// cropper stage (even-odd circular vignette mask, drag rule-of-thirds grid, focus ring).
/// Caches <see cref="TextLayout"/> instances to guarantee zero per-frame allocations in steady state.
/// </summary>
internal sealed class AvatarUploadPainter
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly float[] s_dashedPattern = [3.5f, 3.5f];
    private static readonly Stroke s_dashedStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round, dashes: s_dashedPattern);
    private static readonly Stroke s_solidEdgeStroke = new(1f);
    private static readonly Stroke s_cropRingStroke = new(2f);
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_pulseStroke = new(2f);

    // Cached initials TextLayout (invalidated only when text/size/color/engine changes)
    private TextLayout? _initialsLayout;
    private TextEngine? _initialsEngine;
    private string? _initialsText;
    private float _initialsSize;
    private uint _initialsColorArgb;

    // Cached upload progress status TextLayout (zero-rebuild live "Uploading 42%" label)
    private TextLayout? _statusLayout;
    private TextEngine? _statusEngine;
    private string? _statusText;
    private uint _statusColorArgb;

    // Cached even-odd scrim mask path for the cropper stage
    private VectorPath? _scrimMaskPath;
    private float _scrimMaskW;
    private float _scrimMaskH;
    private float _scrimMaskInset;

    /// <summary>Paints the circular avatar display stage, progress ring, hover camera scrim, and settle pulse.</summary>
    public void PaintStage(
        DrawingSurfacePaintContext ctx,
        AvatarUploadPalette palette,
        AvatarUploadState state,
        bool hasPhoto,
        bool isDragOver,
        Bitmap? sourceBitmap,
        Rect committedSourceRect,
        AvatarUploadPreset preset,
        double committedZoom,
        double committedOffsetX,
        double committedOffsetY,
        string initials,
        AvatarUploadAnimator anim)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        float d = MathF.Min(rect.Width, rect.Height);
        if (d <= 1f)
        {
            return;
        }

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float r = d * 0.5f;

        bool uploading = state == AvatarUploadState.Uploading;
        bool failed = state == AvatarUploadState.Failed;
        double progress = anim.VisualProgress;
        double pulse = anim.SettlePulse;
        float photoR = r * (float)anim.InsetScale;

        // 1. Expanding settle pulse ring on upload success (+16% radius fading out)
        if (pulse > 0.005 && pulse < 0.995)
        {
            float p = (float)pulse;
            // Ease-out expansion curve
            float eased = 1f - (1f - p) * (1f - p);
            float pulseR = r * (1.0f + 0.16f * eased);
            float alpha = (1f - p) * 0.72f;
            if (alpha > 0.005f)
            {
                var pulseRect = new Rect(cx - pulseR, cy - pulseR, pulseR * 2f, pulseR * 2f);
                dc.StrokeRoundRect(
                    new RoundRect(pulseRect, pulseR),
                    AvatarUploadTokens.WithAlpha(palette.Accent, alpha),
                    s_pulseStroke);
            }
        }

        // 2. Crisp 2px radial progress ring outside circle during uploading or failure
        if (uploading || failed || progress > 0.005)
        {
            float ringR = r + 3.5f;
            float strokeW = (float)AvatarUploadTokens.RingThickness;
            var ringStroke = new Stroke(strokeW, StrokeCap.Round, StrokeJoin.Round);
            var ringRect = new Rect(cx - ringR, cy - ringR, ringR * 2f, ringR * 2f);
            dc.StrokeRoundRect(new RoundRect(ringRect, ringR), palette.BorderSubtle, ringStroke);

            float clampedProgress = Math.Clamp((float)progress, 0f, 1f);
            if (clampedProgress > 0.002f)
            {
                Color arcColor = failed ? palette.Danger : palette.Accent;
                if (clampedProgress >= 0.999f)
                {
                    dc.StrokeRoundRect(new RoundRect(ringRect, ringR), arcColor, ringStroke);
                }
                else
                {
                    var arc = new PathBuilder();
                    arc.AddArc(new Point(cx, cy), ringR, ringR, -MathF.PI * 0.5f, clampedProgress * MathF.PI * 2f);
                    dc.StrokePath(arc.ToPath(), arcColor, ringStroke);
                }
            }
        }

        // 3. Avatar disc content (photo/preset vs empty initials/person glyph)
        var photoBounds = new Rect(cx - photoR, cy - photoR, photoR * 2f, photoR * 2f);
        var photoRound = new RoundRect(photoBounds, photoR);

        if (hasPhoto)
        {
            dc.Save();
            dc.ClipRoundRect(photoRound);

            if (sourceBitmap is not null && !sourceBitmap.IsDisposed && sourceBitmap.Width > 0 && sourceBitmap.Height > 0)
            {
                Rect src = committedSourceRect.Width > 0.5f && committedSourceRect.Height > 0.5f
                    ? committedSourceRect
                    : ComputeCenterSquare(sourceBitmap.Width, sourceBitmap.Height);
                dc.DrawImage(sourceBitmap, src, photoBounds, ImageSampling.Linear);
            }
            else
            {
                // Map cropper offset (216px aperture) cleanly into display circle (2 * photoR)
                float ratio = (photoR * 2f) / (float)(AvatarUploadTokens.CropSize - 2.0 * AvatarUploadTokens.CropInset);
                PaintPresetPortrait(
                    dc,
                    cx,
                    cy,
                    photoR,
                    preset,
                    (float)committedZoom,
                    (float)committedOffsetX * ratio,
                    (float)committedOffsetY * ratio);
            }

            dc.Restore();
        }
        else
        {
            Color fill = isDragOver ? palette.AccentSubtle : palette.SurfaceMuted;
            dc.FillCircle(new Point(cx, cy), photoR, fill);

            if (!string.IsNullOrEmpty(initials))
            {
                PaintInitials(ctx, cx, cy, photoR * 2f * 0.36f, initials, isDragOver ? palette.Accent : palette.TextSecondary);
            }
            else
            {
                PaintUserGlyph(dc, cx, cy, photoR * 2f * 0.42f, isDragOver ? palette.Accent : palette.TextMuted);
            }
        }

        // 4. Hover camera scrim (when photo hovered) or upload/failure veil (without camera glyph)
        float scrimAmount = (uploading || failed)
            ? 0.40f
            : (hasPhoto ? (float)anim.HoverScrim : 0f);
        if (scrimAmount > 0.005f)
        {
            Color scrimColor = AvatarUploadTokens.WithAlpha(palette.Scrim, palette.Scrim.A * scrimAmount);
            dc.FillCircle(new Point(cx, cy), photoR, scrimColor);

            if (!uploading && !failed)
            {
                float glyphSize = MathF.Min(24f, photoR * 2f * 0.30f);
                Color camColor = AvatarUploadTokens.WithAlpha(palette.ControlThumb, scrimAmount);
                PaintCameraGlyph(dc, cx, cy, glyphSize, camColor);
            }
        }

        // 5. Circular border edge (dashed when empty or dragging over, solid when photo present, danger on failure)
        bool isDashed = !hasPhoto || isDragOver;
        Color edgeColor = isDragOver
            ? palette.Accent
            : failed
                ? palette.Danger
                : (!hasPhoto ? palette.BorderStrong : palette.BorderSubtle);

        float edgeInset = isDashed ? 0.75f : 0.5f;
        float edgeR = MathF.Max(1f, photoR - edgeInset);
        var edgeRect = new Rect(cx - edgeR, cy - edgeR, edgeR * 2f, edgeR * 2f);
        dc.StrokeRoundRect(new RoundRect(edgeRect, edgeR), edgeColor, isDashed ? s_dashedStroke : s_solidEdgeStroke);
    }

    /// <summary>
    /// Paints the 256 px interactive circular crop stage: source photo or vector preset with live zoom,
    /// pan + rubber-band stretch, subtle rule-of-thirds grid while dragging, even-odd circular dark vignette mask,
    /// crisp 2 px aperture ring, and keyboard focus ring.
    /// </summary>
    public void PaintCropper(
        DrawingSurfacePaintContext ctx,
        AvatarUploadPalette palette,
        AvatarCropViewport viewport,
        Bitmap? workingBitmap,
        AvatarUploadPreset preset,
        AvatarUploadAnimator anim,
        bool isFocused)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f)
        {
            return;
        }

        float w = rect.Width;
        float h = rect.Height;
        float cx = rect.X + w * 0.5f;
        float cy = rect.Y + h * 0.5f;
        float inset = (float)viewport.Inset;
        float circleD = MathF.Max(1f, MathF.Min(w, h) - 2f * inset);
        float circleR = circleD * 0.5f;
        float frameRadius = MathF.Min(palette.CropFrameRadius, MathF.Min(w, h) * 0.25f);
        var frameRound = new RoundRect(rect, frameRadius);

        dc.Save();
        dc.ClipRoundRect(frameRound);

        // Background
        dc.FillRect(rect, palette.SurfaceMuted);

        // Source photo or curated vector portrait
        if (workingBitmap is not null && !workingBitmap.IsDisposed && workingBitmap.Width > 0 && workingBitmap.Height > 0)
        {
            Rect dest = viewport.ComputeImageDestRect();
            dest = new Rect(rect.X + dest.X, rect.Y + dest.Y, dest.Width, dest.Height);
            dc.DrawImage(
                workingBitmap,
                new Rect(0, 0, workingBitmap.Width, workingBitmap.Height),
                dest,
                ImageSampling.Linear);
        }
        else
        {
            float panX = (float)(viewport.OffsetX + viewport.StretchX);
            float panY = (float)(viewport.OffsetY + viewport.StretchY);
            PaintPresetPortrait(
                dc,
                cx,
                cy,
                circleR,
                preset,
                (float)viewport.RelativeZoom,
                panX,
                panY,
                fillFullStage: rect);
        }

        // Subtle rule-of-thirds grid clipped to the circular aperture while dragging
        float gridAlpha = (float)anim.DragGridAlpha;
        if (gridAlpha > 0.005f)
        {
            dc.Save();
            var circleRect = new Rect(cx - circleR, cy - circleR, circleD, circleD);
            dc.ClipRoundRect(new RoundRect(circleRect, circleR));

            Color lineColor = AvatarUploadTokens.WithAlpha(palette.GridLine, palette.GridLine.A * gridAlpha);
            float x1 = cx - circleR + circleD / 3f;
            float x2 = cx - circleR + circleD * (2f / 3f);
            float y1 = cy - circleR + circleD / 3f;
            float y2 = cy - circleR + circleD * (2f / 3f);

            dc.DrawLine(new Point(x1, cy - circleR), new Point(x1, cy + circleR), lineColor, s_gridStroke);
            dc.DrawLine(new Point(x2, cy - circleR), new Point(x2, cy + circleR), lineColor, s_gridStroke);
            dc.DrawLine(new Point(cx - circleR, y1), new Point(cx + circleR, y1), lineColor, s_gridStroke);
            dc.DrawLine(new Point(cx - circleR, y2), new Point(cx + circleR, y2), lineColor, s_gridStroke);
            dc.Restore();
        }

        // Dark circular vignette mask using exact FillRule.EvenOdd (brightens slightly while dragging so overflow is legible)
        float scrimOpacity = palette.Scrim.A * (1.0f - 0.28f * gridAlpha);
        Color vignetteColor = AvatarUploadTokens.WithAlpha(palette.Scrim, Math.Clamp(scrimOpacity, 0.22f, 0.72f));
        var mask = GetOrBuildScrimMask(w, h, inset);
        if (rect.X != 0f || rect.Y != 0f)
        {
            dc.Save();
            dc.Translate(rect.X, rect.Y);
            dc.FillPath(mask, vignetteColor);
            dc.Restore();
        }
        else
        {
            dc.FillPath(mask, vignetteColor);
        }

        // Crisp 2px circular aperture outline
        var apertureRect = new Rect(cx - circleR, cy - circleR, circleD, circleD);
        dc.StrokeRoundRect(
            new RoundRect(apertureRect, circleR),
            AvatarUploadTokens.WithAlpha(palette.ControlThumb, 0.94f),
            s_cropRingStroke);

        // Keyboard focus ring (circleR + 4px)
        if (isFocused)
        {
            float focusR = circleR + 4f;
            var focusRect = new Rect(cx - focusR, cy - focusR, focusR * 2f, focusR * 2f);
            dc.StrokeRoundRect(new RoundRect(focusRect, focusR), palette.FocusRing, s_focusRingStroke);
        }

        dc.Restore();
    }

    /// <summary>Paints live upload status text ("Uploading 42%") directly on a retained surface (0 DOM rebuilds).</summary>
    public void PaintUploadStatusText(DrawingSurfacePaintContext ctx, string text, Color color)
    {
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f || string.IsNullOrEmpty(text))
        {
            return;
        }

        uint argb = ColorToArgb(color);
        if (_statusLayout is null ||
            !ReferenceEquals(_statusEngine, ctx.TextEngine) ||
            !string.Equals(_statusText, text, StringComparison.Ordinal) ||
            _statusColorArgb != argb)
        {
            var style = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = color,
            };
            _statusLayout = ctx.TextEngine.CreateLayout(
                text,
                new ParagraphStyle { TextStyle = style, MaxLines = 1 },
                float.PositiveInfinity);
            _statusText = text;
            _statusColorArgb = argb;
            _statusEngine = ctx.TextEngine;
        }

        float ty = rect.Y + (rect.Height - _statusLayout.Height) * 0.5f;
        _statusLayout.Paint(ctx.DrawingContext, new Point(rect.X, ty));
    }

    private VectorPath GetOrBuildScrimMask(float w, float h, float inset)
    {
        if (_scrimMaskPath is not null &&
            MathF.Abs(_scrimMaskW - w) < 0.05f &&
            MathF.Abs(_scrimMaskH - h) < 0.05f &&
            MathF.Abs(_scrimMaskInset - inset) < 0.05f)
        {
            return _scrimMaskPath;
        }

        _scrimMaskW = w;
        _scrimMaskH = h;
        _scrimMaskInset = inset;

        float d = MathF.Max(0f, MathF.Min(w, h) - 2f * inset);
        float r = d * 0.5f;
        var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
        pb.AddRect(new Rect(0, 0, w, h));
        if (r > 0.5f)
        {
            pb.AddCircle(new Point(w * 0.5f, h * 0.5f), r);
        }
        _scrimMaskPath = pb.ToPath();
        return _scrimMaskPath;
    }

    private void PaintInitials(DrawingSurfacePaintContext ctx, float cx, float cy, float fontSize, string text, Color color)
    {
        float roundedSize = MathF.Round(fontSize * 4f) * 0.25f;
        uint argb = ColorToArgb(color);
        if (_initialsLayout is null ||
            !ReferenceEquals(_initialsEngine, ctx.TextEngine) ||
            !string.Equals(_initialsText, text, StringComparison.Ordinal) ||
            MathF.Abs(_initialsSize - roundedSize) > 0.01f ||
            _initialsColorArgb != argb)
        {
            var style = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = MathF.Max(10f, roundedSize),
                FontWeight = FontWeight.SemiBold,
                Color = color,
            };
            _initialsLayout = ctx.TextEngine.CreateLayout(
                text,
                new ParagraphStyle { TextStyle = style, MaxLines = 1 },
                float.PositiveInfinity);
            _initialsText = text;
            _initialsSize = roundedSize;
            _initialsColorArgb = argb;
            _initialsEngine = ctx.TextEngine;
        }

        float tx = cx - _initialsLayout.Width * 0.5f;
        float ty = cy - _initialsLayout.Height * 0.5f;
        _initialsLayout.Paint(ctx.DrawingContext, new Point(tx, ty));
    }

    private static void PaintPresetPortrait(
        DrawingContext dc,
        float cx,
        float cy,
        float radius,
        AvatarUploadPreset preset,
        float zoom,
        float offsetX,
        float offsetY,
        Rect? fillFullStage = null)
    {
        if (fillFullStage.HasValue)
        {
            dc.FillRect(fillFullStage.Value, preset.Bg);
        }
        else
        {
            dc.FillCircle(new Point(cx, cy), radius, preset.Bg);
        }

        float scale = MathF.Max(0.5f, zoom);
        float px = cx + offsetX;
        float py = cy + offsetY;

        // Soft top-left ambient studio glow
        dc.FillCircle(
            new Point(px - radius * 0.36f * scale, py - radius * 0.38f * scale),
            radius * 0.92f * scale,
            AvatarUploadTokens.WithAlpha(preset.Accent, 0.56f));

        // Secondary rim light bottom-right
        dc.FillCircle(
            new Point(px + radius * 0.45f * scale, py + radius * 0.32f * scale),
            radius * 0.65f * scale,
            AvatarUploadTokens.WithAlpha(preset.Highlight, 0.24f));

        // Stylized crisp portrait head & shoulders
        dc.FillCircle(
            new Point(px, py - radius * 0.16f * scale),
            radius * 0.33f * scale,
            new Color(1f, 1f, 1f, 0.94f));

        dc.FillCircle(
            new Point(px, py + radius * 0.70f * scale),
            radius * 0.64f * scale,
            new Color(1f, 1f, 1f, 0.88f));
    }

    /// <summary>Draws Lucide User glyph centered at (cx, cy) scaled to <paramref name="size"/>.</summary>
    private static void PaintUserGlyph(DrawingContext dc, float cx, float cy, float size, Color color)
    {
        if (size <= 2f || color.A <= 0.005f) return;
        float s = size / 24f;
        float ox = cx - size * 0.5f;
        float oy = cy - size * 0.5f;
        var stroke = new Stroke(MathF.Max(1.4f, 1.75f * s), StrokeCap.Round, StrokeJoin.Round);

        var pb = new PathBuilder();
        pb.AddCircle(new Point(ox + 12f * s, oy + 7f * s), 4f * s);
        // Shoulders: M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2
        pb.MoveTo(ox + 5f * s, oy + 21f * s);
        pb.LineTo(ox + 5f * s, oy + 19f * s);
        pb.QuadTo(new Point(ox + 5f * s, oy + 15f * s), new Point(ox + 9f * s, oy + 15f * s));
        pb.LineTo(ox + 15f * s, oy + 15f * s);
        pb.QuadTo(new Point(ox + 19f * s, oy + 15f * s), new Point(ox + 19f * s, oy + 19f * s));
        pb.LineTo(ox + 19f * s, oy + 21f * s);
        dc.StrokePath(pb.ToPath(), color, stroke);
    }

    /// <summary>Draws Lucide Camera glyph centered at (cx, cy) scaled to <paramref name="size"/>.</summary>
    private static void PaintCameraGlyph(DrawingContext dc, float cx, float cy, float size, Color color)
    {
        if (size <= 2f || color.A <= 0.005f) return;
        float s = size / 24f;
        float ox = cx - size * 0.5f;
        float oy = cy - size * 0.5f;
        var stroke = new Stroke(MathF.Max(1.4f, 1.75f * s), StrokeCap.Round, StrokeJoin.Round);

        var pb = new PathBuilder();
        // Camera body silhouette with raised viewfinder hump
        pb.MoveTo(ox + 2f * s, oy + 9f * s);
        pb.QuadTo(new Point(ox + 2f * s, oy + 7f * s), new Point(ox + 4f * s, oy + 7f * s));
        pb.LineTo(ox + 6.8f * s, oy + 7f * s);
        pb.LineTo(ox + 8.6f * s, oy + 4.3f * s);
        pb.QuadTo(new Point(ox + 9.2f * s, oy + 4f * s), new Point(ox + 10.2f * s, oy + 4f * s));
        pb.LineTo(ox + 13.8f * s, oy + 4f * s);
        pb.QuadTo(new Point(ox + 14.8f * s, oy + 4f * s), new Point(ox + 15.4f * s, oy + 4.3f * s));
        pb.LineTo(ox + 17.2f * s, oy + 7f * s);
        pb.LineTo(ox + 20f * s, oy + 7f * s);
        pb.QuadTo(new Point(ox + 22f * s, oy + 7f * s), new Point(ox + 22f * s, oy + 9f * s));
        pb.LineTo(ox + 22f * s, oy + 18f * s);
        pb.QuadTo(new Point(ox + 22f * s, oy + 20f * s), new Point(ox + 20f * s, oy + 20f * s));
        pb.LineTo(ox + 4f * s, oy + 20f * s);
        pb.QuadTo(new Point(ox + 2f * s, oy + 20f * s), new Point(ox + 2f * s, oy + 18f * s));
        pb.Close();
        // Lens circle
        pb.AddCircle(new Point(ox + 12f * s, oy + 13f * s), 3.1f * s);
        dc.StrokePath(pb.ToPath(), color, stroke);
    }

    private static Rect ComputeCenterSquare(int width, int height)
    {
        int side = Math.Min(width, height);
        int x = (width - side) / 2;
        int y = (height - side) / 2;
        return new Rect(x, y, side, side);
    }

    private static uint ColorToArgb(Color c)
    {
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
