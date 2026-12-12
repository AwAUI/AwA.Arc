using System;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Design token constants matching <c>TKCode.Arc.LightboxGalleryToken</c> and <c>LightboxGalleryViewport</c>.
/// The lightbox overlay is intentionally always near-black regardless of Light/Dark theme.
/// </summary>
internal static class LightboxTokens
{
    public const double TileSpacing = 8.0;
    public const double TileCornerRadius = 16.0;
    public const double TileHoverScale = 1.04;
    public const double TilePressedOpacity = 0.92;
    public const double PhotoMarginX = 72.0;
    public const double PhotoMarginY = 64.0;
    public const double PhotoMarginCompactX = 0.0;
    public const double PhotoMarginCompactY = 56.0;
    public const double CompactBreakpoint = 640.0;
    public const double BarPaddingX = 16.0;
    public const double BarPaddingY = 12.0;
    public const double BarSpacing = 8.0;
    public const double ArrowMargin = 16.0;
    public const double CaptionMarginX = 24.0;
    public const double CaptionMarginBottom = 18.0;
    public const double SlideGap = 32.0;
    public const double DoubleTapZoom = 2.5;
    public const double ZoomButtonFactor = 1.6;
    public const double DismissDistance = 0.18;
    public const double DismissVelocity = 700.0;
    public const double KeyboardPanStep = 80.0;
    public const double ScrimInMs = 240.0;
    public const double ScrimOutMs = 180.0;
    public const double ChromeInMs = 240.0;
    public const double ChromeInDelayMs = 120.0;
    public const double ChromeOutMs = 120.0;
    public const double FadeMs = 160.0;

    /// <summary><c>#F00B0B0D</c> near-black lightbox backdrop.</summary>
    public static readonly Color BackdropColor = new(0x0B / 255f, 0x0B / 255f, 0x0D / 255f, 0xF0 / 255f);

    /// <summary><c>#F2FFFFFF</c> lightbox caption text.</summary>
    public static readonly Color ChromeTextColor = new(1f, 1f, 1f, 0xF2 / 255f);

    /// <summary><c>#A6FFFFFF</c> lightbox counter text.</summary>
    public static readonly Color ChromeMutedColor = new(1f, 1f, 1f, 0xA6 / 255f);
}

/// <summary>
/// 2D pan-and-zoom view matching <c>TKCode.Arc.Gestures.PanZoomTransform</c>:
/// <c>screen = (world - Origin) * Zoom</c>. Immutable and pure.
/// </summary>
internal readonly record struct LightboxPanZoom(double OriginX, double OriginY, double Zoom)
{
    public static LightboxPanZoom Identity => new(0.0, 0.0, 1.0);

    public bool IsZoomed => Zoom > 1.001;

    public (double X, double Y) WorldToScreen(double worldX, double worldY)
        => ((worldX - OriginX) * Zoom, (worldY - OriginY) * Zoom);

    public (double X, double Y) ScreenToWorld(double screenX, double screenY)
        => (screenX / Zoom + OriginX, screenY / Zoom + OriginY);

    public Rect WorldToScreen(Rect world)
    {
        var (x, y) = WorldToScreen(world.X, world.Y);
        return new Rect((float)x, (float)y, (float)(world.Width * Zoom), (float)(world.Height * Zoom));
    }

    public LightboxPanZoom PanBy(double screenDx, double screenDy)
        => new(OriginX - screenDx / Zoom, OriginY - screenDy / Zoom, Zoom);

    public LightboxPanZoom ZoomTo(double zoom, double anchorX, double anchorY, double minZoom, double maxZoom)
    {
        double next = Math.Clamp(zoom, minZoom, maxZoom);
        var (wx, wy) = ScreenToWorld(anchorX, anchorY);
        return new LightboxPanZoom(wx - anchorX / next, wy - anchorY / next, next);
    }

    public LightboxPanZoom ZoomBy(double factor, double anchorX, double anchorY, double minZoom, double maxZoom)
        => ZoomTo(Zoom * factor, anchorX, anchorY, minZoom, maxZoom);

    /// <summary>
    /// Interpolates two views with linear zoom and linear screen translation (<c>-Origin * Zoom</c>),
    /// keeping the zoom anchor pixel-stationary for the entire spring.
    /// </summary>
    public static LightboxPanZoom Interpolate(LightboxPanZoom from, LightboxPanZoom to, double t)
    {
        double zoom = from.Zoom + (to.Zoom - from.Zoom) * t;
        if (!(zoom > 0.0))
        {
            return t < 0.5 ? from : to;
        }
        double tx = (-from.OriginX * from.Zoom) + ((-to.OriginX * to.Zoom) - (-from.OriginX * from.Zoom)) * t;
        double ty = (-from.OriginY * from.Zoom) + ((-to.OriginY * to.Zoom) - (-from.OriginY * from.Zoom)) * t;
        return new LightboxPanZoom(-tx / zoom, -ty / zoom, zoom);
    }

    /// <summary>
    /// Keeps the zoomed photo covering the viewport on any axis where it exceeds the viewport,
    /// and centered on any axis where it is smaller — exact port of <c>LightboxGalleryViewport.Clamp</c>.
    /// </summary>
    public static LightboxPanZoom Clamp(LightboxPanZoom view, Rect contentRect, Size viewport)
    {
        if (contentRect.Width <= 0f || contentRect.Height <= 0f || viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return view;
        }
        Rect screen = view.WorldToScreen(contentRect);
        double dx = Fit(screen.Left, screen.Right, viewport.Width);
        double dy = Fit(screen.Top, screen.Bottom, viewport.Height);
        return Math.Abs(dx) < 1e-9 && Math.Abs(dy) < 1e-9 ? view : view.PanBy(dx, dy);
    }

    private static double Fit(double start, double end, double extent)
    {
        double size = end - start;
        if (size <= extent)
        {
            return (extent - size) * 0.5 - start;
        }
        if (start > 0.0)
        {
            return -start;
        }
        return end < extent ? extent - end : 0.0;
    }
}

/// <summary>
/// Pure tile-grid layout math matching <c>TKCode.Arc.LightboxGalleryGrid</c>.
/// </summary>
internal static class LightboxGalleryGridMath
{
    public static int ColumnsFor(double width, int columns, double minTileWidth, double spacing)
    {
        if (columns > 0)
        {
            return columns;
        }
        if (!double.IsFinite(width) || width <= 0.0)
        {
            return 3;
        }
        double safeSpacing = Math.Max(0.0, double.IsFinite(spacing) ? spacing : LightboxTokens.TileSpacing);
        double safeMin = Math.Max(1.0, double.IsFinite(minTileWidth) && minTileWidth > 0.0 ? minTileWidth : 160.0);
        return Math.Max(1, (int)Math.Floor((width + safeSpacing) / (safeMin + safeSpacing)));
    }

    public static (double TileWidth, double TileHeight, int Columns) ComputeTile(
        double width,
        int columns,
        double minTileWidth,
        double tileAspectRatio,
        double spacing)
    {
        double safeSpacing = Math.Max(0.0, double.IsFinite(spacing) ? spacing : LightboxTokens.TileSpacing);
        int cols = ColumnsFor(width, columns, minTileWidth, safeSpacing);
        double safeMin = Math.Max(1.0, double.IsFinite(minTileWidth) && minTileWidth > 0.0 ? minTileWidth : 160.0);
        double tileW = double.IsFinite(width) && width > 0.0
            ? Math.Max(0.0, (width - (cols - 1) * safeSpacing) / cols)
            : safeMin;
        double ratio = double.IsFinite(tileAspectRatio) && tileAspectRatio > 0.0 ? tileAspectRatio : 1.0;
        return (tileW, tileW / ratio, cols);
    }

    public static double ComputeGridHeight(
        int count,
        double width,
        int columns,
        double minTileWidth,
        double tileAspectRatio,
        double spacing)
    {
        if (count <= 0)
        {
            return 0.0;
        }
        double safeSpacing = Math.Max(0.0, double.IsFinite(spacing) ? spacing : LightboxTokens.TileSpacing);
        var (_, tileH, cols) = ComputeTile(width, columns, minTileWidth, tileAspectRatio, safeSpacing);
        int rows = (count + cols - 1) / cols;
        return rows * tileH + (rows - 1) * safeSpacing;
    }

    public static Rect ComputeTileRect(
        int index,
        double width,
        int columns,
        double minTileWidth,
        double tileAspectRatio,
        double spacing)
    {
        double safeSpacing = Math.Max(0.0, double.IsFinite(spacing) ? spacing : LightboxTokens.TileSpacing);
        var (tileW, tileH, cols) = ComputeTile(width, columns, minTileWidth, tileAspectRatio, safeSpacing);
        int row = index / cols;
        int col = index % cols;
        return new Rect(
            (float)(col * (tileW + safeSpacing)),
            (float)(row * (tileH + safeSpacing)),
            (float)tileW,
            (float)tileH);
    }
}

/// <summary>
/// Shared-element flight, photo-fitting, swipe projection, pull-to-dismiss, and easing math
/// matching <c>TKCode.Arc.LightboxGallery</c> and <c>LightboxGalleryViewport</c> 1:1.
/// </summary>
internal static class LightboxFlightMath
{
    /// <summary>Tile grows into lightbox: critically damped, 0.46s.</summary>
    public static readonly SpringSpec OpenSpring = SpringSpec.FromVisual(0.46, 0.0);

    /// <summary>Picture lands back in its tile: critically damped, 0.40s.</summary>
    public static readonly SpringSpec CloseSpring = SpringSpec.FromVisual(0.40, 0.0);

    /// <summary>Horizontal swipe settle: critically damped, 0.42s.</summary>
    public static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.42, 0.0);

    /// <summary>Cancelled vertical pull snap-back: slight bounce 0.1, 0.36s.</summary>
    public static readonly SpringSpec PullBackSpring = SpringSpec.FromVisual(0.36, 0.1);

    /// <summary>Anchored zoom / pan coast settle: critically damped, 0.36s.</summary>
    public static readonly SpringSpec ZoomSpring = SpringSpec.FromVisual(0.36, 0.0);

    /// <summary>Largest centered rectangle of aspect ratio <paramref name="naturalAspectRatio"/> fitting inside the viewport margins.</summary>
    public static Rect ComputeFittedPhotoRect(Size viewport, double marginX, double marginY, double naturalAspectRatio)
    {
        double ratio = double.IsFinite(naturalAspectRatio) && naturalAspectRatio > 0.0 ? naturalAspectRatio : 1.0;
        double availW = Math.Max(1.0, viewport.Width - marginX * 2.0);
        double availH = Math.Max(1.0, viewport.Height - marginY * 2.0);

        double fitW;
        double fitH;
        if (availW / availH > ratio)
        {
            fitH = availH;
            fitW = availH * ratio;
        }
        else
        {
            fitW = availW;
            fitH = availW / ratio;
        }

        double x = (viewport.Width - fitW) * 0.5;
        double y = (viewport.Height - fitH) * 0.5;
        return new Rect((float)x, (float)y, (float)fitW, (float)fitH);
    }

    /// <summary>Computes the desktop or compact photo margin for a viewport width.</summary>
    public static (double MarginX, double MarginY) PhotoMarginFor(double viewportWidth)
        => viewportWidth < LightboxTokens.CompactBreakpoint
            ? (LightboxTokens.PhotoMarginCompactX, LightboxTokens.PhotoMarginCompactY)
            : (LightboxTokens.PhotoMarginX, LightboxTokens.PhotoMarginY);

    /// <summary>
    /// Interpolates the flying bounding box from <paramref name="source"/> (tile rect in viewport coords)
    /// at <paramref name="progress"/>=0 to <paramref name="target"/> (fitted lightbox rect) at progress=1.
    /// </summary>
    public static Rect InterpolateFlightRect(Rect source, Rect target, double progress)
    {
        double x = source.X + (target.X - source.X) * progress;
        double y = source.Y + (target.Y - source.Y) * progress;
        double w = Math.Max(1.0, source.Width + (target.Width - source.Width) * progress);
        double h = Math.Max(1.0, source.Height + (target.Height - source.Height) * progress);
        return new Rect((float)x, (float)y, (float)w, (float)h);
    }

    /// <summary>On-screen corner radius while flying: tile radius melts smoothly to 0px.</summary>
    public static float FlightCornerRadius(double sourceRadius, double progress)
        => (float)Math.Max(0.0, sourceRadius * (1.0 - Math.Clamp(progress, 0.0, 1.0)));

    /// <summary>
    /// Center-crop rectangle inside a natural image frame of <paramref name="naturalWidth"/> x <paramref name="naturalHeight"/>
    /// that matches <paramref name="targetAspectRatio"/> without any distortion — matching <c>LightboxGalleryPhoto.Render</c>.
    /// </summary>
    public static Rect ComputeCropRect(double naturalWidth, double naturalHeight, double targetAspectRatio)
    {
        if (naturalWidth <= 0.0 || naturalHeight <= 0.0)
        {
            return Rect.Empty;
        }
        double targetRatio = double.IsFinite(targetAspectRatio) && targetAspectRatio > 0.0 ? targetAspectRatio : 1.0;
        double naturalRatio = naturalWidth / naturalHeight;
        double cropW;
        double cropH;
        if (naturalRatio > targetRatio)
        {
            cropH = naturalHeight;
            cropW = naturalHeight * targetRatio;
        }
        else
        {
            cropW = naturalWidth;
            cropH = naturalWidth / targetRatio;
        }
        return new Rect(
            (float)((naturalWidth - cropW) * 0.5),
            (float)((naturalHeight - cropH) * 0.5),
            (float)cropW,
            (float)cropH);
    }

    /// <summary>Normalized pull-to-dismiss progress in [0, 1] over half viewport height.</summary>
    public static double DismissProgress(double pullOffset, double viewportHeight)
        => viewportHeight > 0.0 ? Math.Clamp(Math.Abs(pullOffset) / (viewportHeight * 0.5), 0.0, 1.0) : 0.0;

    /// <summary>Pulled photo scale: shrinks up to 18% as it leaves.</summary>
    public static double PullScale(double dismissProgress)
        => 1.0 - 0.18 * Math.Clamp(dismissProgress, 0.0, 1.0);

    /// <summary>Effective backdrop scrim opacity modulated by vertical dismiss pull.</summary>
    public static double ScrimAlpha(double scrimValue, double dismissProgress)
        => Math.Clamp(scrimValue, 0.0, 1.0) * (1.0 - 0.75 * Math.Clamp(dismissProgress, 0.0, 1.0));

    /// <summary>Effective lightbox chrome opacity modulated by vertical dismiss pull.</summary>
    public static double ChromeAlpha(double chromeValue, double dismissProgress)
        => Math.Clamp(Math.Clamp(chromeValue, 0.0, 1.0) * (1.0 - Math.Clamp(dismissProgress, 0.0, 1.0)), 0.0, 1.0);

    /// <summary>True when a vertical pull release crosses the distance or velocity threshold to close.</summary>
    public static bool ShouldDismiss(double pullOffset, double velocityY, double viewportHeight)
    {
        bool far = viewportHeight > 0.0 && Math.Abs(pullOffset) > viewportHeight * LightboxTokens.DismissDistance;
        bool fast = Math.Abs(velocityY) > LightboxTokens.DismissVelocity && Math.Sign(velocityY) == Math.Sign(pullOffset);
        return far || fast;
    }

    /// <summary>Selects the target photo index on horizontal swipe release using Arc's linear snap projection.</summary>
    public static int SelectSwipeTarget(int currentIndex, int count, double offset, double velocityX, double pitch)
    {
        if (count <= 1 || pitch <= 0.0)
        {
            return currentIndex;
        }
        Span<double> points = [-pitch, 0.0, pitch];
        int choice = MomentumProjector.SelectSnapPoint(
            points,
            offset,
            velocityX,
            SnapProjection.Linear(TimeSpan.FromMilliseconds(200), fromIndex: 1, flickVelocity: 360.0));
        return choice switch
        {
            0 when currentIndex < count - 1 => currentIndex + 1,
            2 when currentIndex > 0 => currentIndex - 1,
            _ => currentIndex,
        };
    }

    /// <summary>Cubic ease-out approximating <c>ArcEasings.Enter</c> (0, 0, 0.2, 1).</summary>
    public static double EaseEnter(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        return 1.0 - Math.Pow(1.0 - u, 3.0);
    }

    /// <summary>Smooth cubic ease-in-out approximating <c>ArcEasings.Standard</c> (0.4, 0, 0.2, 1).</summary>
    public static double EaseStandard(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        return u < 0.5 ? 2.0 * u * u : 1.0 - Math.Pow(-2.0 * u + 2.0, 2.0) * 0.5;
    }
}
