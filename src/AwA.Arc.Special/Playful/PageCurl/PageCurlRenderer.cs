using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Snapshot of a single frame's computed curl state passed to <see cref="PageCurlRenderer"/>.
/// </summary>
internal readonly struct PageCurlFrameState
{
    public double PageWidth { get; init; }
    public double PageHeight { get; init; }
    public double BookX { get; init; }
    public double LeftOccupancy { get; init; }
    public double RightOccupancy { get; init; }
    public bool HaveCurl { get; init; }
    public int CurlDir { get; init; }
    public PageCurlFold Fold { get; init; }
    public double Progress { get; init; }
    public bool IsRestMode { get; init; }
    public int ChevronDir { get; init; }
    public double ChevronOpacity { get; init; }

    public int StayPage { get; init; }
    public int UnderPage { get; init; }
    public int FrontPage { get; init; }
    public int BackPage { get; init; }
}

/// <summary>
/// High-craft AwAUI <see cref="DrawingContext"/> renderer matching official Arc <c>PageCurlSurface</c> 1:1:
/// raised page shadows, spine binding gutter shading, polygon-clipped front sheet, affine-reflected back flap
/// from live <see cref="Element.CaptureSubtreeSnapshot"/> bitmaps, uncovered-page fold shadow, 7-pass downward
/// cast shadow, cylindrical lit curl specular gradient, and hover navigation chevron.
/// </summary>
internal static class PageCurlRenderer
{
    public const float SideBleed = 48f;
    public const float TopBleed = 92f;
    public const float BottomBleed = 92f;
    public const float PageRadius = 3f;

    private static readonly float[] s_flapCastOffsets = [0.6f, 1.4f, 2.4f, 3.6f, 5.0f, 6.8f, 9.0f];
    private static readonly Stroke s_paperBorderStroke = new(1f);
    private static readonly Stroke s_flapRimStroke = new(0.85f);
    private static readonly Stroke s_chevronStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    /// <summary>
    /// Paints the raised drop shadow under the left and right pages (scaled by occupancy during cover slides).
    /// Drawn in the under-canvas behind both resting DOM pages and curling bitmaps.
    /// </summary>
    public static void PaintBookShadows(
        DrawingContext dc,
        in PageCurlFrameState state,
        ArcDesignTokens tokens)
    {
        if (state.PageWidth <= 1.0 || state.PageHeight <= 1.0)
        {
            return;
        }

        float w = (float)state.PageWidth;
        float h = (float)state.PageHeight;

        dc.Save();
        dc.Translate(SideBleed + (float)state.BookX, TopBleed);

        DrawPageShadow(dc, new Rect(0f, 0f, w, h), state.LeftOccupancy, tokens.IsDark);
        DrawPageShadow(dc, new Rect(w, 0f, w, h), state.RightOccupancy, tokens.IsDark);

        dc.Restore();
    }

    /// <summary>
    /// Paints the foreground curl stack and overlays.
    /// At rest (<see cref="PageCurlFrameState.HaveCurl"/> is false): paints only the spine binding shadows
    /// and the hover navigation chevron over the crisp live DOM pages.
    /// During any curl (peek, tease, drag, settle, arc): paints the complete 4-sheet physical fold stack
    /// (under sheet, stay sheet, fold shadow, clipped front sheet, 7-pass flap cast shadow, affine-transformed
    /// back flap, cylindrical lit curl sheen).
    /// </summary>
    public static void PaintOverlayAndCurl(
        DrawingContext dc,
        in PageCurlFrameState state,
        Func<int, Bitmap?> getPageBitmap,
        ArcDesignTokens tokens)
    {
        if (state.PageWidth <= 1.0 || state.PageHeight <= 1.0)
        {
            return;
        }

        float w = (float)state.PageWidth;
        float h = (float)state.PageHeight;

        dc.Save();
        dc.Translate(SideBleed + (float)state.BookX, TopBleed);

        if (!state.HaveCurl)
        {
            DrawSpineShade(dc, w, h, state.LeftOccupancy, state.RightOccupancy, progress: 0.0, tokens);
            if (state.ChevronDir != 0 && state.ChevronOpacity > 0.01 && state.IsRestMode)
            {
                DrawChevron(dc, w, h, state.ChevronDir, (float)state.ChevronOpacity, tokens);
            }
            dc.Restore();
            return;
        }

        int dir = state.CurlDir;
        var sheetOrigin = new CurlPoint(dir > 0 ? state.PageWidth : 0.0, 0.0);
        var otherOrigin = new CurlPoint(dir > 0 ? 0.0 : state.PageWidth, 0.0);
        var restOrigin = otherOrigin;

        // 1. Under page (uncovered as the front sheet curls away) — ZIndex 0
        if (state.UnderPage > 0)
        {
            DrawFlatSheet(dc, getPageBitmap(state.UnderPage), (float)sheetOrigin.X, 0f, w, h, tokens);
        }

        // 2. Stay page (the opposite flat page of the open spread) — ZIndex 1
        if (state.StayPage > 0)
        {
            DrawFlatSheet(dc, getPageBitmap(state.StayPage), (float)otherOrigin.X, 0f, w, h, tokens);
        }

        // Clip polygons for the turning sheet (in book coordinates)
        Span<CurlPoint> keepPts = stackalloc CurlPoint[PageCurlGeometry.MaxVertices];
        Span<CurlPoint> sheetFlapPts = stackalloc CurlPoint[PageCurlGeometry.MaxVertices];
        Span<CurlPoint> mirrorFlapPts = stackalloc CurlPoint[PageCurlGeometry.MaxVertices];

        int keepCount = 0;
        int sheetFlapCount = 0;
        int mirrorFlapCount = 0;
        VectorPath? sheetFlapPath = null;
        VectorPath? mirrorFlapPath = null;

        if (state.Fold.IsValid)
        {
            keepCount = PageCurlGeometry.ClipToSide(sheetOrigin.X, 0.0, state.PageWidth, state.PageHeight, state.Fold, flap: false, keepPts);
            sheetFlapCount = PageCurlGeometry.ClipToSide(sheetOrigin.X, 0.0, state.PageWidth, state.PageHeight, state.Fold, flap: true, sheetFlapPts);
            if (sheetFlapCount >= 3)
            {
                for (int i = 0; i < sheetFlapCount; i++)
                {
                    mirrorFlapPts[i] = PageCurlGeometry.Reflect(state.Fold, sheetFlapPts[i]);
                }
                mirrorFlapCount = sheetFlapCount;
                sheetFlapPath = BuildPolygonPath(sheetFlapPts, sheetFlapCount);
                mirrorFlapPath = BuildPolygonPath(mirrorFlapPts, mirrorFlapCount);
            }
        }

        // 3. Under FX layer (spine binding shade + shadow cast by fold onto uncovered page) — ZIndex 2
        DrawSpineShade(dc, w, h, state.LeftOccupancy, state.RightOccupancy, state.Progress, tokens);
        if (state.Fold.IsValid && sheetFlapPath is not null && state.UnderPage > 0)
        {
            double reach = state.PageWidth * (0.22 + 0.25 * Math.Min(1.0, state.Progress * 2.0));
            double fade = Math.Clamp((1.0 - state.Progress) * 3.0, 0.0, 1.0);
            if (fade > 0.01)
            {
                var foldShade = AlongFold(
                    state.Fold,
                    -reach,
                    [
                        new GradientStop(0.00f, new Color(0f, 0f, 0f, (float)((tokens.IsDark ? 0.42 : 70.0 / 255.0) * fade))),
                        new GradientStop(0.18f, new Color(0f, 0f, 0f, (float)((tokens.IsDark ? 0.20 : 30.0 / 255.0) * fade))),
                        new GradientStop(0.55f, new Color(0f, 0f, 0f, (float)((tokens.IsDark ? 0.06 : 8.0 / 255.0) * fade))),
                        new GradientStop(1.00f, new Color(0f, 0f, 0f, 0f)),
                    ]);
                dc.FillPath(sheetFlapPath, new Paint(foldShade));
            }
        }

        // 4. Front sheet (the staying portion of the page being turned) — ZIndex 3
        if (state.FrontPage > 0)
        {
            if (!state.Fold.IsValid)
            {
                DrawFlatSheet(dc, getPageBitmap(state.FrontPage), (float)sheetOrigin.X, 0f, w, h, tokens);
            }
            else if (keepCount >= 3)
            {
                var keepPath = BuildPolygonPath(keepPts, keepCount);
                dc.Save();
                dc.ClipPath(keepPath);
                DrawFlatSheet(dc, getPageBitmap(state.FrontPage), (float)sheetOrigin.X, 0f, w, h, tokens);
                dc.Restore();
            }
        }

        // 5. Mid FX layer (7-pass downward cast shadow from the lifted flap onto the open book) — ZIndex 4
        if (mirrorFlapPath is not null)
        {
            float lift = (float)(0.45 + 0.9 * Math.Min(1.0, state.Progress * 2.5));
            Color castColor = new(0f, 0f, 0f, tokens.IsDark ? 15f / 255f : 9f / 255f);
            // Clip cast shadow to the occupied book surface so it never floats on empty desk around a closed cover
            float bookClipLeft = state.LeftOccupancy > 0.01 ? 0f : w;
            float bookClipRight = state.RightOccupancy > 0.01 ? 2f * w : w;
            if (bookClipRight > bookClipLeft + 1f)
            {
                dc.Save();
                dc.ClipRect(new Rect(bookClipLeft, 0f, bookClipRight - bookClipLeft, h));
                for (int i = 0; i < s_flapCastOffsets.Length; i++)
                {
                    float off = s_flapCastOffsets[i];
                    dc.Save();
                    dc.Translate(0.25f * off * lift, off * lift);
                    dc.FillPath(mirrorFlapPath, castColor);
                    dc.Restore();
                }
                dc.Restore();
            }
        }

        // 6. Back flap (the back of the turning page, reflected & rotated with det = +1) — ZIndex 5
        if (state.BackPage > 0 && state.Fold.IsValid && mirrorFlapPath is not null)
        {
            var flapMatrix = PageCurlGeometry.FlapMatrix(state.Fold, state.PageWidth, restOrigin);
            var backBmp = getPageBitmap(state.BackPage);
            dc.Save();
            dc.ClipPath(mirrorFlapPath);
            dc.Transform(flapMatrix);
            DrawFlatSheet(dc, backBmp, 0f, 0f, w, h, tokens);
            dc.Restore();
        }

        // 7. Over FX layer (cylindrical lit curl highlight + crease shade on the flap) — ZIndex 6
        if (state.Fold.IsValid && mirrorFlapPath is not null)
        {
            double reach = Math.Clamp(PageCurlGeometry.Distance(state.Fold.Mid, state.Fold.Pointer) * 0.7, 18.0, 0.32 * state.PageWidth);
            GradientStop[] curlStops = tokens.IsDark
                ? [
                    new GradientStop(0.00f, new Color(0f, 0f, 0f, 92f / 255f)),
                    new GradientStop(0.22f, new Color(1f, 1f, 1f, 64f / 255f)),
                    new GradientStop(0.50f, new Color(1f, 1f, 1f, 22f / 255f)),
                    new GradientStop(1.00f, new Color(1f, 1f, 1f, 0f)),
                ]
                : [
                    new GradientStop(0.00f, new Color(0f, 0f, 0f, 34f / 255f)),
                    new GradientStop(0.22f, new Color(1f, 1f, 1f, 150f / 255f)),
                    new GradientStop(0.50f, new Color(1f, 1f, 1f, 70f / 255f)),
                    new GradientStop(1.00f, new Color(1f, 1f, 1f, 0f)),
                ];
            var curlBrush = AlongFold(state.Fold, reach, curlStops);
            dc.FillPath(mirrorFlapPath, new Paint(curlBrush));

            // Crisp tactile paper edge rim on the curled flap
            Color rimColor = tokens.IsDark
                ? new Color(1f, 1f, 1f, 0.12f)
                : new Color(0f, 0f, 0f, 0.08f);
            dc.StrokePath(mirrorFlapPath, rimColor, s_flapRimStroke);
        }

        dc.Restore();
    }

    private static void DrawPageShadow(DrawingContext dc, Rect rect, double occupancy, bool isDark)
    {
        if (occupancy <= 0.01)
        {
            return;
        }
        float occ = (float)Math.Clamp(occupancy, 0.0, 1.0);
        var rr = new RoundRect(rect, PageRadius);

        // Two-tier shadow matching ArcDesignTokens.ShadowRaised
        float ambientAlpha = (isDark ? 0.30f : 0.07f) * occ;
        float elevAlpha = (isDark ? 0.50f : 0.13f) * occ;
        dc.DrawBoxShadow(rr, new BoxShadow(0f, 1.5f, 5f, 0f, new Color(0f, 0f, 0f, ambientAlpha)));
        dc.DrawBoxShadow(rr, new BoxShadow(0f, 8f, 22f, -4f, new Color(0f, 0f, 0f, elevAlpha)));
    }

    private static void DrawSpineShade(
        DrawingContext dc,
        float w,
        float h,
        double leftOccupancy,
        double rightOccupancy,
        double progress,
        ArcDesignTokens tokens)
    {
        double still = 1.0 - progress;
        if (still <= 0.02)
        {
            return;
        }

        // Only darken the gutter when both pages sit side by side (open spread)
        double gutterStrength = Math.Min(leftOccupancy, rightOccupancy) * Math.Clamp(still, 0.0, 1.0);
        if (gutterStrength <= 0.02)
        {
            return;
        }

        float spine = w * 0.1f;
        float maxAlpha = (float)((tokens.IsDark ? 56.0 / 255.0 : 34.0 / 255.0) * gutterStrength);
        Color clear = new(0f, 0f, 0f, 0f);
        Color dark = new(0f, 0f, 0f, maxAlpha);

        var leftGrad = new LinearGradientBrush(
            new Point(w - spine, 0f),
            new Point(w, 0f),
            ExpandStops16([new GradientStop(0f, clear), new GradientStop(1f, dark)]));
        dc.FillRect(new Rect(w - spine, 0f, spine, h), new Paint(leftGrad));

        var rightGrad = new LinearGradientBrush(
            new Point(w, 0f),
            new Point(w + spine, 0f),
            ExpandStops16([new GradientStop(0f, dark), new GradientStop(1f, clear)]));
        dc.FillRect(new Rect(w, 0f, spine, h), new Paint(rightGrad));

        // Subtle binding crease hairline
        dc.DrawLine(
            new Point(w, 0f),
            new Point(w, h),
            new Color(0f, 0f, 0f, (float)((tokens.IsDark ? 0.35 : 0.12) * gutterStrength)),
            s_paperBorderStroke);
    }

    private static void DrawFlatSheet(
        DrawingContext dc,
        Bitmap? bitmap,
        float x,
        float y,
        float w,
        float h,
        ArcDesignTokens tokens)
    {
        var rect = new Rect(x, y, w, h);
        var rr = new RoundRect(rect, PageRadius);
        if (bitmap is not null && !bitmap.IsDisposed && bitmap.Width > 0 && bitmap.Height > 0)
        {
            dc.DrawImage(bitmap, rect, ImageSampling.Linear, 1f);
            return;
        }

        // Clean paper fallback when snapshot provider is unavailable
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, PageRadius - 0.5f)), tokens.BorderSubtle, s_paperBorderStroke);
    }

    private static void DrawChevron(
        DrawingContext dc,
        float w,
        float h,
        int dir,
        float opacity,
        ArcDesignTokens tokens)
    {
        float cx = dir > 0 ? 2f * w - 24f : 24f;
        float cy = h * 0.5f;
        var discRect = new Rect(cx - 15f, cy - 15f, 30f, 30f);
        var discRr = new RoundRect(discRect, 15f);

        dc.Save();
        dc.PushLayer(new LayerOptions(opacity));

        dc.DrawBoxShadow(discRr, new BoxShadow(0f, 2f, 8f, 0f, new Color(0f, 0f, 0f, tokens.IsDark ? 0.36f : 0.12f)));
        dc.FillCircle(new Point(cx, cy), 15f, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(discRect.Inflate(-0.5f), 14.5f), tokens.BorderSubtle, s_paperBorderStroke);

        float s = dir > 0 ? 1f : -1f;
        var pb = new PathBuilder();
        pb.MoveTo(cx - 3f * s, cy - 6f);
        pb.LineTo(cx + 3f * s, cy);
        pb.LineTo(cx - 3f * s, cy + 6f);
        dc.StrokePath(pb.ToPath(), tokens.Foreground, s_chevronStroke);

        dc.PopLayer();
        dc.Restore();
    }

    private static LinearGradientBrush AlongFold(in PageCurlFold fold, double reach, GradientStop[] stops)
    {
        var start = fold.Mid.ToPoint();
        var end = new Point(
            (float)(fold.Mid.X + fold.Normal.X * reach),
            (float)(fold.Mid.Y + fold.Normal.Y * reach));
        return new LinearGradientBrush(start, end, ExpandStops16(stops));
    }

    /// <summary>
    /// Expands a stop list to 16 stops by subdividing the longest intervals with exact premultiplied-alpha
    /// linear interpolation, preserving every original stop verbatim while matching AwAUI's 16-slot LUT pool bucket.
    /// </summary>
    internal static GradientStop[] ExpandStops16(ReadOnlySpan<GradientStop> stops)
    {
        const int TargetCount = 16;
        if (stops.Length == 0)
        {
            return [];
        }
        if (stops.Length >= TargetCount)
        {
            return stops.ToArray();
        }
        if (stops.Length == 1)
        {
            var single = new GradientStop[TargetCount];
            for (int i = 0; i < TargetCount; i++)
            {
                single[i] = new GradientStop(i / (float)(TargetCount - 1), stops[0].Color);
            }
            return single;
        }

        int intervals = stops.Length - 1;
        Span<int> counts = stackalloc int[intervals];
        counts.Fill(1);
        int totalSegments = intervals;
        while (totalSegments < TargetCount - 1)
        {
            int best = 0;
            float bestSpan = -1f;
            for (int i = 0; i < intervals; i++)
            {
                float span = MathF.Max(0f, stops[i + 1].Offset - stops[i].Offset) / counts[i];
                if (span > bestSpan)
                {
                    bestSpan = span;
                    best = i;
                }
            }
            counts[best]++;
            totalSegments++;
        }

        var result = new GradientStop[TargetCount];
        int dst = 0;
        result[dst++] = stops[0];
        for (int i = 0; i < intervals; i++)
        {
            var a = stops[i];
            var b = stops[i + 1];
            int segs = counts[i];
            for (int s = 1; s <= segs; s++)
            {
                if (s == segs)
                {
                    result[dst++] = b;
                }
                else
                {
                    float u = s / (float)segs;
                    float offset = a.Offset + (b.Offset - a.Offset) * u;
                    result[dst++] = new GradientStop(offset, LerpPremultiplied(a.Color, b.Color, u));
                }
            }
        }
        return result;
    }

    private static Color LerpPremultiplied(Color a, Color b, float u)
    {
        float inv = 1f - u;
        float alpha = a.A * inv + b.A * u;
        if (alpha <= 1e-6f)
        {
            return Color.Transparent;
        }
        float r = (a.R * a.A * inv + b.R * b.A * u) / alpha;
        float g = (a.G * a.A * inv + b.G * b.A * u) / alpha;
        float bl = (a.B * a.A * inv + b.B * b.A * u) / alpha;
        return new Color(Math.Clamp(r, 0f, 1f), Math.Clamp(g, 0f, 1f), Math.Clamp(bl, 0f, 1f), Math.Clamp(alpha, 0f, 1f));
    }

    private static VectorPath BuildPolygonPath(ReadOnlySpan<CurlPoint> points, int count)
    {
        var pb = new PathBuilder();
        pb.MoveTo((float)points[0].X, (float)points[0].Y);
        for (int i = 1; i < count; i++)
        {
            pb.LineTo((float)points[i].X, (float)points[i].Y);
        }
        pb.Close();
        return pb.ToPath();
    }
}
