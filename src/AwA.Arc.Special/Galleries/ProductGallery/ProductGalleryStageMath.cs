using System;
using System.Numerics;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure geometry, spring, easing, zoom transform, and swipe physics for <see cref="ProductGallery"/>,
/// ported 1:1 from <c>TKCode.Arc.ProductGalleryToken</c> and <c>TKCode.Arc.ProductGalleryStage</c>.
/// </summary>
internal static class ProductGalleryStageMath
{
    /// <summary>Side of a square thumbnail in px (<c>ProductGalleryToken.ThumbSize</c>).</summary>
    public const float ThumbSize = 64f;

    /// <summary>Space between two thumbnails in px (<c>ProductGalleryToken.ThumbSpacing</c>).</summary>
    public const float ThumbSpacing = 8f;

    /// <summary>Thumbnail corner radius in px (<c>ArcDesignTokenKind.RadiusStep12</c>).</summary>
    public const float ThumbCornerRadius = 12f;

    /// <summary>Width of the accent ring around the selected thumbnail (<c>ProductGalleryToken.ThumbRingThickness</c>).</summary>
    public const float ThumbRingThickness = 2f;

    /// <summary>Opacity of a thumbnail that is not selected (<c>ProductGalleryToken.IdleThumbOpacity</c>).</summary>
    public const double IdleThumbOpacity = 0.72;

    /// <summary>Space between the stage and the thumbnail strip (<c>ProductGalleryToken.StripMargin</c> / <c>StripMarginLeft</c>).</summary>
    public const float StripGap = 12f;

    /// <summary>Space between two pictures while they slide past each other (<c>ProductGalleryToken.SlideGap</c>).</summary>
    public const double SlideGap = 16.0;

    /// <summary>Inset of overlaid buttons and counter pill from the stage edge (<c>ProductGalleryToken.OverlayMargin</c>).</summary>
    public const float OverlayMargin = 12f;

    /// <summary>Horizontal padding of the image counter pill (<c>ProductGalleryToken.CounterPadding</c>).</summary>
    public const float CounterPadX = 10f;

    /// <summary>Vertical padding of the image counter pill (<c>ProductGalleryToken.CounterPadding</c>).</summary>
    public const float CounterPadY = 4f;

    /// <summary>Diameter of the overlaid previous/next icon buttons (<c>ArcDesignTokenKind.ControlSizeSM</c>).</summary>
    public const float ArrowButtonSize = 32f;

    /// <summary>Default maximum gallery width in px (matching official <c>Preview.axaml</c>).</summary>
    public const float DefaultMaxWidth = 440f;

    /// <summary>Slide spring settling a picture change: critically damped, 0.42s (<c>ProductGalleryStage.SlideSpring</c>).</summary>
    public static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.42, 0.0);

    /// <summary>Focus-point spring following the pointer while zoomed: critically damped, 0.18s (<c>ProductGalleryStage.s_follow</c>).</summary>
    public static readonly SpringSpec FocusSpring = SpringSpec.FromVisual(0.18, 0.0);

    /// <summary>Zoom-in tween duration in seconds (<c>ArcMotionPresets.Standard</c> = 240 ms).</summary>
    public static readonly double ZoomInDuration = ArcMotionPresets.Standard.TotalSeconds;

    /// <summary>Zoom-out, crossfade, and overlay opacity tween duration in seconds (<c>ArcMotionPresets.Fast</c> = 160 ms).</summary>
    public static readonly double FastDuration = ArcMotionPresets.Fast.TotalSeconds;

    /// <summary>Reduced-motion overlay opacity tween duration in seconds (<c>ArcMotionPresets.Instant</c> = 120 ms).</summary>
    public static readonly double InstantDuration = ArcMotionPresets.Instant.TotalSeconds;

    /// <summary>Swipe release projection horizon (<c>ProductGalleryStage.OnDragEnded</c>: 200 ms).</summary>
    public static readonly TimeSpan FlickHorizon = TimeSpan.FromMilliseconds(200);

    /// <summary>Minimum flick velocity in px/s that forces advancing to the neighbour (<c>ProductGalleryStage.OnDragEnded</c>: 360 px/s).</summary>
    public const double FlickVelocity = 360.0;

    /// <summary>Distance between consecutive picture slot origins: <c>stageWidth + max(0, gap)</c>.</summary>
    public static double Pitch(double stageWidth, double gap = SlideGap)
        => Math.Max(0.0, stageWidth) + Math.Max(0.0, gap);

    /// <summary>Coerces <see cref="ProductGallery.ZoomScale"/> matching official <c>Math.Clamp(value, 1, 6)</c>.</summary>
    public static double CoerceZoomScale(double value)
        => double.IsFinite(value) ? Math.Clamp(value, 1.0, 6.0) : 2.0;

    /// <summary>Coerces <see cref="ProductGallery.AspectRatio"/> matching official positive finite check.</summary>
    public static double CoerceAspectRatio(double value)
        => double.IsFinite(value) && value > 0.0 ? value : 1.0;

    /// <summary>
    /// Computes the exact 2D transform for the current stage slot, matching <c>ProductGalleryStage.Apply</c>:
    /// zooms about the point <c>(focusX * width, focusY * height)</c> under the pointer, then translates by <paramref name="offset"/>.
    /// </summary>
    public static Matrix3x2 ComputeZoomMatrix(
        double offset,
        double zoom,
        double focusX,
        double focusY,
        double width,
        double height)
    {
        float off = (float)offset;
        if (Math.Abs(zoom - 1.0) <= 1e-4)
        {
            return Matrix3x2.CreateTranslation(off, 0f);
        }

        float z = (float)zoom;
        float ox = (float)(Math.Clamp(focusX, 0.0, 1.0) * width);
        float oy = (float)(Math.Clamp(focusY, 0.0, 1.0) * height);

        // Equivalent to Avalonia: Translate(-ox, -oy) * Scale(z, z) * Translate(ox + offset, oy)
        return Matrix3x2.CreateTranslation(-ox, -oy)
               * Matrix3x2.CreateScale(z, z)
               * Matrix3x2.CreateTranslation(ox + off, oy);
    }

    /// <summary>
    /// Clamps a raw swipe drag offset with iOS/Arc rubber-band resistance past the first or last picture,
    /// matching <c>ProductGalleryStage.OnDragMoved</c>.
    /// </summary>
    public static double ClampSwipeOffset(
        double rawOffset,
        int selectedIndex,
        int count,
        double pitch,
        double stageWidth)
    {
        double min = selectedIndex >= count - 1 ? 0.0 : -pitch;
        double max = selectedIndex <= 0 ? 0.0 : pitch;
        return RubberBand.Clamp(rawOffset, min, max, Math.Max(1.0, stageWidth));
    }

    /// <summary>
    /// Selects the target image index on touch swipe release using <see cref="MomentumProjector.SelectSnapPoint"/>,
    /// matching <c>ProductGalleryStage.OnDragEnded</c>.
    /// </summary>
    public static int ResolveSwipeTarget(
        double offset,
        double velocity,
        int selectedIndex,
        int count,
        double pitch)
    {
        if (count <= 1)
        {
            return Math.Clamp(selectedIndex, 0, Math.Max(0, count - 1));
        }

        Span<double> points = [-pitch, 0.0, pitch];
        int choice = MomentumProjector.SelectSnapPoint(
            points,
            offset,
            velocity,
            SnapProjection.Linear(FlickHorizon, fromIndex: 1, flickVelocity: FlickVelocity));

        return choice switch
        {
            0 when selectedIndex < count - 1 => selectedIndex + 1,
            2 when selectedIndex > 0 => selectedIndex - 1,
            _ => selectedIndex,
        };
    }

    /// <summary>
    /// Computes source and destination rectangles for drawing an image of size <paramref name="sourceSize"/>
    /// into <paramref name="destBounds"/> with the requested <paramref name="stretch"/> mode.
    /// </summary>
    public static (Rect Source, Rect Dest) ComputeFitRects(
        Size sourceSize,
        Rect destBounds,
        ProductGalleryStretch stretch)
    {
        float sw = sourceSize.Width;
        float sh = sourceSize.Height;
        float dw = destBounds.Width;
        float dh = destBounds.Height;
        if (sw <= 0f || sh <= 0f || dw <= 0f || dh <= 0f)
        {
            return (new Rect(0f, 0f, sw, sh), destBounds);
        }

        switch (stretch)
        {
            case ProductGalleryStretch.Fill:
                return (new Rect(0f, 0f, sw, sh), destBounds);

            case ProductGalleryStretch.None:
            {
                float x = destBounds.X + (dw - sw) * 0.5f;
                float y = destBounds.Y + (dh - sh) * 0.5f;
                return (new Rect(0f, 0f, sw, sh), new Rect(x, y, sw, sh));
            }

            case ProductGalleryStretch.UniformToFill:
            {
                float targetRatio = dw / dh;
                float srcRatio = sw / sh;
                if (srcRatio > targetRatio)
                {
                    float cropW = sh * targetRatio;
                    return (new Rect((sw - cropW) * 0.5f, 0f, cropW, sh), destBounds);
                }
                else
                {
                    float cropH = sw / targetRatio;
                    return (new Rect(0f, (sh - cropH) * 0.5f, sw, cropH), destBounds);
                }
            }

            default: // Uniform
            {
                float scale = MathF.Min(dw / sw, dh / sh);
                float fw = sw * scale;
                float fh = sh * scale;
                float x = destBounds.X + (dw - fw) * 0.5f;
                float y = destBounds.Y + (dh - fh) * 0.5f;
                return (new Rect(0f, 0f, sw, sh), new Rect(x, y, fw, fh));
            }
        }
    }

    /// <summary>
    /// Evaluates Arc's Standard cubic-bezier easing <c>(0.2, 0.0, 0.0, 1.0)</c> for <paramref name="t"/> in <c>[0, 1]</c>.
    /// </summary>
    public static double EvaluateStandardEasing(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        // Solve Bx(u) = t for u using Newton-Raphson with bisection safeguard.
        // P0 = (0,0), P1 = (0.2, 0), P2 = (0, 1), P3 = (1,1).
        const double x1 = 0.2;
        const double y1 = 0.0;
        const double x2 = 0.0;
        const double y2 = 1.0;

        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double x = CubicBezier(u, x1, x2) - t;
            if (Math.Abs(x) < 1e-6) break;
            double dx = CubicBezierDerivative(u, x1, x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - x / dx, 0.0, 1.0);
        }

        return CubicBezier(u, y1, y2);
    }

    private static double CubicBezier(double u, double p1, double p2)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double CubicBezierDerivative(double u, double p1, double p2)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }
}
