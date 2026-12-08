using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure measured layout geometry, typography proportions, easing curves, spring presets, and prose parsing
/// for <see cref="CardToArticle"/> (Arc Card to article, design reference).
/// Every size inside the hero picture is a fraction of its width W, so the card's picture and the article's
/// hero are the same drawing at two scales and the shared-element morph is a pure uniform scale.
/// </summary>
internal static class CardToArticleLayout
{
    /// <summary>The largest width the grid takes (Arc: 680, centred).</summary>
    public const double GridMaxWidth = 680.0;

    /// <summary>A grid at most this wide (the control's own width) has one column.</summary>
    public const double ColumnBreakpoint = 520.0;

    public const double GridGap = 16.0;
    public const double GridGapCompact = 12.0;

    /// <summary>The article sheet: at most 680 wide, inset 16 / 24 from the window, 8 / 12 when viewport is at most 520 wide.</summary>
    public const double SheetMaxWidth = 680.0;
    public const double SheetCompactBreakpoint = 520.0;
    public const double SheetInsetX = 16.0;
    public const double SheetInsetY = 24.0;
    public const double SheetInsetXCompact = 8.0;
    public const double SheetInsetYCompact = 12.0;

    /// <summary>The article's side padding: 6% of the viewport width, clamped between 20 and 48.</summary>
    public const double BodyPaddingMin = 20.0;
    public const double BodyPaddingMax = 48.0;
    public const double BodyPaddingFactor = 0.06;
    public const double BodyPaddingTop = 28.0;
    public const double BodyPaddingBottom = 56.0;

    public const double ArticleGap = 18.0;
    public const double ParagraphLineHeight = 25.6;
    public const double QuoteLineHeight = 30.8;
    public const double QuoteRuleThickness = 2.0;
    public const double QuotePaddingLeft = 16.0;
    public const double QuoteMarginY = 6.0;
    public const double AvatarDiameter = 28.0;
    public const double BylineGap = 8.0;

    public const double ProgressThickness = 3.0;
    public const double CloseDiameter = 36.0;
    public const double CloseInset = 14.0;
    public const double CloseGlyphSize = 18.0;
    public const double CloseGlyphStroke = 1.75;

    public const double CardHoverScale = 1.012;
    public const double CardPressScale = 0.985;
    public const double CardFocusRingOutset = 4.0;

    public const double BackdropOpacity = 0.55;
    public const float BackdropBlurRadius = 10f;
    public const float BackdropSaturation = 1.1f;
    public const float PillBlurRadius = 12f;

    // Proportional picture metrics as fractions of picture width W.
    public const double TagInset = 0.05;
    public const double TagFont = 0.032;
    public const double TagLineHeight = 1.2;
    public const double TagPaddingX = 0.9;
    public const double TagPaddingY = 0.45;
    public const double CaptionInsetX = 0.055;
    public const double CaptionInsetBottom = 0.05;
    public const double CaptionGap = 0.014;
    public const double TitleFont = 0.074;
    public const double TitleLineHeight = 1.1;
    public const double TitleTracking = -0.03;
    public const double MetaFont = 0.034;
    public const double MetaFontMax = 20.0;
    public const double MetaLineHeight = 1.4;

    /// <summary>The bottom scrim covers the lower 60% of the picture (from y = 0.4 H to H).</summary>
    public const double ScrimTop = 0.4;

    // Exact Arc motion springs (critically damped, bounce = 0).
    /// <summary>The article grows out of its card (critically damped, 0.52s).</summary>
    public static readonly SpringSpec OpenSpring = SpringSpec.FromVisual(0.52, 0.0);

    /// <summary>The article flies back onto its card (critically damped, 0.44s).</summary>
    public static readonly SpringSpec CloseSpring = SpringSpec.FromVisual(0.44, 0.0);

    /// <summary>The close button pops in (critically damped, 0.30s, 175ms after open starts).</summary>
    public static readonly SpringSpec PopSpring = SpringSpec.FromVisual(0.30, 0.0);

    /// <summary>Snap back after a short pull (critically damped, 0.38s).</summary>
    public static readonly SpringSpec SnapBackSpring = SpringSpec.FromVisual(0.38, 0.0);

    // Exact Arc tween timings (seconds).
    public const double BodyDelaySeconds = 0.135;
    public const double BodyDurationSeconds = 0.360;
    public const double CloseDelaySeconds = 0.175;
    public const double BackdropInSeconds = 0.350;
    public const double BackdropOutSeconds = 0.290;
    public const double FadeOutSeconds = 0.120;
    public const double ReducedBackdropSeconds = 0.120;
    public const double ReducedBodySeconds = 0.350;
    public const double ReducedCloseSeconds = 0.300;
    public const double BodyTravelPixels = 16.0;
    public const double ClosePopInitialScale = 0.8;

    // Fixed on-picture inks (identical in light and dark themes).
    public static readonly Color CloseFillColor = Rgba(255, 255, 255, 204);
    public static readonly Color TagFillColor = Rgba(255, 255, 255, 209);
    public static readonly Color OnPictureInkColor = Oklch.ToColor(0.2, 0.0, 0.0);
    public static readonly Color TitleInkColor = Oklch.ToColor(0.99, 0.0, 0.0);
    public static readonly Color MetaInkColor = Rgba(255, 255, 255, 204);
    public static readonly Color ScrimShadeColor = Rgba(0, 0, 0, 158);

    internal static Color Rgba(byte r, byte g, byte b, byte a) => new(r / 255f, g / 255f, b / 255f, a / 255f);

    public static int Columns(double width, double breakpoint = ColumnBreakpoint) => width > breakpoint ? 2 : 1;

    public static double Gap(int columns) => columns > 1 ? GridGap : GridGapCompact;

    /// <summary>The slot of card <paramref name="index"/> in a grid <paramref name="width"/> wide.</summary>
    public static Rect Slot(int index, double width, double aspectRatio, double breakpoint = ColumnBreakpoint)
    {
        int columns = Columns(width, breakpoint);
        double gap = Gap(columns);
        double column = Math.Max(0.0, (width - gap * (columns - 1)) / columns);
        double height = column / SafeRatio(aspectRatio);
        int row = index / columns;
        int col = index % columns;
        return new Rect(
            (float)(col * (column + gap)),
            (float)(row * (height + gap)),
            (float)column,
            (float)height);
    }

    /// <summary>The grid's total height for <paramref name="count"/> cards.</summary>
    public static double GridHeight(int count, double width, double aspectRatio, double breakpoint = ColumnBreakpoint)
    {
        if (count <= 0)
        {
            return 0.0;
        }
        return Slot(count - 1, width, aspectRatio, breakpoint).Bottom;
    }

    public static double SafeRatio(double aspectRatio)
        => double.IsFinite(aspectRatio) && aspectRatio > 0.05 ? aspectRatio : 4.0 / 3.0;

    /// <summary>The article sheet's fixed box in a viewport of <paramref name="viewport"/>: centred horizontally.</summary>
    public static Rect Sheet(Size viewport)
    {
        double vw = double.IsFinite(viewport.Width) && viewport.Width > 0 ? viewport.Width : 960.0;
        double vh = double.IsFinite(viewport.Height) && viewport.Height > 0 ? viewport.Height : 720.0;
        bool compact = vw <= SheetCompactBreakpoint;
        double insetX = compact ? SheetInsetXCompact : SheetInsetX;
        double insetY = compact ? SheetInsetYCompact : SheetInsetY;
        double width = Math.Max(0.0, Math.Min(SheetMaxWidth, vw - 2.0 * insetX));
        double height = Math.Max(0.0, vh - 2.0 * insetY);
        return new Rect((float)((vw - width) * 0.5), (float)insetY, (float)width, (float)height);
    }

    /// <summary>The article's horizontal padding for a viewport <paramref name="viewportWidth"/> wide.</summary>
    public static double BodyPaddingX(double viewportWidth)
        => Math.Clamp(viewportWidth * BodyPaddingFactor, BodyPaddingMin, BodyPaddingMax);

    public static double MetaFontSize(double width) => Math.Min(width * MetaFont, MetaFontMax);

    /// <summary>
    /// <c>text-wrap: balance</c>: finds the narrowest width (within <paramref name="precision"/>) at which the text
    /// still takes as many lines as at <paramref name="maxWidth"/>, so lines come out balanced in length.
    /// </summary>
    public static double Balance(double maxWidth, Func<double, int> lineCount, double precision = 0.5)
    {
        if (!(maxWidth > 0.0) || !double.IsFinite(maxWidth))
        {
            return maxWidth;
        }
        int lines = lineCount(maxWidth);
        if (lines <= 1)
        {
            return maxWidth;
        }
        double low = maxWidth / lines;
        double high = maxWidth;
        double eps = Math.Max(0.1, precision);
        while (high - low > eps)
        {
            double mid = (low + high) * 0.5;
            if (lineCount(mid) <= lines)
            {
                high = mid;
            }
            else
            {
                low = mid;
            }
        }
        return high;
    }

    /// <summary>Computes the CSS <c>object-fit: cover</c> source rectangle inside <paramref name="source"/> for <paramref name="dest"/>.</summary>
    public static Rect CoverSource(Size source, Size dest)
    {
        if (dest.Width <= 0f || dest.Height <= 0f || source.Width <= 0f || source.Height <= 0f)
        {
            return new Rect(0f, 0f, source.Width, source.Height);
        }
        float destRatio = dest.Width / dest.Height;
        float sourceRatio = source.Width / source.Height;
        if (sourceRatio > destRatio)
        {
            float w = source.Height * destRatio;
            return new Rect((source.Width - w) * 0.5f, 0f, w, source.Height);
        }
        float h = source.Width / destRatio;
        return new Rect(0f, (source.Height - h) * 0.5f, source.Width, h);
    }

    /// <summary>Linear interpolation between two rectangles (shared-element FLIP flight).</summary>
    public static Rect LerpRect(Rect from, Rect to, double t)
    {
        float x = (float)(from.X + (to.X - from.X) * t);
        float y = (float)(from.Y + (to.Y - from.Y) * t);
        float w = (float)Math.Max(1.0, from.Width + (to.Width - from.Width) * t);
        float h = (float)Math.Max(1.0, from.Height + (to.Height - from.Height) * t);
        return new Rect(x, y, w, h);
    }

    /// <summary>
    /// Motion-style border-radius scale compensation: returns local horizontal and vertical radii that read as a
    /// circular <paramref name="radius"/> after scaling by (<paramref name="scaleX"/>, <paramref name="scaleY"/>).
    /// </summary>
    public static (double Rx, double Ry) CompensateRadius(double radius, double scaleX, double scaleY)
    {
        double r = Math.Max(0.0, radius);
        return (r / Math.Max(scaleX, 1e-4), r / Math.Max(scaleY, 1e-4));
    }

    /// <summary>Arc standard cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Arc enter cubic-bezier(0, 0, 0.2, 1).</summary>
    public static double EaseEnter(double t) => EvalCubicBezier(0.0, 0.0, 0.2, 1.0, t);

    /// <summary>CSS ease-out cubic-bezier(0, 0, 0.58, 1).</summary>
    public static double EaseOut(double t) => EvalCubicBezier(0.0, 0.0, 0.58, 1.0, t);

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback to solve B_x(u) = x.
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - bx / dx, 0.0, 1.0);
        }

        // Refine with bisection if Newton did not converge closely.
        if (Math.Abs(SampleBezier(x1, x2, u) - x) > 1e-4)
        {
            double lo = 0.0, hi = 1.0;
            u = x;
            for (int i = 0; i < 12; i++)
            {
                double mid = (lo + hi) * 0.5;
                if (SampleBezier(x1, x2, mid) < x) lo = mid;
                else hi = mid;
            }
            u = (lo + hi) * 0.5;
        }

        return SampleBezier(y1, y2, u);
    }

    private static double SampleBezier(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double SampleBezierDerivative(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }

    /// <summary>A parsed paragraph or pull quote from string prose.</summary>
    internal readonly record struct ProseBlock(string Text, bool IsQuote);

    /// <summary>Splits prose at blank lines; a paragraph starting with "&gt; " (or "&gt;") becomes a pull quote.</summary>
    internal static List<ProseBlock> SplitProse(string text)
    {
        var blocks = new List<ProseBlock>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return blocks;
        }
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        string[] rawBlocks = normalized.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < rawBlocks.Length; i++)
        {
            string[] lines = rawBlocks[i].Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string paragraph = string.Join(' ', lines);
            if (paragraph.Length == 0)
            {
                continue;
            }
            if (paragraph.StartsWith("> ", StringComparison.Ordinal) || string.Equals(paragraph, ">", StringComparison.Ordinal))
            {
                blocks.Add(new ProseBlock(paragraph.TrimStart('>').Trim(), true));
            }
            else if (paragraph.StartsWith('>') && paragraph.Length > 1)
            {
                blocks.Add(new ProseBlock(paragraph.TrimStart('>').Trim(), true));
            }
            else
            {
                blocks.Add(new ProseBlock(paragraph, false));
            }
        }
        return blocks;
    }

    /// <summary>Up to two uppercase initials: the first letters of the first and last words.</summary>
    internal static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }
        string[] words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return "";
        }
        string first = char.ToUpperInvariant(words[0][0]).ToString();
        return words.Length == 1 ? first : first + char.ToUpperInvariant(words[^1][0]);
    }

    /// <summary>Stable hash mapping an author name to series index 0..3 (Series1..Series4).</summary>
    internal static int SeriesIndexFor(string? name)
    {
        uint hash = 0u;
        if (!string.IsNullOrEmpty(name))
        {
            for (int i = 0; i < name.Length; i++)
            {
                hash = hash * 31u + name[i];
            }
        }
        return (int)(hash % 4u);
    }
}
