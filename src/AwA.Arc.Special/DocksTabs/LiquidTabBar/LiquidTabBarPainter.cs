using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Shared vector and text drawing for <see cref="LiquidTabBar"/> (both the base layer and the inverted lens layer):
/// track pill, Lucide glyphs (stroked outline on base, filled + stroked inside the lens), sliding/fading labels,
/// badges with cutout ring and rolling digit odometer, and keyboard focus ring.
/// </summary>
internal static class LiquidTabBarPainter
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_trackBorderStroke = new(1f);
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly ConcurrentDictionary<SvgDocument, SvgDocument> s_filledGlyphCache = new();

    /// <summary>Creates a single-line <see cref="TextLayout"/> for a tab label (14px Medium, -0.01em tracking).</summary>
    public static TextLayout CreateLabelLayout(TextEngine engine, string text)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = LiquidTabBarMetrics.LabelFontSize,
            FontWeight = FontWeight.Medium,
            LetterSpacing = LiquidTabBarMetrics.LabelLetterSpacing,
            Color = Color.Black,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    /// <summary>Creates a single-digit <see cref="TextLayout"/> for a badge odometer column (11px Medium tabular).</summary>
    public static TextLayout CreateDigitLayout(TextEngine engine, char digit)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = LiquidTabBarMetrics.BadgeFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        return engine.CreateLayout(digit.ToString(), new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    /// <summary>Draws the pill track: SurfaceMuted fill and 1px inner BorderSubtle stroke.</summary>
    public static void DrawTrack(DrawingContext dc, Rect trackRect, Color background, Color border)
    {
        if (trackRect.Width <= 0.5f || trackRect.Height <= 0.5f)
        {
            return;
        }
        float radius = trackRect.Height * 0.5f;
        dc.FillRoundRect(new RoundRect(trackRect, radius), background);

        var ring = trackRect.Inflate(-0.5f);
        if (ring.Width > 0.5f && ring.Height > 0.5f)
        {
            dc.StrokeRoundRect(new RoundRect(ring, ring.Height * 0.5f), border, s_trackBorderStroke);
        }
    }

    /// <summary>
    /// Draws a 20x20 glyph at <paramref name="origin"/>. When <paramref name="filled"/> is true (inside the lens),
    /// built-in <see cref="ArcIcons"/> stroke glyphs are painted with a cached filled+stroked SVG variant so outline
    /// paths fill solid in the lens foreground color, matching Arc's SVG nonzero fill.
    /// </summary>
    public static void DrawGlyph(DrawingContext dc, SvgDocument glyph, Point origin, Color color, bool filled)
    {
        SvgDocument doc = filled ? GetFilledVariant(glyph) : glyph;
        float size = (float)LiquidTabBarMetrics.GlyphSize;
        var dest = new Rect(origin.X, origin.Y, size, size);
        doc.Draw(dc, dest, new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
    }

    /// <summary>
    /// Draws a tab label clipped to the tab's current width, applying the 4px slide-in offset and opacity curve.
    /// </summary>
    public static void DrawLabel(
        DrawingContext dc,
        TextLayout? layout,
        double labelX,
        double tabWidth,
        double tabHeight,
        double openness,
        double opacity,
        bool isTextTab,
        bool fullMotion,
        Color color)
    {
        if (layout is null || opacity <= 0.001 || tabWidth <= 0.5)
        {
            return;
        }
        double slide = isTextTab || !fullMotion
            ? 0.0
            : -LiquidTabBarMetrics.LabelSlide * (1.0 - Math.Clamp(openness, 0.0, 1.0));
        float x = (float)(labelX + slide);
        float y = (float)((tabHeight - layout.Height) * 0.5);
        Color effective = opacity >= 0.999 ? color : ArcSpecialParts.WithAlpha(color, color.A * (float)Math.Clamp(opacity, 0.0, 1.0));

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, (float)tabWidth, (float)tabHeight));
        layout.Paint(dc, new Point(x, y), new Paint(effective));
        dc.Restore();
    }

    /// <summary>Computes the badge pill rectangle for <paramref name="digitCount"/> digits at <paramref name="origin"/>.</summary>
    public static Rect BadgeRect(Point origin, int digitCount, double digitWidth)
    {
        double width = Math.Max(
            LiquidTabBarMetrics.BadgeMinWidth,
            digitCount * digitWidth + 2.0 * LiquidTabBarMetrics.BadgePadding);
        return new Rect(origin.X, origin.Y, (float)width, (float)LiquidTabBarMetrics.BadgeHeight);
    }

    /// <summary>
    /// Draws a badge pill with its 2px cutout ring in the surrounding surface color and its rolling digit columns
    /// clipped to the pill line height.
    /// </summary>
    public static void DrawBadge(
        DrawingContext dc,
        Rect pill,
        double presence,
        Color ringColor,
        Color fillColor,
        Color digitColor,
        LiquidTabBarDigits digits,
        LiquidTabBarBadgeRoll roll)
    {
        if (presence <= 0.001 || roll.Count == 0)
        {
            return;
        }
        float alpha = (float)Math.Clamp(presence, 0.0, 1.0);
        float scale = (float)(0.6 + 0.4 * alpha);
        var center = pill.Center;

        bool useLayer = alpha < 0.999f;
        if (useLayer)
        {
            var layerBounds = pill.Inflate((float)(LiquidTabBarMetrics.BadgeRing + 2.0));
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, layerBounds));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            var m = Matrix3x2.CreateTranslation(-center.X, -center.Y)
                  * Matrix3x2.CreateScale(scale, scale)
                  * Matrix3x2.CreateTranslation(center.X, center.Y);
            dc.Transform(m);
        }

        var outer = pill.Inflate((float)LiquidTabBarMetrics.BadgeRing);
        dc.FillRoundRect(new RoundRect(outer, outer.Height * 0.5f), ringColor);
        dc.FillRoundRect(new RoundRect(pill, pill.Height * 0.5f), fillColor);

        double lineHeight = pill.Height;
        double x = pill.X + (pill.Width - roll.Count * digits.DigitWidth) * 0.5;
        var digitPaint = new Paint(digitColor);

        dc.Save();
        dc.ClipRect(pill);
        for (int i = 0; i < roll.Count; i++)
        {
            double pos = roll.PositionOf(i);
            int lower = (int)Math.Floor(pos);
            double fraction = pos - lower;
            DrawDigit(dc, digits, lower, x, pill.Y - fraction * lineHeight, lineHeight, digitPaint);
            if (fraction > 0.001)
            {
                DrawDigit(dc, digits, lower + 1, x, pill.Y + (1.0 - fraction) * lineHeight, lineHeight, digitPaint);
            }
            x += digits.DigitWidth;
        }
        dc.Restore();

        if (useLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    /// <summary>Draws the 2px keyboard focus ring offset 2px outside the tab pill (outer edge at +4px).</summary>
    public static void DrawFocusRing(DrawingContext dc, Rect tabRect, Color focusRingColor)
    {
        if (tabRect.Width <= 0.5f || tabRect.Height <= 0.5f)
        {
            return;
        }
        // Centerline at +3px with 2px stroke => 2px gap outside tab, outer edge at +4px.
        var ring = tabRect.Inflate(3f);
        dc.StrokeRoundRect(new RoundRect(ring, ring.Height * 0.5f), focusRingColor, s_focusRingStroke);
    }

    private static void DrawDigit(
        DrawingContext dc,
        LiquidTabBarDigits digits,
        int digit,
        double x,
        double top,
        double lineHeight,
        Paint paint)
    {
        if (digit < 0 || digit > 9 || digits.Get(digit) is not { } layout)
        {
            return;
        }
        float dx = (float)(x + (digits.DigitWidth - layout.Width) * 0.5);
        float dy = (float)(top + (lineHeight - layout.Height) * 0.5);
        layout.Paint(dc, new Point(dx, dy), paint);
    }

    private static SvgDocument GetFilledVariant(SvgDocument glyph)
    {
        if (s_filledGlyphCache.TryGetValue(glyph, out var cached))
        {
            return cached;
        }
        string? pathData = ArcIcons.GetPathData(glyph);
        if (string.IsNullOrEmpty(pathData))
        {
            return glyph;
        }
        var filled = SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"currentColor\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");
        return s_filledGlyphCache.GetOrAdd(glyph, filled);
    }
}

/// <summary>
/// Cached 0–9 digit <see cref="TextLayout"/>s for badge odometers, built once per <see cref="TextEngine"/>
/// and painted with any color without per-frame allocation.
/// </summary>
internal sealed class LiquidTabBarDigits
{
    private readonly TextLayout?[] _layouts = new TextLayout?[10];
    private TextEngine? _engine;

    /// <summary>Width of the widest digit column (tabular figures).</summary>
    public double DigitWidth { get; private set; } = 7.0;

    public void Ensure(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine) && _layouts[0] is not null)
        {
            return;
        }
        _engine = engine;
        double widest = 0.0;
        for (int d = 0; d < 10; d++)
        {
            var layout = LiquidTabBarPainter.CreateDigitLayout(engine, (char)('0' + d));
            _layouts[d] = layout;
            widest = Math.Max(widest, layout.Width);
        }
        DigitWidth = Math.Max(5.0, Math.Ceiling(widest));
    }

    public TextLayout? Get(int digit) => (uint)digit < 10u ? _layouts[digit] : null;
}

/// <summary>
/// Rolling digit columns of a badge: each place-value column rolls smoothly from its old digit to its new digit
/// on a shared 0..1 progress value.
/// </summary>
internal sealed class LiquidTabBarBadgeRoll
{
    private int[] _from = new int[3];
    private int[] _to = new int[3];

    /// <summary>Number of digit columns currently shown.</summary>
    public int Count { get; private set; }

    /// <summary>Current roll progress, 0 (old digits) to 1 (new digits).</summary>
    public double Progress { get; set; } = 1.0;

    /// <summary>Current target count.</summary>
    public int Value { get; private set; }

    /// <summary>Fractional digit position of column <paramref name="i"/> (most significant first).</summary>
    public double PositionOf(int i) => _from[i] + (_to[i] - _from[i]) * Math.Clamp(Progress, 0.0, 1.0);

    /// <summary>
    /// Starts rolling toward <paramref name="value"/> (if <paramref name="animate"/> is true) or snaps immediately.
    /// Returns true if a roll animation started.
    /// </summary>
    public bool SetValue(int value, bool animate)
    {
        value = Math.Max(0, value);
        string text = value.ToString(CultureInfo.InvariantCulture);
        int count = text.Length;
        int oldCount = Count;

        var from = new int[count];
        for (int i = 0; i < count; i++)
        {
            int oldIndex = i - (count - oldCount);
            from[i] = animate && oldIndex >= 0 && oldIndex < oldCount
                ? (int)Math.Round(PositionOf(oldIndex))
                : 0;
        }
        var to = new int[count];
        for (int i = 0; i < count; i++)
        {
            to[i] = text[i] - '0';
        }

        _from = from;
        _to = to;
        Count = count;
        Value = value;

        bool moves = false;
        for (int i = 0; i < count; i++)
        {
            moves |= from[i] != to[i];
        }
        Progress = animate && moves ? 0.0 : 1.0;
        return animate && moves;
    }
}
