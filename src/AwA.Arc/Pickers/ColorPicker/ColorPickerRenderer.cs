using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UiColor = AwAUI.Color;

namespace AwA.Arc;

/// <summary>
/// High-performance retained <see cref="DrawingSurface"/> renderer for <see cref="ColorPicker"/>.
/// <para>
/// Caches all linear gradient <see cref="Paint"/>s (2D SV pad, Hue spectrum rail, Alpha opacity rail) and
/// pre-shaped <see cref="TextLayout"/> glyphs (<c>ColorPickerRatioText</c> digits <c>"0123456789.:"</c>,
/// live hex glyphs <c>"#0123456789ABCDEF"</c>, <c>"Aa"</c> sample, and WCAG grade pills) so 60/120Hz pointer
/// drags allocate zero heap objects and trigger zero DOM rebuilds.
/// </para>
/// </summary>
internal sealed class ColorPickerRenderer
{
    private const string RatioGlyphChars = "0123456789.:";
    private const string HexGlyphChars = "#0123456789ABCDEF";
    private const float CheckerTile = 5f;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "ui-monospace", "monospace"];

    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_thumbRingStroke = new(3f);
    private static readonly Stroke s_focusRingStroke = new(2f);

    private static readonly GradientStop[] s_whiteStops =
    [
        new(0f, UiColor.White),
        new(1f, new UiColor(1f, 1f, 1f, 0f)),
    ];

    private static readonly GradientStop[] s_blackStops =
    [
        new(0f, new UiColor(0f, 0f, 0f, 0f)),
        new(1f, UiColor.Black),
    ];

    private static readonly UiColor[] s_hueColors =
    [
        new(1f, 0f, 0f, 1f),
        new(1f, 1f, 0f, 1f),
        new(0f, 1f, 0f, 1f),
        new(0f, 1f, 1f, 1f),
        new(0f, 0f, 1f, 1f),
        new(1f, 0f, 1f, 1f),
        new(1f, 0f, 0f, 1f),
    ];

    // Cached area gradient paints (rebuilt only on resize)
    private Rect _cachedAreaRect;
    private Paint _areaWhitePaint;
    private Paint _areaBlackPaint;
    private bool _hasAreaPaints;

    // Cached hue spectrum paint (rebuilt only on resize)
    private Rect _cachedHueRect;
    private Paint _hueSpectrumPaint;
    private bool _hasHuePaint;

    // Cached alpha gradient paint (rebuilt only when opaque RGB or rect changes)
    private Rect _cachedAlphaRect;
    private UiColor _cachedAlphaOpaque;
    private Paint _alphaGradPaint;
    private bool _hasAlphaPaint;

    // Cached text engine + pre-shaped glyph TextLayouts (zero allocation during drag!)
    private TextEngine? _cachedTextEngine;
    private readonly TextLayout?[] _ratioGlyphs = new TextLayout?[RatioGlyphChars.Length];
    private float _ratioDigitWidth;
    private float _ratioHeight;

    private readonly TextLayout?[] _hexGlyphs = new TextLayout?[HexGlyphChars.Length];
    private float _hexDigitWidth;
    private float _hexHeight;

    private TextLayout? _aaLayout;
    private TextLayout? _gradeAaaLayout;
    private TextLayout? _gradeAaLayout;
    private TextLayout? _gradeAaLargeLayout;
    private TextLayout? _gradeFailsLayout;

    private string? _cachedAgainstText;
    private TextLayout? _againstLayout;

    private string? _cachedHeaderLabel;
    private TextLayout? _headerLabelLayout;

    /// <summary>Draws the 2D Saturation / Value area pad with cached gradient paints and spring thumb.</summary>
    public void DrawAreaPad(
        DrawingSurfacePaintContext ctx,
        ColorPickerHsva hsva,
        ColorPickerMotionState motion,
        in ColorPickerPalette palette,
        bool isFocused)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        if (!_hasAreaPaints || rect != _cachedAreaRect)
        {
            _cachedAreaRect = rect;
            _areaWhitePaint = new Paint(new LinearGradientBrush(
                new Point(rect.Left, rect.Center.Y),
                new Point(rect.Right, rect.Center.Y),
                s_whiteStops));
            _areaBlackPaint = new Paint(new LinearGradientBrush(
                new Point(rect.Center.X, rect.Top),
                new Point(rect.Center.X, rect.Bottom),
                s_blackStops));
            _hasAreaPaints = true;
        }

        float radius = MathF.Min(ColorPickerTokens.AreaRadius, MathF.Min(rect.Width, rect.Height) * 0.5f);
        var rr = new RoundRect(rect, radius);
        var pureHue = ColorPickerMath.PureHue(hsva.H);

        dc.Save();
        dc.ClipRoundRect(rr);
        dc.FillRect(rect, pureHue);
        dc.FillRect(rect, _areaWhitePaint);
        dc.FillRect(rect, _areaBlackPaint);
        dc.Restore();

        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), palette.TrackHairline, s_hairlineStroke);

        float cx = rect.Left + (float)motion.AreaX * rect.Width + (float)motion.AreaOverflowX + (float)motion.AreaKickX;
        float cy = rect.Top + (float)motion.AreaY * rect.Height + (float)motion.AreaOverflowY + (float)motion.AreaKickY;
        var opaque = ColorPickerMath.Opaque(hsva);
        DrawThumb(dc, new Point(cx, cy), (float)motion.AreaScale, opaque, drawChecker: false, in palette, isFocused);
    }

    /// <summary>Draws the spectrum Hue slider with TrackEnd-aligned stops and pure-hue thumb.</summary>
    public void DrawHueSlider(
        DrawingSurfacePaintContext ctx,
        ColorPickerHsva hsva,
        ColorPickerMotionState motion,
        in ColorPickerPalette palette,
        bool isFocused)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float trackH = MathF.Min(ColorPickerTokens.TrackThickness, rect.Height);
        var trackRect = new Rect(rect.Left, rect.Top + (rect.Height - trackH) * 0.5f, rect.Width, trackH);
        var rr = new RoundRect(trackRect, trackH * 0.5f);

        if (!_hasHuePaint || trackRect != _cachedHueRect)
        {
            _cachedHueRect = trackRect;
            float end = trackRect.Width > 0f ? MathF.Min(0.45f, ColorPickerTokens.TrackEnd / trackRect.Width) : 0f;
            float span = 1f - end * 2f;
            var stops = new GradientStop[s_hueColors.Length];
            for (int i = 0; i < s_hueColors.Length; i++)
            {
                stops[i] = new GradientStop(end + span * (i / 6f), s_hueColors[i]);
            }
            _hueSpectrumPaint = new Paint(new LinearGradientBrush(
                new Point(trackRect.Left, trackRect.Center.Y),
                new Point(trackRect.Right, trackRect.Center.Y),
                stops));
            _hasHuePaint = true;
        }

        dc.FillRoundRect(rr, _hueSpectrumPaint);
        dc.StrokeRoundRect(new RoundRect(trackRect.Inflate(-0.5f), MathF.Max(0f, trackH * 0.5f - 0.5f)), palette.TrackHairline, s_hairlineStroke);

        float travel = MathF.Max(0f, rect.Width - ColorPickerTokens.TrackEnd * 2f);
        float cx = rect.Left + ColorPickerTokens.TrackEnd + (float)motion.HueX * travel + (float)motion.HueOverflowX + (float)motion.HueKickX;
        var pureHue = ColorPickerMath.PureHue(hsva.H);
        DrawThumb(dc, new Point(cx, rect.Center.Y), (float)motion.HueScale, pureHue, drawChecker: false, in palette, isFocused);
    }

    /// <summary>Draws the Alpha/Opacity slider with crisp 5px checkerboard backdrop and translucent thumb.</summary>
    public void DrawAlphaSlider(
        DrawingSurfacePaintContext ctx,
        ColorPickerHsva hsva,
        ColorPickerMotionState motion,
        in ColorPickerPalette palette,
        bool isFocused)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float trackH = MathF.Min(ColorPickerTokens.TrackThickness, rect.Height);
        var trackRect = new Rect(rect.Left, rect.Top + (rect.Height - trackH) * 0.5f, rect.Width, trackH);
        var rr = new RoundRect(trackRect, trackH * 0.5f);
        var opaque = ColorPickerMath.Opaque(hsva);

        if (!_hasAlphaPaint || trackRect != _cachedAlphaRect || opaque != _cachedAlphaOpaque)
        {
            _cachedAlphaRect = trackRect;
            _cachedAlphaOpaque = opaque;
            float end = trackRect.Width > 0f ? MathF.Min(0.45f, ColorPickerTokens.TrackEnd / trackRect.Width) : 0f;
            var transparent = new UiColor(opaque.R, opaque.G, opaque.B, 0f);
            _alphaGradPaint = new Paint(new LinearGradientBrush(
                new Point(trackRect.Left, trackRect.Center.Y),
                new Point(trackRect.Right, trackRect.Center.Y),
                [new GradientStop(end, transparent), new GradientStop(1f - end, opaque)]));
            _hasAlphaPaint = true;
        }

        dc.Save();
        dc.ClipRoundRect(rr);
        DrawCheckerboard(dc, trackRect, palette.CheckerBase, palette.CheckerColor);
        dc.FillRect(trackRect, _alphaGradPaint);
        dc.Restore();

        dc.StrokeRoundRect(new RoundRect(trackRect.Inflate(-0.5f), MathF.Max(0f, trackH * 0.5f - 0.5f)), palette.TrackHairline, s_hairlineStroke);

        float travel = MathF.Max(0f, rect.Width - ColorPickerTokens.TrackEnd * 2f);
        float cx = rect.Left + ColorPickerTokens.TrackEnd + (float)motion.AlphaX * travel + (float)motion.AlphaOverflowX + (float)motion.AlphaKickX;
        var fullColor = ColorPickerMath.ToColor(hsva);
        DrawThumb(dc, new Point(cx, rect.Center.Y), (float)motion.AlphaScale, fullColor, drawChecker: true, in palette, isFocused);
    }

    /// <summary>
    /// Draws the live preview header: 32px circular color chip over checkerboard + optional label + live upper-case CSS hex.
    /// Zero allocations and zero DOM rebuilds during 60/120Hz drags.
    /// </summary>
    public void DrawPreviewHeader(
        DrawingSurfacePaintContext ctx,
        ColorPickerHsva hsva,
        string? label,
        in ColorPickerPalette palette)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        EnsureGlyphs(ctx.TextEngine, label, null);

        float chipR = MathF.Min(ColorPickerTokens.ChipDiameter * 0.5f, rect.Height * 0.5f);
        var chipCenter = new Point(rect.Left + chipR, rect.Center.Y);
        var fullColor = ColorPickerMath.ToColor(hsva);
        DrawChip(dc, chipCenter, chipR, fullColor, in palette);

        float textX = rect.Left + chipR * 2f + 10f;
        bool hasLabel = !string.IsNullOrEmpty(label) && _headerLabelLayout is not null;
        if (hasLabel)
        {
            float labelH = _headerLabelLayout!.Height;
            float totalH = labelH + _hexHeight + 1f;
            float startY = rect.Top + (rect.Height - totalH) * 0.5f;
            _headerLabelLayout.Paint(dc, new Point(textX, startY), new Paint(palette.TextMuted));
            DrawLiveHex(dc, hsva, textX, startY + labelH + 1f, palette.TextPrimary);
        }
        else
        {
            float startY = rect.Top + (rect.Height - _hexHeight) * 0.5f;
            DrawLiveHex(dc, hsva, textX, startY, palette.TextPrimary);
        }
    }

    /// <summary>
    /// Draws the WCAG contrast readout row: 36×28 <c>Aa</c> sample box + animated spring <c>ColorPickerRatioText</c>
    /// (<c>4.52:1</c>) + <c>"against background"</c> + WCAG grade pill (<c>AAA</c> / <c>AA</c> / <c>AA large</c> / <c>Fails</c>).
    /// Zero allocations and zero DOM rebuilds during 60/120Hz drags.
    /// </summary>
    public void DrawContrastRow(
        DrawingSurfacePaintContext ctx,
        ColorPickerHsva hsva,
        ColorPickerMotionState motion,
        UiColor contrastBg,
        string againstText,
        in ColorPickerPalette palette)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        EnsureGlyphs(ctx.TextEngine, null, againstText);

        // 1. 36x28 Aa sample box
        float sampleY = rect.Top + (rect.Height - ColorPickerTokens.SampleHeight) * 0.5f;
        var sampleRect = new Rect(rect.Left, sampleY, ColorPickerTokens.SampleWidth, ColorPickerTokens.SampleHeight);
        var sampleRr = new RoundRect(sampleRect, ColorPickerTokens.SampleRadius);
        dc.FillRoundRect(sampleRr, contrastBg);
        dc.StrokeRoundRect(new RoundRect(sampleRect.Inflate(-0.5f), ColorPickerTokens.SampleRadius - 0.5f), palette.TrackHairline, s_hairlineStroke);

        var fgColor = ColorPickerMath.ToColor(hsva);
        if (_aaLayout is not null)
        {
            float ax = sampleRect.Left + (sampleRect.Width - _aaLayout.Width) * 0.5f;
            float ay = sampleRect.Top + (sampleRect.Height - _aaLayout.Height) * 0.5f;
            _aaLayout.Paint(dc, new Point(ax, ay), new Paint(fgColor));
        }

        // 2. Animated ColorPickerRatioText (tabular digits, zero allocations)
        float x = sampleRect.Right + 10f;
        float ratioY = rect.Top + (rect.Height - _ratioHeight) * 0.5f;
        x = DrawRatioText(dc, motion.ShownRatio, x, ratioY, palette.TextPrimary);

        // 3. Grade pill on the right (AAA / AA / AA large / Fails)
        double actualRatio = ColorPickerMath.Contrast(hsva, ColorPickerMath.Rgba(contrastBg));
        string grade = ColorPickerMath.Level(actualRatio);
        TextLayout? gradeLayout;
        UiColor pillFill;
        UiColor pillFg;
        switch (grade)
        {
            case "AAA":
                gradeLayout = _gradeAaaLayout;
                pillFill = palette.GradePassFill;
                pillFg = palette.GradePassFg;
                break;
            case "AA":
                gradeLayout = _gradeAaLayout;
                pillFill = palette.GradePassFill;
                pillFg = palette.GradePassFg;
                break;
            case "AA large":
                gradeLayout = _gradeAaLargeLayout;
                pillFill = palette.GradeLargeFill;
                pillFg = palette.GradeLargeFg;
                break;
            default:
                gradeLayout = _gradeFailsLayout;
                pillFill = palette.GradeFailFill;
                pillFg = palette.GradeFailFg;
                break;
        }

        float pillW = (gradeLayout?.Width ?? 24f) + 16f;
        float pillH = ColorPickerTokens.GradeHeight;
        float pillX = MathF.Max(x + 6f, rect.Right - pillW);
        float pillY = rect.Top + (rect.Height - pillH) * 0.5f;
        var pillRect = new Rect(pillX, pillY, pillW, pillH);
        dc.FillRoundRect(new RoundRect(pillRect, pillH * 0.5f), pillFill);
        if (gradeLayout is not null)
        {
            float gx = pillRect.Left + (pillRect.Width - gradeLayout.Width) * 0.5f;
            float gy = pillRect.Top + (pillRect.Height - gradeLayout.Height) * 0.5f;
            gradeLayout.Paint(dc, new Point(gx, gy), new Paint(pillFg));
        }

        // 4. "against background" helper text if room permits
        if (_againstLayout is not null && x + 6f + _againstLayout.Width + 6f <= pillX)
        {
            float againstY = rect.Top + (rect.Height - _againstLayout.Height) * 0.5f;
            _againstLayout.Paint(dc, new Point(x + 6f, againstY), new Paint(palette.TextMuted));
        }
    }

    private float DrawRatioText(DrawingContext dc, double shownRatio, float x, float y, UiColor color)
    {
        int hundredths = (int)Math.Round(Math.Clamp(shownRatio, 0.0, 99.99) * 100.0, MidpointRounding.AwayFromZero);
        int whole = hundredths / 100;
        int frac = hundredths % 100;
        var paint = new Paint(color);

        if (whole >= 10)
        {
            x = DrawRatioDigit(dc, whole / 10, x, y, paint);
        }
        x = DrawRatioDigit(dc, whole % 10, x, y, paint);
        x = DrawRatioGlyph(dc, 10, x, y, paint); // '.'
        x = DrawRatioDigit(dc, frac / 10, x, y, paint);
        x = DrawRatioDigit(dc, frac % 10, x, y, paint);
        x = DrawRatioGlyph(dc, 11, x, y, paint); // ':'
        x = DrawRatioDigit(dc, 1, x, y, paint);  // '1'
        return x;
    }

    private float DrawRatioDigit(DrawingContext dc, int digit, float x, float y, Paint paint)
    {
        var layout = _ratioGlyphs[digit];
        if (layout is not null)
        {
            float dx = (_ratioDigitWidth - layout.Width) * 0.5f;
            layout.Paint(dc, new Point(x + dx, y), paint);
        }
        return x + _ratioDigitWidth;
    }

    private float DrawRatioGlyph(DrawingContext dc, int glyphIndex, float x, float y, Paint paint)
    {
        var layout = _ratioGlyphs[glyphIndex];
        if (layout is null) return x;
        layout.Paint(dc, new Point(x, y), paint);
        return x + layout.Width;
    }

    private void DrawLiveHex(DrawingContext dc, ColorPickerHsva hsva, float x, float y, UiColor color)
    {
        var rgb = ColorPickerMath.HsvToRgb(hsva);
        byte r = ColorPickerMath.Byte(rgb.R);
        byte g = ColorPickerMath.Byte(rgb.G);
        byte b = ColorPickerMath.Byte(rgb.B);
        bool hasAlpha = hsva.A < 0.999;
        byte a = hasAlpha ? ColorPickerMath.Byte(hsva.A) : (byte)255;

        var paint = new Paint(color);
        x = DrawHexGlyph(dc, 0, x, y, paint); // '#'
        x = DrawHexByte(dc, r, x, y, paint);
        x = DrawHexByte(dc, g, x, y, paint);
        x = DrawHexByte(dc, b, x, y, paint);
        if (hasAlpha)
        {
            DrawHexByte(dc, a, x, y, paint);
        }
    }

    private float DrawHexByte(DrawingContext dc, byte value, float x, float y, Paint paint)
    {
        x = DrawHexGlyph(dc, 1 + (value >> 4), x, y, paint);
        return DrawHexGlyph(dc, 1 + (value & 0xF), x, y, paint);
    }

    private float DrawHexGlyph(DrawingContext dc, int index, float x, float y, Paint paint)
    {
        var layout = _hexGlyphs[index];
        if (layout is not null)
        {
            float dx = (_hexDigitWidth - layout.Width) * 0.5f;
            layout.Paint(dc, new Point(x + dx, y), paint);
        }
        return x + _hexDigitWidth;
    }

    private void EnsureGlyphs(TextEngine engine, string? headerLabel, string? againstText)
    {
        if (!ReferenceEquals(_cachedTextEngine, engine))
        {
            _cachedTextEngine = engine;
            _cachedAgainstText = null;
            _cachedHeaderLabel = null;

            var ratioPara = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_monoFonts,
                    FontSize = 13f,
                    FontWeight = new FontWeight(600),
                    Color = UiColor.Black,
                },
                MaxLines = 1,
            };
            _ratioDigitWidth = 0f;
            for (int i = 0; i < RatioGlyphChars.Length; i++)
            {
                var layout = engine.CreateLayout(RatioGlyphChars[i].ToString(), ratioPara, float.PositiveInfinity);
                _ratioGlyphs[i] = layout;
                if (i < 10)
                {
                    _ratioDigitWidth = MathF.Max(_ratioDigitWidth, layout.Width);
                }
            }
            _ratioHeight = _ratioGlyphs[0]?.Height ?? 15f;

            var hexPara = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_monoFonts,
                    FontSize = 14f,
                    FontWeight = new FontWeight(600),
                    Color = UiColor.Black,
                },
                MaxLines = 1,
            };
            _hexDigitWidth = 0f;
            for (int i = 0; i < HexGlyphChars.Length; i++)
            {
                var layout = engine.CreateLayout(HexGlyphChars[i].ToString(), hexPara, float.PositiveInfinity);
                _hexGlyphs[i] = layout;
                _hexDigitWidth = MathF.Max(_hexDigitWidth, layout.Width);
            }
            _hexHeight = _hexGlyphs[1]?.Height ?? 16f;

            var aaPara = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_uiFonts,
                    FontSize = 13f,
                    FontWeight = new FontWeight(700),
                    Color = UiColor.Black,
                },
                MaxLines = 1,
            };
            _aaLayout = engine.CreateLayout("Aa", aaPara, float.PositiveInfinity);

            var gradePara = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_uiFonts,
                    FontSize = 11f,
                    FontWeight = new FontWeight(600),
                    Color = UiColor.Black,
                },
                MaxLines = 1,
            };
            _gradeAaaLayout = engine.CreateLayout("AAA", gradePara, float.PositiveInfinity);
            _gradeAaLayout = engine.CreateLayout("AA", gradePara, float.PositiveInfinity);
            _gradeAaLargeLayout = engine.CreateLayout("AA large", gradePara, float.PositiveInfinity);
            _gradeFailsLayout = engine.CreateLayout("Fails", gradePara, float.PositiveInfinity);
        }

        if (againstText is not null && !string.Equals(_cachedAgainstText, againstText, StringComparison.Ordinal))
        {
            _cachedAgainstText = againstText;
            var againstPara = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_uiFonts,
                    FontSize = 11f,
                    FontWeight = new FontWeight(400),
                    Color = UiColor.Black,
                },
                MaxLines = 1,
            };
            _againstLayout = againstText.Length > 0
                ? engine.CreateLayout(againstText, againstPara, float.PositiveInfinity)
                : null;
        }

        if (headerLabel != _cachedHeaderLabel)
        {
            _cachedHeaderLabel = headerLabel;
            if (!string.IsNullOrEmpty(headerLabel))
            {
                var labelPara = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = s_uiFonts,
                        FontSize = 11f,
                        FontWeight = new FontWeight(500),
                        Color = UiColor.Black,
                    },
                    MaxLines = 1,
                };
                _headerLabelLayout = engine.CreateLayout(headerLabel, labelPara, float.PositiveInfinity);
            }
            else
            {
                _headerLabelLayout = null;
            }
        }
    }

    private static void DrawChip(DrawingContext dc, Point center, float radius, UiColor fill, in ColorPickerPalette palette)
    {
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        var rr = new RoundRect(rect, radius);
        dc.Save();
        dc.ClipRoundRect(rr);
        DrawCheckerboard(dc, rect, palette.CheckerBase, palette.CheckerColor);
        dc.FillRect(rect, fill);
        dc.Restore();
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), palette.ChipHairline, s_hairlineStroke);
    }

    private static void DrawThumb(
        DrawingContext dc,
        Point center,
        float scale,
        UiColor fill,
        bool drawChecker,
        in ColorPickerPalette palette,
        bool isFocused)
    {
        float r = ColorPickerTokens.ThumbRadius * MathF.Max(0.5f, scale);

        // Soft drop shadow (0 2px 8px oklch(0 0 0 / .30))
        dc.FillCircle(new Point(center.X, center.Y + 2f), r + 3.5f, new UiColor(0f, 0f, 0f, 0.10f));
        dc.FillCircle(new Point(center.X, center.Y + 1.5f), r + 2.5f, new UiColor(0f, 0f, 0f, 0.16f));

        // 3px white outer ring
        dc.FillCircle(center, r + 2.5f, UiColor.White);

        // Inner fill (with checkerboard under translucent alpha thumb)
        if (drawChecker)
        {
            var innerRect = new Rect(center.X - r, center.Y - r, r * 2f, r * 2f);
            dc.Save();
            dc.ClipRoundRect(new RoundRect(innerRect, r));
            DrawCheckerboard(dc, innerRect, palette.CheckerBase, palette.CheckerColor);
            dc.FillRect(innerRect, fill);
            dc.Restore();
        }
        else
        {
            dc.FillCircle(center, r, fill);
        }

        // 1px subtle inner hairline
        var innerLineRect = new Rect(center.X - (r - 0.5f), center.Y - (r - 0.5f), (r - 0.5f) * 2f, (r - 0.5f) * 2f);
        dc.StrokeRoundRect(new RoundRect(innerLineRect, MathF.Max(0f, r - 0.5f)), palette.ThumbInnerLine, s_hairlineStroke);

        // Focus ring when keyboard focused
        if (isFocused)
        {
            float fr = r + 5f;
            var focusRect = new Rect(center.X - fr, center.Y - fr, fr * 2f, fr * 2f);
            dc.StrokeRoundRect(new RoundRect(focusRect, fr), palette.FocusRing, s_focusRingStroke);
        }
    }

    private static void DrawCheckerboard(DrawingContext dc, Rect bounds, UiColor baseColor, UiColor altColor)
    {
        dc.FillRect(bounds, baseColor);
        int cols = (int)MathF.Ceiling(bounds.Width / CheckerTile);
        int rows = (int)MathF.Ceiling(bounds.Height / CheckerTile);
        for (int row = 0; row < rows; row++)
        {
            float y = bounds.Top + row * CheckerTile;
            float h = MathF.Min(CheckerTile, bounds.Bottom - y);
            int startCol = (row & 1) == 0 ? 1 : 0;
            for (int col = startCol; col < cols; col += 2)
            {
                float x = bounds.Left + col * CheckerTile;
                float w = MathF.Min(CheckerTile, bounds.Right - x);
                dc.FillRect(new Rect(x, y, w, h), altColor);
            }
        }
    }
}
