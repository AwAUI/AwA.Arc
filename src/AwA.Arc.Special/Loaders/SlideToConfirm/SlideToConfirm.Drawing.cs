using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

// Drawing: the track (a capsule whose outline swells around the thumb, stretches past the end and retreats into the
// thumb), its inner shadow, the label twice (plain, and clipped to the liquid in the on-fill ink), the liquid (a capsule
// with a swollen head at the tail plus the neck to the thumb), the success circle, the status text, the thumb with its
// double drop shadow, spinner and chevron-to-check glyph, and the keyboard focus ring.
public sealed partial class SlideToConfirm
{
    private const int CapSteps = 28;
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Helvetica Neue", "system-ui", "sans-serif"];

    private Point[] _outline = new Point[256];
    private int _outlineCount;

    // Cached text layouts to avoid per-frame shaping allocations.
    private bool _textDirty = true;
    private TextEngine? _cachedTextEngine;
    private string? _cachedLabelText;
    private string? _cachedStatusText;
    private float _cachedLabelSize;
    private Color _cachedLabelColor;
    private Color _cachedOnFillColor;
    private Color _cachedStatusColor;
    private TextLayout? _labelLayout;
    private TextLayout? _labelOnFillLayout;
    private TextLayout? _statusLayout;

    private void InvalidateText()
    {
        _textDirty = true;
        InvalidateSurface();
    }

    private double CurrentLabelSize
        => _h >= SlideToConfirmMath.TallTrackHeight - 0.01 && _w >= SlideToConfirmMath.TallFromWidth
            ? SlideToConfirmMath.TallLabelFontSize
            : SlideToConfirmMath.LabelFontSize;

    private Color ResolveFillColor(ArcDesignTokens tokens) => AccentColor ?? tokens.ControlFill;

    private Color ResolveOnFillColor(ArcDesignTokens tokens)
    {
        if (AccentColor is not { } custom)
        {
            return tokens.ControlGlyph;
        }
        // Match ArcPalette's ControlGlyph rule: crisp white on saturated accents (Green, Violet, Blue, Coral, Rose),
        // dark ink only on high-lightness fills (e.g. Amber / light pastels).
        return Oklch.FromColor(custom).L > 0.74 ? Color.Parse("#141414") : Color.White;
    }

    private void EnsureText(TextEngine engine, ArcDesignTokens tokens)
    {
        string status = _state switch
        {
            SlideToConfirmState.Pending => PendingLabel ?? "",
            SlideToConfirmState.Confirmed => ConfirmedLabel ?? "",
            _ => _statusText.Length > 0 ? _statusText : (ConfirmedLabel ?? ""),
        };
        if (_state is SlideToConfirmState.Pending or SlideToConfirmState.Confirmed)
        {
            _statusText = status;
        }

        string labelText = (_showError ? ErrorLabel : Label) ?? "";
        float size = (float)CurrentLabelSize;
        Color plainColor = _showError ? tokens.Danger : tokens.TextSecondary;
        Color onFillColor = ResolveOnFillColor(tokens);
        Color statusColor = tokens.Foreground;

        if (!_textDirty
            && ReferenceEquals(_cachedTextEngine, engine)
            && string.Equals(_cachedLabelText, labelText, StringComparison.Ordinal)
            && string.Equals(_cachedStatusText, status, StringComparison.Ordinal)
            && MathF.Abs(_cachedLabelSize - size) < 0.01f
            && _cachedLabelColor.Equals(plainColor)
            && _cachedOnFillColor.Equals(onFillColor)
            && _cachedStatusColor.Equals(statusColor))
        {
            return;
        }

        _textDirty = false;
        _cachedTextEngine = engine;
        _cachedLabelText = labelText;
        _cachedStatusText = status;
        _cachedLabelSize = size;
        _cachedLabelColor = plainColor;
        _cachedOnFillColor = onFillColor;
        _cachedStatusColor = statusColor;

        _labelLayout = CreateSingleLineLayout(engine, labelText, size, plainColor);
        _labelOnFillLayout = CreateSingleLineLayout(engine, labelText, size, onFillColor);
        _statusLayout = CreateSingleLineLayout(engine, status, (float)SlideToConfirmMath.LabelFontSize, statusColor);
    }

    private static TextLayout CreateSingleLineLayout(TextEngine engine, string text, float size, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = FontWeight.Medium,
            LetterSpacing = -0.01f * size,
            Color = color,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    private void DrawSurface(DrawingSurfacePaintContext ctx)
    {
        Rect box = ctx.ContentBox;
        double w = box.Width > 0 ? box.Width : _w;
        double h = box.Height > 0 ? box.Height : _h;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        SyncSize(w, h);
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        EnsureText(ctx.TextEngine, tokens);

        DrawingContext dc = ctx.DrawingContext;
        bool hasOrigin = MathF.Abs(box.X) > 0.001f || MathF.Abs(box.Y) > 0.001f;
        if (hasOrigin)
        {
            dc.Save();
            dc.Translate(box.X, box.Y);
        }

        if (IsEffectivelyDisabled)
        {
            dc.PushLayer(new LayerOptions((float)SlideToConfirmMath.DisabledOpacity));
            RenderParts(dc, w, h, tokens);
            dc.PopLayer();
        }
        else
        {
            RenderParts(dc, w, h, tokens);
        }

        if (hasOrigin)
        {
            dc.Restore();
        }
    }

    private void RenderParts(DrawingContext dc, double w, double h, ArcDesignTokens tokens)
    {
        bool full = IsFullMotion;
        double cy = h * 0.5;
        double cx = (h * 0.5) + _pos;
        double scale = Scale;
        bool isDark = tokens.IsDark;

        // Track: retreats from the left, stretches past the end, swells around the thumb.
        double left = _retreat * _travel;
        double right = Math.Max(w + SlideToConfirmMath.TrackStretch(_pos - _travel), left + h);
        BuildOutline(left, right, 0, h * 0.5, cx, _vSwell, SlideToConfirmMath.SwellSigma(scale));
        VectorPath track = OutlineGeometry();

        Color trackFill = _tint <= 0.001
            ? tokens.SurfaceMuted
            : _tint >= 0.999
                ? tokens.Border
                : ArcSpecialParts.LerpColor(tokens.SurfaceMuted, tokens.Border, (float)_tint);

        dc.FillPath(track, trackFill);
        dc.StrokePath(track, tokens.Border, new Stroke(1f));

        // Top-edge inset shadow clipped to the track outline.
        Color insetColor = new(0f, 0f, 0f, isDark ? 56f / 255f : 13f / 255f);
        dc.Save();
        dc.ClipPath(track);
        dc.Translate(0f, 1.5f);
        dc.StrokePath(track, insetColor, new Stroke(3f));
        dc.Restore();

        // Label, drifting right and fading as the thumb moves.
        double progress = _travel > 0 ? _pos / _travel : 0;
        double labelX = ((h + w) * 0.5) + SlideToConfirmMath.LabelDrift(progress);
        if (_vLabel > 0.001 && _labelLayout is not null)
        {
            PaintTextWithOpacity(dc, _labelLayout, labelX - (_labelLayout.Width * 0.5), cy - (_labelLayout.Height * 0.5), _vLabel);
        }

        // The liquid and the label on it (skip hidden resting dot under opaque idle thumb to avoid AA fringe).
        Color fillColor = ResolveFillColor(tokens);
        bool liquidVisible = _pos > 0.1 || _tail > 0.1 || _vHead > Radius + 0.05 || _vDisc < 0.999 || _retreat > 0.001;
        if (liquidVisible)
        {
            VectorPath fill = FillGeometry(left + SlideToConfirmMath.Inset, cy, cx, (h * 0.5) + _tail, full);
            dc.FillPath(fill, fillColor);
            if (_vLabel > 0.001 && _labelOnFillLayout is not null)
            {
                dc.Save();
                dc.ClipPath(fill);
                PaintTextWithOpacity(dc, _labelOnFillLayout, labelX - (_labelOnFillLayout.Width * 0.5), cy - (_labelOnFillLayout.Height * 0.5), _vLabel);
                dc.Restore();
            }
        }

        // Success: the shrunken track fills with the fill color.
        if (_vSuccess > 0.001)
        {
            dc.FillPath(track, ArcSpecialParts.WithAlpha(fillColor, (float)(fillColor.A * _vSuccess)));
        }

        // Pending / confirmed text, right-aligned to the retreating edge.
        if (_vStatus > 0.001 && _statusLayout is not null)
        {
            PaintTextWithOpacity(
                dc,
                _statusLayout,
                left - SlideToConfirmMath.StatusGap - _statusLayout.Width,
                cy - (_statusLayout.Height * 0.5),
                _vStatus);
        }

        // Thumb disc with double drop shadow.
        if (_vDisc > 0.001)
        {
            var discRect = new Rect(
                (float)(cx - _vRx),
                (float)(cy - _vRy),
                (float)(_vRx * 2.0),
                (float)(_vRy * 2.0));
            var corner = new Size((float)_vRx, (float)_vRy);
            var discRound = new RoundRect(discRect, corner, corner, corner, corner);
            var shadow1 = new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, isDark ? 0x73 / 255f : 0x29 / 255f));
            var shadow2 = new BoxShadow(0f, 3f, 7f, 0f, new Color(0f, 0f, 0f, isDark ? 0x4D / 255f : 0x1A / 255f));

            bool layered = _vDisc < 0.999;
            if (layered)
            {
                dc.PushLayer(new LayerOptions((float)_vDisc));
            }
            dc.DrawBoxShadow(discRound, shadow1);
            dc.DrawBoxShadow(discRound, shadow2);
            dc.FillRoundRect(discRound, tokens.ControlThumb);
            if (layered)
            {
                dc.PopLayer();
            }
        }

        Color thumbInk = isDark ? tokens.Background : tokens.Foreground;
        Color onFillColor = ResolveOnFillColor(tokens);

        // Spinner arc (28% arc, radius 9px, 60% max opacity).
        if (_vSpinner > 0.001)
        {
            Color spinnerColor = ArcSpecialParts.WithAlpha(thumbInk, (float)(thumbInk.A * _vSpinner * 0.6));
            dc.StrokePath(SpinnerGeometry(cx, cy, full ? _spinAngle : 0), spinnerColor, new Stroke(2.25f, StrokeCap.Round));
        }

        // Chevron / Check morphing glyph (3-point polyline).
        if (_vInk > 0.001)
        {
            Color inkColor = ArcSpecialParts.WithAlpha(thumbInk, (float)(thumbInk.A * _vInk));
            dc.StrokePath(GlyphGeometry(cx, cy, _vMorph), inkColor, new Stroke(2.25f, StrokeCap.Round, StrokeJoin.Round));
        }
        if (_vCheck > 0.001)
        {
            Color checkColor = ArcSpecialParts.WithAlpha(onFillColor, (float)(onFillColor.A * _vCheck));
            dc.StrokePath(GlyphGeometry(cx, cy, _vMorph), checkColor, new Stroke(2.25f, StrokeCap.Round, StrokeJoin.Round));
        }

        // Keyboard focus: a capsule ring 2 px outside the control (inflated 3 px with 2 px centered stroke).
        if (_focused && _focusVisible)
        {
            var ring = new Rect(0f, 0f, (float)w, (float)h).Inflate(3f);
            dc.StrokeRoundRect(new RoundRect(ring, (float)(h * 0.5) + 3f), tokens.FocusRing, new Stroke(2f));
        }
    }

    private static void PaintTextWithOpacity(DrawingContext dc, TextLayout layout, double x, double y, double opacity)
    {
        if (opacity <= 0.001) return;
        bool layered = opacity < 0.999;
        if (layered)
        {
            dc.PushLayer(new LayerOptions((float)opacity));
        }
        layout.Paint(dc, new Point((float)x, (float)y));
        if (layered)
        {
            dc.PopLayer();
        }
    }

    /// <summary>
    /// Fills <see cref="_outline"/> with the capsule [<paramref name="left"/>, <paramref name="right"/>] x 2*hh,
    /// clockwise from the top-left, each point pushed out along its normal by the swell bell around <paramref name="cx"/>.
    /// </summary>
    internal void BuildOutline(double left, double right, double top, double hh, double cx, double amp, double sigma)
    {
        _outlineCount = 0;
        double cy = top + hh;
        double a = left + hh;
        double b = Math.Max(a, right - hh);
        int straight = Math.Max(1, (int)Math.Ceiling((b - a) / 4));
        for (int i = 0; i < straight; i++)
        {
            double x = a + ((b - a) * i / straight);
            Add(x, cy - hh, 0, -1);
        }
        for (int i = 0; i < CapSteps; i++)
        {
            double t = -Math.PI / 2 + (Math.PI * i / CapSteps);
            double nx = Math.Cos(t);
            double ny = Math.Sin(t);
            Add(b + (hh * nx), cy + (hh * ny), nx, ny);
        }
        for (int i = 0; i < straight; i++)
        {
            double x = b - ((b - a) * i / straight);
            Add(x, cy + hh, 0, 1);
        }
        for (int i = 0; i < CapSteps; i++)
        {
            double t = (Math.PI / 2) + (Math.PI * i / CapSteps);
            double nx = Math.Cos(t);
            double ny = Math.Sin(t);
            Add(a + (hh * nx), cy + (hh * ny), nx, ny);
        }

        void Add(double x, double y, double nx, double ny)
        {
            if (_outlineCount == _outline.Length)
            {
                Array.Resize(ref _outline, _outline.Length * 2);
            }
            double d = amp > 0.001 ? amp * Math.Exp(-((x - cx) * (x - cx)) / (2 * sigma * sigma)) : 0;
            _outline[_outlineCount++] = new Point((float)(x + (nx * d)), (float)(y + (ny * d)));
        }
    }

    /// <summary>The number of points of the last outline (tests).</summary>
    internal int OutlineCount => _outlineCount;

    /// <summary>The topmost point of the last outline within +/-<paramref name="reach"/> of <paramref name="x"/> (tests).</summary>
    internal double OutlineTopNear(double x, double reach)
    {
        double top = double.PositiveInfinity;
        for (int i = 0; i < _outlineCount; i++)
        {
            if (Math.Abs(_outline[i].X - x) <= reach)
            {
                top = Math.Min(top, _outline[i].Y);
            }
        }
        return top;
    }

    private VectorPath OutlineGeometry()
    {
        var pb = new PathBuilder { FillRule = FillRule.NonZero };
        if (_outlineCount == 0)
        {
            return pb.ToPath();
        }
        pb.MoveTo(_outline[0]);
        for (int i = 1; i < _outlineCount; i++)
        {
            pb.LineTo(_outline[i]);
        }
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// The liquid: a capsule from <paramref name="x0"/> to the tail (radius = the thumb's), a swollen head at the tail
    /// that blends into the body over 50 px, and the neck from the tail to the thumb that thins as they pull apart. One
    /// geometry, all figures clockwise, so it fills as their union.
    /// </summary>
    private VectorPath FillGeometry(double x0, double cy, double thumbX, double tailX, bool full)
    {
        double r0 = Radius;
        double head = _vHead;
        var pb = new PathBuilder { FillRule = FillRule.NonZero };
        double a = x0 + r0;
        double b = Math.Max(a, tailX);
        AddCapsule(pb, a, b, cy, r0);

        if (head > r0 + 0.05)
        {
            AddCapsule(pb, tailX, tailX, cy, head);
            double span = 50 * Scale;
            double from = Math.Max(a, tailX - span);
            if (tailX - from > 1)
            {
                const int n = 16;
                pb.MoveTo((float)from, (float)(cy - SwellHalf(from)));
                for (int i = 1; i <= n; i++)
                {
                    double x = from + ((tailX - from) * i / n);
                    pb.LineTo((float)x, (float)(cy - SwellHalf(x)));
                }
                for (int i = n; i >= 0; i--)
                {
                    double x = from + ((tailX - from) * i / n);
                    pb.LineTo((float)x, (float)(cy + SwellHalf(x)));
                }
                pb.Close();
            }

            double SwellHalf(double x)
            {
                double t = Math.Clamp((x - (tailX - span)) / span, 0, 1);
                return r0 + ((head - r0) * t * t * (3 - (2 * t)));
            }
        }

        double gap = Math.Abs(thumbX - tailX);
        if (full && gap > 0.5)
        {
            bool thumbOnRight = thumbX >= tailX;
            double from = thumbOnRight ? tailX : thumbX;
            double thumbEndR = Math.Max(2.0, Math.Min(r0, _vRy - 0.5));
            double startR = thumbOnRight ? r0 : thumbEndR;
            double endR = thumbOnRight ? thumbEndR : r0;
            double waist = Math.Min(SlideToConfirmMath.NeckWaist(gap, r0), Math.Min(startR, endR));
            int n = Math.Clamp((int)(gap / 3), 6, 48);
            pb.MoveTo((float)from, (float)(cy - Neck(0)));
            for (int i = 1; i <= n; i++)
            {
                double u = (double)i / n;
                pb.LineTo((float)(from + (gap * u)), (float)(cy - Neck(u)));
            }
            for (int i = n; i >= 0; i--)
            {
                double u = (double)i / n;
                pb.LineTo((float)(from + (gap * u)), (float)(cy + Neck(u)));
            }
            pb.Close();

            double Neck(double u)
            {
                double baseR = startR + ((endR - startR) * u);
                return baseR - ((baseR - waist) * Math.Sin(Math.PI * u));
            }
        }

        return pb.ToPath();
    }

    /// <summary>A clockwise capsule between circle centres <paramref name="a"/> and <paramref name="b"/> (a circle when equal).</summary>
    private static void AddCapsule(PathBuilder pb, double a, double b, double cy, double r)
    {
        float fa = (float)a;
        float fb = (float)b;
        float fcy = (float)cy;
        float fr = (float)r;
        pb.MoveTo(fa, fcy - fr);
        if (fb > fa)
        {
            pb.LineTo(fb, fcy - fr);
        }
        pb.AddArc(new Point(fb, fcy), fr, fr, -MathF.PI * 0.5f, MathF.PI, connect: true);
        if (fb > fa)
        {
            pb.LineTo(fa, fcy + fr);
        }
        pb.AddArc(new Point(fa, fcy), fr, fr, MathF.PI * 0.5f, MathF.PI, connect: true);
        pb.Close();
    }

    private static VectorPath SpinnerGeometry(double cx, double cy, double angle)
    {
        const float r = 9f;
        // A 28% arc (about 101 deg), rotating clockwise.
        float start = (float)((angle - 90.0) * Math.PI / 180.0);
        float sweep = (float)(0.28 * 2.0 * Math.PI);
        var pb = new PathBuilder();
        pb.AddArc(new Point((float)cx, (float)cy), r, r, start, sweep, connect: false);
        return pb.ToPath();
    }

    private static VectorPath GlyphGeometry(double cx, double cy, double morph)
    {
        var pb = new PathBuilder();
        for (int i = 0; i < 3; i++)
        {
            var (ax, ay) = SlideToConfirmMath.Chevron[i];
            var (bx, by) = SlideToConfirmMath.Check[i];
            var p = new Point((float)(cx + ax + ((bx - ax) * morph)), (float)(cy + ay + ((by - ay) * morph)));
            if (i == 0)
            {
                pb.MoveTo(p);
            }
            else
            {
                pb.LineTo(p);
            }
        }
        return pb.ToPath();
    }
}
