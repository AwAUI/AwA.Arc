using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="TimeDial"/> on AwAUI's
/// <see cref="DrawingSurface"/>, matching official <c>TKCode.Arc</c>'s <c>TimeDial.Render</c> and
/// <c>TimeDialTheme.axaml</c> 1:1.
/// </summary>
internal sealed class TimeDialRenderer
{
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_edgeStroke = new(1f);
    private static readonly Stroke s_handleRimStroke = new(0.75f);
    private static readonly Stroke s_minorTickStroke = new(1f, StrokeCap.Round);
    private static readonly Stroke s_majorTickStroke = new(2f, StrokeCap.Round);
    private static readonly Stroke s_focusRingStroke = new(2f);

    private readonly PathBuilder _arcBuilder = new();
    private readonly TextLayout?[] _numerals = new TextLayout?[4];
    private readonly string?[] _numeralTexts = new string?[4];

    // Cached static circle paths (rebuilt only on resize or inset change)
    private VectorPath? _faceCircle;
    private VectorPath? _faceEdgeCircle;
    private VectorPath? _trackCircle;
    private Size _builtSize;
    private float _builtTrackInset = float.NaN;

    // Cached text layouts (rebuilt only when strings, font size, or engine change)
    private TextEngine? _lastTextEngine;
    private float _lastNumeralFontSize = float.NaN;
    private float _lastMainFontSize = float.NaN;
    private float _lastUnitFontSize = float.NaN;
    private string? _mainText;
    private string? _unitText;
    private TextLayout? _mainLayout;
    private TextLayout? _unitLayout;

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required TimeDialMode Mode { get; init; }
        public required double ShownMinutes { get; init; }
        public required double TurnMinutes { get; init; }
        public required double StepMinutes { get; init; }
        public required double PressProgress { get; init; }
        public required string MainText { get; init; }
        public required string UnitText { get; init; }
        public required bool IsFocusVisible { get; init; }
        public required bool ReadoutHovered { get; init; }
        public required bool ReadoutInteractive { get; init; }
        public required bool Disabled { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 20f)
        {
            return;
        }

        var metrics = TimeDialMetrics.Resolve(side, state.Tokens.Density);
        var center = bounds.Center;
        float radius = MathF.Max(0f, side * 0.5f - (float)metrics.TrackInset);
        if (radius <= 2f)
        {
            return;
        }

        EnsureCircles(bounds, side, center, radius, (float)metrics.TrackInset);

        var tokens = state.Tokens;
        float thickness = (float)metrics.TrackThickness;

        // 1. Face: subtle raised elevation shadow + SurfaceRaised disc + 1px BorderSubtle edge
        float faceRadius = side * 0.5f;
        var faceRect = new Rect(center.X - faceRadius, center.Y - faceRadius, side, side);
        var faceRound = new RoundRect(faceRect, faceRadius);
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(faceRound, new BoxShadow(0f, 6f, 18f, 0f, new Color(0f, 0f, 0f, 0.28f)));
        }
        else
        {
            dc.DrawBoxShadow(faceRound, new BoxShadow(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.055f)));
            dc.DrawBoxShadow(faceRound, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }

        if (_faceCircle is not null)
        {
            dc.FillPath(_faceCircle, tokens.SurfaceRaised);
        }
        if (_faceEdgeCircle is not null)
        {
            dc.StrokePath(_faceEdgeCircle, tokens.BorderSubtle, s_edgeStroke);
        }

        // 2. Track ring and Duration fill arc (clockwise from 12 o'clock)
        var trackStroke = new Stroke(thickness, StrokeCap.Butt, StrokeJoin.Round);
        if (_trackCircle is not null)
        {
            dc.StrokePath(_trackCircle, tokens.ControlTrack, trackStroke);
        }

        if (state.Mode == TimeDialMode.Duration && state.ShownMinutes > 0.0 && state.TurnMinutes > 0.0)
        {
            var fillStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);
            double progress = Math.Max(0.0, state.ShownMinutes) / state.TurnMinutes;
            if (progress >= 0.9995 && _trackCircle is not null)
            {
                dc.StrokePath(_trackCircle, tokens.Accent, fillStroke);
            }
            double fraction = progress - Math.Floor(progress);
            if (fraction >= 0.0005 && fraction <= 0.9995)
            {
                _arcBuilder.Clear();
                _arcBuilder.AddArc(center, radius, radius, -MathF.PI * 0.5f, (float)(fraction * Math.PI * 2.0));
                Color lapColor = progress >= 1.0 ? tokens.AccentStrong : tokens.Accent;
                dc.StrokePath(_arcBuilder.ToPathShared(), lapColor, fillStroke);
            }
        }

        // 3. Radial ticks and 4 quarter numerals
        float tickOuter = radius - thickness * 0.5f - (float)metrics.TickGap;
        float labelRadius = DrawTicksAndNumerals(dc, textEngine, center, tickOuter, in metrics, in state);

        // 4. Center tabular readout (Main + optional AM/PM or hr/min unit)
        DrawReadout(dc, textEngine, center, labelRadius, in metrics, in state);

        // 5. Orbital handle (shadow, pressed glow, thumb disc, inner accent dot, keyboard focus ring)
        DrawHandle(dc, center, radius, in metrics, in state);
    }

    private void EnsureCircles(Rect bounds, float side, Point center, float trackRadius, float trackInset)
    {
        if (_builtSize == bounds.Size && MathF.Abs(_builtTrackInset - trackInset) < 0.01f && _trackCircle is not null)
        {
            return;
        }
        _builtSize = bounds.Size;
        _builtTrackInset = trackInset;

        float faceR = side * 0.5f;
        _faceCircle = VectorPath.FromEllipse(new Rect(center.X - faceR, center.Y - faceR, faceR * 2f, faceR * 2f));
        float edgeR = MathF.Max(0.5f, faceR - 0.5f);
        _faceEdgeCircle = VectorPath.FromEllipse(new Rect(center.X - edgeR, center.Y - edgeR, edgeR * 2f, edgeR * 2f));
        _trackCircle = VectorPath.FromEllipse(new Rect(center.X - trackRadius, center.Y - trackRadius, trackRadius * 2f, trackRadius * 2f));
    }

    private float DrawTicksAndNumerals(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        float outer,
        in TimeDialMetrics metrics,
        in PaintState state)
    {
        float minor = (float)metrics.MinorTickLength;
        float major = (float)metrics.MajorTickLength;
        Color tickColor = state.Tokens.BorderStrong;

        int count = TimeDialMath.TickCount(state.Mode, state.TurnMinutes, state.StepMinutes);
        for (int i = 0; i < count; i++)
        {
            bool isMajor = (i * 12) % count == 0;
            double angle = (i * 360.0 / count - 90.0) * (Math.PI / 180.0);
            float cos = (float)Math.Cos(angle);
            float sin = (float)Math.Sin(angle);
            float length = isMajor ? major : minor;

            dc.DrawLine(
                new Point(center.X + outer * cos, center.Y + outer * sin),
                new Point(center.X + (outer - length) * cos, center.Y + (outer - length) * sin),
                tickColor,
                isMajor ? s_majorTickStroke : s_minorTickStroke);
        }

        float labelRadius = outer - major - (float)metrics.NumeralGap;
        float numeralFontSize = (float)metrics.NumeralFontSize;
        EnsureNumeralLayouts(textEngine, state.Mode, state.TurnMinutes, numeralFontSize);

        var numeralPaint = new Paint(state.Tokens.TextMuted);
        for (int q = 0; q < 4; q++)
        {
            TextLayout? numeral = _numerals[q];
            if (numeral is null)
            {
                continue;
            }
            double angle = (q * 90.0 - 90.0) * (Math.PI / 180.0);
            float x = center.X + labelRadius * (float)Math.Cos(angle) - numeral.Width * 0.5f;
            float y = center.Y + labelRadius * (float)Math.Sin(angle) - numeral.Height * 0.5f;
            numeral.Paint(dc, new Point(x, y), numeralPaint);
        }

        return labelRadius;
    }

    private void DrawReadout(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        float labelRadius,
        in TimeDialMetrics metrics,
        in PaintState state)
    {
        // Ensure main readout fits cleanly inside the "9" and "3" quarter numerals even on compact 160 px dials
        float maxReadoutWidth = MathF.Max(44f, (labelRadius - (float)metrics.NumeralFontSize * 0.55f - 4f) * 2f);
        float mainFontSize = (float)metrics.MainFontSize;
        float unitFontSize = (float)metrics.UnitFontSize;

        EnsureReadoutLayouts(textEngine, state.MainText, state.UnitText, mainFontSize, unitFontSize, maxReadoutWidth);

        if (_mainLayout is null)
        {
            return;
        }

        bool hasUnit = _unitLayout is not null && !string.IsNullOrEmpty(state.UnitText);
        float unitHeight = hasUnit ? _unitLayout!.Height : 0f;
        float totalHeight = _mainLayout.Height + (hasUnit ? unitHeight - 2f : 0f);
        float top = center.Y - totalHeight * 0.5f;

        // Subtle hover highlight pill behind AM/PM unit when interactive readout is hovered
        if (state.ReadoutInteractive && state.ReadoutHovered && hasUnit && !state.Disabled)
        {
            float pillW = _unitLayout!.Width + 14f;
            float pillH = _unitLayout.Height + 4f;
            float pillX = center.X - pillW * 0.5f;
            float pillY = top + _mainLayout.Height - 4f;
            dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY, pillW, pillH), pillH * 0.5f), state.Tokens.SurfaceMuted);
        }

        _mainLayout.Paint(dc, new Point(center.X - _mainLayout.Width * 0.5f, top), new Paint(state.Tokens.Foreground));

        if (hasUnit)
        {
            Color unitColor = state.ReadoutInteractive && state.ReadoutHovered && !state.Disabled
                ? state.Tokens.Foreground
                : state.Tokens.TextMuted;
            _unitLayout!.Paint(
                dc,
                new Point(center.X - _unitLayout.Width * 0.5f, top + _mainLayout.Height - 2f),
                new Paint(unitColor));
        }
    }

    private void DrawHandle(
        DrawingContext dc,
        Point center,
        float radius,
        in TimeDialMetrics metrics,
        in PaintState state)
    {
        double angle = (TimeDialMath.AngleFor(state.ShownMinutes, state.TurnMinutes) - 90.0) * (Math.PI / 180.0);
        float hx = center.X + radius * (float)Math.Cos(angle);
        float hy = center.Y + radius * (float)Math.Sin(angle);

        double press = Math.Clamp(state.PressProgress, 0.0, 1.35);
        double scale = 1.0 + (metrics.HandlePressScale - 1.0) * press;
        float r = (float)(metrics.HandleRadius * scale);

        var tokens = state.Tokens;

        // Subtle tactile accent halo while grabbed
        if (press > 0.01)
        {
            float haloR = r + 3.5f * (float)Math.Min(1.0, press);
            Color haloColor = ArcSpecialParts.WithAlpha(tokens.Accent, (tokens.IsDark ? 0.22f : 0.14f) * (float)Math.Min(1.0, press));
            ArcSpecialParts.DrawCircle(dc, hx, hy, haloR, haloColor);
        }

        // Soft drop shadow matching TimeDialToken.HandleShadowColor (dark: 0x66, light: 0x2E)
        var handleRect = new Rect(hx - r, hy - r, r * 2f, r * 2f);
        var handleRound = new RoundRect(handleRect, r);
        Color shadowColor = tokens.IsDark
            ? new Color(0f, 0f, 0f, 0x66 / 255f)
            : new Color(0f, 0f, 0f, 0x2E / 255f);
        float blur = 3.5f + 2.5f * (float)Math.Max(0.0, press);
        float offsetY = 1.5f + 0.75f * (float)Math.Max(0.0, press);
        dc.DrawBoxShadow(handleRound, new BoxShadow(0f, offsetY, blur, 0.5f, shadowColor));

        // Handle body (ControlThumb) with hairline rim for crisp edge separation on light/dark tracks
        ArcSpecialParts.DrawCircle(dc, hx, hy, r, tokens.ControlThumb);
        Color rimColor = tokens.IsDark
            ? new Color(1f, 1f, 1f, 0.12f)
            : new Color(0f, 0f, 0f, 0.08f);
        ArcSpecialParts.StrokeCircle(dc, hx, hy, r - 0.375f, rimColor, s_handleRimStroke);

        // Inner accent dot (exact TKCode.Arc: max(2, r * 0.32)).
        // Guard neutral dark theme where both ControlThumb (#fff) and neutral Accent (#e3e3e3) are near-white:
        // preserve crisp contrast by falling back to AccentForeground when chroma is low and luma delta is small.
        float dotR = MathF.Max(2f, r * 0.32f);
        Color dotColor = ResolveHandleDotColor(tokens);
        ArcSpecialParts.DrawCircle(dc, hx, hy, dotR, dotColor);

        // Keyboard focus-visible ring around the handle (exact TKCode.Arc: r + FocusRingGap + 1, 2px stroke)
        if (state.IsFocusVisible && !state.Disabled)
        {
            float ringR = r + (float)metrics.FocusRingGap + 1f;
            ArcSpecialParts.StrokeCircle(dc, hx, hy, ringR, tokens.FocusRing, s_focusRingStroke);
        }
    }

    private void EnsureNumeralLayouts(TextEngine engine, TimeDialMode mode, double turnMinutes, float fontSize)
    {
        bool engineOrSizeChanged = !ReferenceEquals(_lastTextEngine, engine) || MathF.Abs(_lastNumeralFontSize - fontSize) > 0.05f;
        if (engineOrSizeChanged)
        {
            _lastTextEngine = engine;
            _lastNumeralFontSize = fontSize;
            _lastMainFontSize = float.NaN;
            _lastUnitFontSize = float.NaN;
        }

        for (int i = 0; i < 4; i++)
        {
            string label = TimeDialMath.QuarterLabel(i, mode, turnMinutes);
            if (!engineOrSizeChanged && _numerals[i] is not null && string.Equals(_numeralTexts[i], label, StringComparison.Ordinal))
            {
                continue;
            }
            _numeralTexts[i] = label;
            var style = new TextStyle
            {
                FontFamilies = s_displayFonts,
                FontSize = fontSize,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                Features = s_tabularFeatures,
            };
            _numerals[i] = engine.CreateLayout(label, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        }
    }

    private void EnsureReadoutLayouts(
        TextEngine engine,
        string mainText,
        string unitText,
        float mainFontSize,
        float unitFontSize,
        float maxReadoutWidth)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _lastMainFontSize = float.NaN;
            _lastUnitFontSize = float.NaN;
        }

        if (_mainLayout is null || !string.Equals(_mainText, mainText, StringComparison.Ordinal) || MathF.Abs(_lastMainFontSize - mainFontSize) > 0.05f)
        {
            _mainText = mainText;
            _lastMainFontSize = mainFontSize;
            float fittedSize = mainFontSize;
            TextLayout layout = CreateMainLayout(engine, mainText, fittedSize);
            if (layout.Width > maxReadoutWidth && layout.Width > 1f)
            {
                fittedSize = MathF.Max(14f, MathF.Floor(fittedSize * (maxReadoutWidth / layout.Width) * 2f) * 0.5f);
                layout = CreateMainLayout(engine, mainText, fittedSize);
            }
            _mainLayout = layout;
        }

        if (_unitLayout is null || !string.Equals(_unitText, unitText, StringComparison.Ordinal) || MathF.Abs(_lastUnitFontSize - unitFontSize) > 0.05f)
        {
            _unitText = unitText;
            _lastUnitFontSize = unitFontSize;
            if (string.IsNullOrEmpty(unitText))
            {
                _unitLayout = null;
            }
            else
            {
                var unitStyle = new TextStyle
                {
                    FontFamilies = s_displayFonts,
                    FontSize = unitFontSize,
                    FontWeight = FontWeight.Medium,
                    Color = Color.Black,
                };
                _unitLayout = engine.CreateLayout(unitText, new ParagraphStyle { TextStyle = unitStyle, MaxLines = 1 }, float.PositiveInfinity);
            }
        }
    }

    private static TextLayout CreateMainLayout(TextEngine engine, string text, float fontSize)
    {
        var mainStyle = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = -0.03f * fontSize,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = mainStyle, MaxLines = 1 }, float.PositiveInfinity);
    }

    private static Color ResolveHandleDotColor(ArcDesignTokens tokens)
    {
        Color accent = tokens.Accent;
        Color thumb = tokens.ControlThumb;
        float chroma = MathF.Max(accent.R, MathF.Max(accent.G, accent.B)) - MathF.Min(accent.R, MathF.Min(accent.G, accent.B));
        float accentLuma = 0.2126f * accent.R + 0.7152f * accent.G + 0.0722f * accent.B;
        float thumbLuma = 0.2126f * thumb.R + 0.7152f * thumb.G + 0.0722f * thumb.B;
        if (chroma < 0.12f && MathF.Abs(accentLuma - thumbLuma) < 0.25f)
        {
            return tokens.AccentForeground;
        }
        return accent;
    }
}
