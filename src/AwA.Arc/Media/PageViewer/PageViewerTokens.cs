using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>
/// Design tokens and OKLCH palette for <see cref="PageViewer"/>, matched 1:1 with official
/// <c>TKCode.Arc/Media/PageViewer/PageViewerToken.cs</c>.
/// </summary>
public static class PageViewerTokens
{
    /// <summary>Height of the viewer toolbar (48 DIP).</summary>
    public const double ToolbarHeight = 48.0;

    /// <summary>Horizontal inner padding of the toolbar (8 DIP).</summary>
    public const double ToolbarPaddingX = 8.0;

    /// <summary>Gap between pages in Continuous and TwoPage layouts; does not scale with zoom (12 DIP).</summary>
    public const double PageSpacing = 12.0;

    /// <summary>Canvas padding around pages at desktop width (24 DIP).</summary>
    public const double CanvasPadding = 24.0;

    /// <summary>Canvas padding around pages when viewport is narrower than <see cref="NarrowCanvasWidth"/> (8 DIP).</summary>
    public const double CanvasPaddingNarrow = 8.0;

    /// <summary>Viewport width threshold for narrow canvas padding (640 DIP).</summary>
    public const double NarrowCanvasWidth = 640.0;

    /// <summary>Viewport width threshold for compact toolbar layout (520 DIP).</summary>
    public const double NarrowToolbarWidth = 520.0;

    /// <summary>Width of the page jump input field (56 DIP).</summary>
    public const double PageNumberBoxWidth = 56.0;

    /// <summary>Width of the zoom menu trigger button (72 DIP).</summary>
    public const double ZoomMenuWidth = 72.0;

    /// <summary>Radius of the still placeholder loading arc on pages without bitmaps (12 DIP).</summary>
    public const double PlaceholderRadius = 12.0;

    /// <summary>Scroll distance in DIPs for arrow key navigation (40 DIP).</summary>
    public const double ArrowKeyStep = 40.0;

    /// <summary>Default minimum zoom factor (25%).</summary>
    public const double DefaultMinZoom = 0.25;

    /// <summary>Default maximum zoom factor (400%).</summary>
    public const double DefaultMaxZoom = 4.0;

    /// <summary>Default LRU rendered bitmap cache budget (192 MB).</summary>
    public const long DefaultRenderCacheBytes = 192L * 1024 * 1024;

    /// <summary>Whole-page base bitmap pixel cap (16 MP).</summary>
    public const long MaxBasePixels = 16_000_000L;

    /// <summary>Settle delay in ms before requesting sharper bitmaps after zoom/scroll stops (120 ms).</summary>
    public const int SettleDelayMs = 120;

    // Lucide "hand" path from TKCode.Arc PageViewerToolbar.cs
    private const string HandSvgPath =
        "M18 11V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2 M14 10V4a2 2 0 0 0-2-2a2 2 0 0 0-2 2v2 " +
        "M10 10.5V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2v8 M18 8a2 2 0 1 1 4 0v6a8 8 0 0 1-8 8h-2" +
        "c-2.8 0-4.5-.86-5.99-2.34l-3.6-3.6a2 2 0 0 1 2.83-2.82L7 15";

    private static SvgDocument? s_handIcon;

    /// <summary>Cached Lucide Hand icon for Pan interaction mode.</summary>
    public static SvgDocument HandIcon => s_handIcon ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + HandSvgPath + "\"/></svg>");

    /// <summary>Resolved Light/Dark OKLCH chrome and paper palette.</summary>
    public readonly record struct Palette(
        bool IsDark,
        Color CanvasBackdrop,
        Color PaperFill,
        Color PaperBorder,
        Color PaperShadowKey,
        Color PaperShadowAmbient,
        Color PlaceholderInk,
        Color PaperInkPrimary,
        Color PaperInkMuted,
        Color PaperRule,
        Color FocusRing);

    /// <summary>Computes the Light/Dark OKLCH palette from <see cref="ArcDesignTokens"/>.</summary>
    public static Palette ResolvePalette(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        // Neutral canvas backdrop contrasts cleanly with crisp #FFFFFF white paper in both modes.
        Color canvasBackdrop = isDark
            ? tokens.SurfaceMuted
            : tokens.SurfaceMuted;

        // Pages are ALWAYS crisp white paper (#FFFFFF), even in dark themes (TKCode.Arc spec).
        Color paperFill = Color.White;
        Color paperBorder = isDark
            ? Rgba(0, 0, 0, 46)
            : Rgba(24, 24, 27, 24);

        // Realistic two-layer elevation shadows under paper sheets
        Color shadowKey = isDark
            ? Rgba(0, 0, 0, 110)
            : Rgba(15, 23, 42, 28);
        Color shadowAmbient = isDark
            ? Rgba(0, 0, 0, 64)
            : Rgba(15, 23, 42, 14);

        // Placeholder ink is always light-mode foreground at 0.22 alpha because paper is always white.
        Color placeholderInk = Rgba(24, 24, 27, 56);
        Color paperInkPrimary = Rgba(24, 24, 27, 255);
        Color paperInkMuted = Rgba(113, 113, 122, 255);
        Color paperRule = Rgba(24, 24, 27, 28);

        return new Palette(
            IsDark: isDark,
            CanvasBackdrop: canvasBackdrop,
            PaperFill: paperFill,
            PaperBorder: paperBorder,
            PaperShadowKey: shadowKey,
            PaperShadowAmbient: shadowAmbient,
            PlaceholderInk: placeholderInk,
            PaperInkPrimary: paperInkPrimary,
            PaperInkMuted: paperInkMuted,
            PaperRule: paperRule,
            FocusRing: tokens.FocusRing);
    }

    private static Color Rgba(byte r, byte g, byte b, byte a)
        => new(r / 255f, g / 255f, b / 255f, a / 255f);
}
