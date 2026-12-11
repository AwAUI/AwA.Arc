using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.
/// Settles cleanly to <see cref="Target"/> with zero residual drift or idle timers.
/// </summary>
internal struct ConnectorSpringScalar
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.002)
    {
        if (!_initialized)
        {
            _initialized = true;
            if (!animate)
            {
                Jump(target);
                return;
            }
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.01)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.002, double restVelocity = 0.01)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Cubic easing helpers matching ArcMotion standard &amp; exit curves.</summary>
internal static class ConnectorEasing
{
    public static double Standard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // cubic-bezier(0.2, 0, 0, 1) approximation via Hermite / exact Newton solve
        return CubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    public static double Exit(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.4, 0.0, 1.0, 1.0);
    }

    public static double EaseOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double u = 1.0 - t;
        return 1.0 - u * u * u;
    }

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double u = 1.0 - t;
            double cx = 3.0 * u * u * t * x1 + 3.0 * u * t * t * x2 + t * t * t;
            double dx = 3.0 * u * u * x1 + 6.0 * u * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (cx - x) / dx, 0.0, 1.0);
        }
        double u2 = 1.0 - t;
        return 3.0 * u2 * u2 * t * y1 + 3.0 * u2 * t * t * y2 + t * t * t;
    }
}

/// <summary>
/// Retained 2 px progress hairline along the bottom edge of a connecting row (1:1 port of <c>TKCode.Arc.ConnectorSetupHairline</c>).
/// Eases 240 ms on standard curve between steps, tracks linearly over 120 ms per report while syncing,
/// fills to 100 % then fades out on completion, or fades out immediately on cancel/failure.
/// Reduced &amp; Off motion jump immediately. Zero DOM rebuilds per frame.
/// </summary>
internal sealed class ConnectorHairlineEngine
{
    private double _value;
    private double _valueFrom;
    private double _valueTarget;
    private double _valueElapsed;
    private double _valueDuration;
    private bool _valueLinear;
    private bool _valueAnimating;

    private double _opacity;
    private double _opacityFrom;
    private double _opacityTarget;
    private double _opacityElapsed;
    private double _opacityDuration;
    private bool _opacityAnimating;

    private double _logicalTarget;
    private bool _pendingFadeOutAfterFill;

    public double DisplayedValue => _value;
    public double Target => _logicalTarget;
    public double DisplayedOpacity => _opacity;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_valueAnimating || _opacityAnimating || _pendingFadeOutAfterFill);

    public void MoveTo(double value, bool tracking, ArcMotionLevel level)
    {
        value = Math.Clamp(value, 0.0, 1.0);
        _logicalTarget = value;
        _pendingFadeOutAfterFill = false;

        bool full = level == ArcMotionLevel.Full;
        if (_opacityTarget < 1.0)
        {
            if (full)
            {
                _opacityFrom = _opacity;
                _opacityTarget = 1.0;
                _opacityElapsed = 0.0;
                _opacityDuration = ConnectorSetupTokens.HairlineFadeInSeconds;
                _opacityAnimating = true;
            }
            else
            {
                _opacity = 1.0;
                _opacityTarget = 1.0;
                _opacityAnimating = false;
            }
        }

        if (!full || value < _value)
        {
            _value = value;
            _valueTarget = value;
            _valueAnimating = false;
            return;
        }

        _valueFrom = _value;
        _valueTarget = value;
        _valueElapsed = 0.0;
        _valueLinear = tracking;
        _valueDuration = tracking
            ? ConnectorSetupTokens.HairlineTrackSeconds
            : ConnectorSetupTokens.HairlineStepSeconds;
        _valueAnimating = Math.Abs(_valueTarget - _valueFrom) > 0.0005;
    }

    public void Finish(bool complete, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _logicalTarget = 0.0;
            _value = 0.0;
            _valueTarget = 0.0;
            _valueAnimating = false;
            _opacity = 0.0;
            _opacityTarget = 0.0;
            _opacityAnimating = false;
            _pendingFadeOutAfterFill = false;
            return;
        }

        if (complete)
        {
            _logicalTarget = 1.0;
            _valueFrom = _value;
            _valueTarget = 1.0;
            _valueElapsed = 0.0;
            _valueLinear = false;
            _valueDuration = ConnectorSetupTokens.HairlineCompleteFillSeconds;
            _valueAnimating = true;
            _pendingFadeOutAfterFill = true;
        }
        else
        {
            _logicalTarget = 0.0;
            _pendingFadeOutAfterFill = false;
            BeginFadeOut();
        }
    }

    private void BeginFadeOut()
    {
        _logicalTarget = 0.0;
        _opacityFrom = _opacity;
        _opacityTarget = 0.0;
        _opacityElapsed = 0.0;
        _opacityDuration = ConnectorSetupTokens.HairlineFadeOutSeconds;
        _opacityAnimating = _opacity > 0.001;
        if (!_opacityAnimating)
        {
            _value = 0.0;
            _valueTarget = 0.0;
            _valueAnimating = false;
        }
    }

    public void Snap()
    {
        _value = _logicalTarget;
        _valueTarget = _logicalTarget;
        _valueAnimating = false;
        _pendingFadeOutAfterFill = false;
        _opacity = _logicalTarget > 0.0 ? 1.0 : 0.0;
        _opacityTarget = _opacity;
        _opacityAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_valueAnimating || _opacityAnimating || _pendingFadeOutAfterFill)
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = false;

        if (_valueAnimating)
        {
            _valueElapsed += dt;
            double p = _valueDuration <= 0.0 ? 1.0 : Math.Clamp(_valueElapsed / _valueDuration, 0.0, 1.0);
            double eased = _valueLinear ? p : ConnectorEasing.Standard(p);
            _value = _valueFrom + (_valueTarget - _valueFrom) * eased;
            dirty = true;
            if (p >= 1.0)
            {
                _value = _valueTarget;
                _valueAnimating = false;
                if (_pendingFadeOutAfterFill)
                {
                    _pendingFadeOutAfterFill = false;
                    BeginFadeOut();
                }
            }
        }

        if (_opacityAnimating)
        {
            _opacityElapsed += dt;
            double p = _opacityDuration <= 0.0 ? 1.0 : Math.Clamp(_opacityElapsed / _opacityDuration, 0.0, 1.0);
            double eased = _opacityTarget > _opacityFrom ? ConnectorEasing.Standard(p) : ConnectorEasing.Exit(p);
            _opacity = _opacityFrom + (_opacityTarget - _opacityFrom) * eased;
            dirty = true;
            if (p >= 1.0)
            {
                _opacity = _opacityTarget;
                _opacityAnimating = false;
                if (_opacity <= 0.001 && _logicalTarget <= 0.001)
                {
                    _value = 0.0;
                    _valueTarget = 0.0;
                }
            }
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (_value <= 0.001 || _opacity <= 0.001 || bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }
        float w = bounds.Width * (float)Math.Clamp(_value, 0.0, 1.0);
        if (w <= 0.25f) return;
        Color fill = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * (float)Math.Clamp(_opacity, 0.0, 1.0));
        dc.FillRect(new Rect(0f, 0f, w, bounds.Height), fill);
    }
}

/// <summary>
/// Retained 16 px status-line engine for one <see cref="ConnectorSetup"/> row.
/// Renders Idle description, Redirecting / Authorizing with inline spinner arc, Syncing with right-aligned tabular count
/// in reserved width (so digits grow leftward and noun never moves), Connected detail, Disconnecting, and Failed with
/// 13 px <c>CircleAlert</c> glyph in Danger. Crossfades outgoing (100 ms) and incoming (160 ms + 2 px rise) in Full motion.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class ConnectorStatusLineEngine
{
    private static readonly VectorPath s_spinnerRing = BuildCirclePath(new Point(6f, 6f), 4.5f, 20);
    private static readonly VectorPath s_spinnerArc = BuildQuarterArc(new Point(6f, 6f), 4.5f, 10);
    private static readonly Stroke s_spinnerStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private sealed class Slot
    {
        public string Key = string.Empty;
        public ConnectorPhase Phase;
        public string Text = string.Empty;
        public string SyncPrefix = string.Empty;
        public string SyncCountText = string.Empty;
        public string SyncReserveText = string.Empty;
        public string SyncNounText = string.Empty;
        public double Opacity = 1.0;
        public double Elapsed;
        public double Duration;
        public bool Leaving;
    }

    private Slot? _current;
    private readonly List<Slot> _leaving = new(2);
    private double _spinAngle;
    private double _pulsePhase;

    public string CurrentText => _current?.Text ?? string.Empty;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_leaving.Count > 0) return true;
        if (_current is { } cur && cur.Elapsed < cur.Duration) return true;
        if (_current is { Phase: ConnectorPhase.Redirecting or ConnectorPhase.Authorizing or ConnectorPhase.Syncing or ConnectorPhase.Disconnecting })
        {
            return true;
        }
        return false;
    }

    public bool Configure(
        string key,
        ConnectorPhase phase,
        string text,
        string syncPrefix,
        string syncCountText,
        string syncReserveText,
        string syncNounText,
        ArcMotionLevel level,
        bool animate)
    {
        if (_current is not null && string.Equals(_current.Key, key, StringComparison.Ordinal))
        {
            bool changed = !string.Equals(_current.Text, text, StringComparison.Ordinal)
                || !string.Equals(_current.SyncCountText, syncCountText, StringComparison.Ordinal)
                || !string.Equals(_current.SyncReserveText, syncReserveText, StringComparison.Ordinal)
                || !string.Equals(_current.SyncNounText, syncNounText, StringComparison.Ordinal);
            _current.Text = text;
            _current.SyncPrefix = syncPrefix;
            _current.SyncCountText = syncCountText;
            _current.SyncReserveText = syncReserveText;
            _current.SyncNounText = syncNounText;
            return changed;
        }

        if (_current is null || !animate || level != ArcMotionLevel.Full)
        {
            _leaving.Clear();
            _current = new Slot
            {
                Key = key,
                Phase = phase,
                Text = text,
                SyncPrefix = syncPrefix,
                SyncCountText = syncCountText,
                SyncReserveText = syncReserveText,
                SyncNounText = syncNounText,
                Opacity = 1.0,
                Elapsed = 1.0,
                Duration = 0.0,
            };
            return true;
        }

        // Crossfade: old out in 100 ms, new in over 160 ms rising 2 px.
        var old = _current;
        old.Leaving = true;
        old.Elapsed = 0.0;
        old.Duration = ConnectorSetupTokens.SwapOutSeconds;
        _leaving.Add(old);

        _current = new Slot
        {
            Key = key,
            Phase = phase,
            Text = text,
            SyncPrefix = syncPrefix,
            SyncCountText = syncCountText,
            SyncReserveText = syncReserveText,
            SyncNounText = syncNounText,
            Opacity = 0.0,
            Elapsed = 0.0,
            Duration = ConnectorSetupTokens.SwapInSeconds,
        };
        return true;
    }

    public void Snap()
    {
        _leaving.Clear();
        if (_current is not null)
        {
            _current.Opacity = 1.0;
            _current.Elapsed = _current.Duration;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _leaving.Count > 0 || (_current is { } c && c.Elapsed < c.Duration);
            Snap();
            return had;
        }

        bool dirty = false;

        if (_current is { Phase: ConnectorPhase.Redirecting or ConnectorPhase.Authorizing or ConnectorPhase.Syncing or ConnectorPhase.Disconnecting })
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + ConnectorSetupTokens.SpinnerDegreesPerSecond * dt) % 360.0;
                dirty = true;
            }
            else
            {
                _pulsePhase += dt;
                dirty = true;
            }
        }

        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            var s = _leaving[i];
            s.Elapsed += dt;
            double p = s.Duration <= 0.0 ? 1.0 : Math.Clamp(s.Elapsed / s.Duration, 0.0, 1.0);
            s.Opacity = 1.0 - ConnectorEasing.Exit(p);
            dirty = true;
            if (p >= 1.0)
            {
                _leaving.RemoveAt(i);
            }
        }

        if (_current is { } cur && cur.Duration > 0.0 && cur.Elapsed < cur.Duration)
        {
            cur.Elapsed += dt;
            double p = Math.Clamp(cur.Elapsed / cur.Duration, 0.0, 1.0);
            cur.Opacity = ConnectorEasing.Standard(p);
            dirty = true;
            if (p >= 1.0)
            {
                cur.Opacity = 1.0;
            }
        }

        return dirty;
    }

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    public void Paint(DrawingContext dc, TextEngine? textEngine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level, ConnectorIconCache iconCache)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f || textEngine is null)
        {
            return;
        }

        for (int i = 0; i < _leaving.Count; i++)
        {
            PaintSlot(dc, textEngine, bounds, tokens, level, iconCache, _leaving[i], isEntering: false);
        }
        if (_current is not null)
        {
            PaintSlot(dc, textEngine, bounds, tokens, level, iconCache, _current, isEntering: true);
        }
    }

    private void PaintSlot(
        DrawingContext dc,
        TextEngine textEngine,
        Size bounds,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        ConnectorIconCache iconCache,
        Slot slot,
        bool isEntering)
    {
        float alpha = (float)Math.Clamp(slot.Opacity, 0.0, 1.0);
        if (alpha <= 0.005f) return;

        float yOffset = 0f;
        if (isEntering && slot.Duration > 0.0 && slot.Elapsed < slot.Duration && level == ArcMotionLevel.Full)
        {
            double p = Math.Clamp(slot.Elapsed / slot.Duration, 0.0, 1.0);
            yOffset = (float)((1.0 - ConnectorEasing.Standard(p)) * ConnectorSetupTokens.SwapRisePx);
        }

        dc.Save();
        if (MathF.Abs(yOffset) > 0.05f)
        {
            dc.Translate(0f, yOffset);
        }

        float x = 0f;
        Color baseColor = slot.Phase == ConnectorPhase.Failed ? tokens.Danger : tokens.TextSecondary;
        Color textColor = ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * alpha);
        var textPaint = new AwAUI.Graphics.Paint(textColor);

        // Leading status glyph for Failed (CircleAlert) or Busy (12px spinner)
        if (slot.Phase == ConnectorPhase.Failed)
        {
            float gs = ConnectorSetupTokens.StatusGlyphSize;
            float gy = (bounds.Height - gs) * 0.5f;
            iconCache.Draw(dc, ArcIcons.CircleAlert, new Rect(0f, gy, gs, gs), textColor);
            x = gs + 4f;
        }
        else if (slot.Phase is ConnectorPhase.Redirecting or ConnectorPhase.Authorizing or ConnectorPhase.Syncing or ConnectorPhase.Disconnecting)
        {
            float sy = (bounds.Height - 12f) * 0.5f;
            PaintInlineSpinner(dc, tokens, level, alpha, 0f, sy);
            x = 16f;
        }

        var style = new TextStyle
        {
            FontFamilies = ConnectorMark.UiFonts,
            FontSize = ConnectorSetupTokens.StatusFontSize,
            LineHeight = new LineHeight(new PixelLineHeight(ConnectorSetupTokens.StatusLineHeight)),
            FontWeight = FontWeight.Normal,
            Color = textColor,
        };

        if (slot.Phase == ConnectorPhase.Syncing)
        {
            var plainPara = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            var tabularStyle = new TextStyle
            {
                FontFamilies = ConnectorMark.UiFonts,
                FontSize = ConnectorSetupTokens.StatusFontSize,
                LineHeight = new LineHeight(new PixelLineHeight(ConnectorSetupTokens.StatusLineHeight)),
                FontWeight = FontWeight.Normal,
                Color = textColor,
                Features = s_tabular,
            };
            var tabularPara = new ParagraphStyle
            {
                TextStyle = tabularStyle,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };

            // "Syncing " + right-aligned tabular count in reserved width + " noun"
            var prefixLayout = textEngine.CreateLayout(slot.SyncPrefix, plainPara, float.PositiveInfinity);
            float ty = (bounds.Height - prefixLayout.Height) * 0.5f;
            prefixLayout.Paint(dc, new Point(x, ty), textPaint);
            x += prefixLayout.Width;

            var reserveLayout = textEngine.CreateLayout(slot.SyncReserveText, tabularPara, float.PositiveInfinity);
            var countLayout = textEngine.CreateLayout(slot.SyncCountText, tabularPara, float.PositiveInfinity);
            float cellWidth = MathF.Max(reserveLayout.Width, countLayout.Width);
            float countX = x + (cellWidth - countLayout.Width);
            countLayout.Paint(dc, new Point(countX, ty), textPaint);
            x += cellWidth;

            float rem = MathF.Max(0f, bounds.Width - x);
            if (rem > 4f)
            {
                var nounPara = new ParagraphStyle
                {
                    TextStyle = style,
                    MaxLines = 1,
                    Ellipsis = ParagraphStyle.HorizontalEllipsis,
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                var nounLayout = textEngine.CreateLayout(slot.SyncNounText, nounPara, rem);
                nounLayout.Paint(dc, new Point(x, ty), textPaint);
            }
        }
        else
        {
            float rem = MathF.Max(0f, bounds.Width - x);
            if (rem > 4f && !string.IsNullOrEmpty(slot.Text))
            {
                var para = new ParagraphStyle
                {
                    TextStyle = style,
                    MaxLines = 1,
                    Ellipsis = ParagraphStyle.HorizontalEllipsis,
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                var layout = textEngine.CreateLayout(slot.Text, para, rem);
                float ty = (bounds.Height - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(x, ty), textPaint);
            }
        }

        dc.Restore();
    }

    private void PaintInlineSpinner(DrawingContext dc, ArcDesignTokens tokens, ArcMotionLevel level, float alpha, float ox, float oy)
    {
        Color accent = tokens.Accent;
        Color track = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha * 0.25f);
        float arcAlpha = level == ArcMotionLevel.Reduced
            ? alpha * (0.45f + 0.55f * (0.5f + 0.5f * MathF.Sin((float)(_pulsePhase * Math.PI * 1.4))))
            : alpha;

        dc.Save();
        dc.Translate(ox, oy);
        dc.StrokePath(s_spinnerRing, track, s_spinnerStroke);
        dc.Translate(6f, 6f);
        if (level == ArcMotionLevel.Full)
        {
            dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0)));
        }
        dc.Translate(-6f, -6f);
        dc.StrokePath(s_spinnerArc, ArcSpecialAiParts.WithAlpha(accent, accent.A * arcAlpha), s_spinnerStroke);
        dc.Restore();
    }

    private static VectorPath BuildCirclePath(Point c, float r, int segments)
    {
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            float a = (float)(2.0 * Math.PI * i / segments);
            var p = new Point(c.X + r * MathF.Cos(a), c.Y + r * MathF.Sin(a));
            if (i == 0) pb.MoveTo(p);
            else pb.LineTo(p);
        }
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildQuarterArc(Point c, float r, int segments)
    {
        var pb = new PathBuilder();
        const float start = -MathF.PI * 0.5f;
        const float sweep = MathF.PI * 0.65f;
        for (int i = 0; i <= segments; i++)
        {
            float a = start + sweep * i / segments;
            var p = new Point(c.X + r * MathF.Cos(a), c.Y + r * MathF.Sin(a));
            if (i == 0) pb.MoveTo(p);
            else pb.LineTo(p);
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Retained 14 × 14 checkmark glyph with 330 ms stroke draw-in (after 50 ms delay) when a row transitions to Connected.
/// </summary>
internal sealed class ConnectorCheckEngine
{
    private static readonly Point s_p0 = new(2.6f, 7.2f);
    private static readonly Point s_p1 = new(5.7f, 10.3f);
    private static readonly Point s_p2 = new(11.4f, 4.1f);
    private static readonly float s_len1 = MathF.Sqrt((s_p1.X - s_p0.X) * (s_p1.X - s_p0.X) + (s_p1.Y - s_p0.Y) * (s_p1.Y - s_p0.Y));
    private static readonly float s_len2 = MathF.Sqrt((s_p2.X - s_p1.X) * (s_p2.X - s_p1.X) + (s_p2.Y - s_p1.Y) * (s_p2.Y - s_p1.Y));
    private static readonly float s_total = s_len1 + s_len2;
    private static readonly Stroke s_stroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    private double _elapsed = ConnectorSetupTokens.CheckDrawDelaySeconds + ConnectorSetupTokens.CheckDrawInSeconds;
    private bool _drawing;

    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _drawing;

    public void TriggerDrawIn(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return;
        }
        _elapsed = 0.0;
        _drawing = true;
    }

    public void Snap()
    {
        _elapsed = ConnectorSetupTokens.CheckDrawDelaySeconds + ConnectorSetupTokens.CheckDrawInSeconds;
        _drawing = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_drawing) return false;
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += dt;
        if (_elapsed >= ConnectorSetupTokens.CheckDrawDelaySeconds + ConnectorSetupTokens.CheckDrawInSeconds)
        {
            _drawing = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, ArcDesignTokens tokens)
    {
        double progress;
        if (!_drawing)
        {
            progress = 1.0;
        }
        else if (_elapsed <= ConnectorSetupTokens.CheckDrawDelaySeconds)
        {
            progress = 0.0;
        }
        else
        {
            double p = Math.Clamp((_elapsed - ConnectorSetupTokens.CheckDrawDelaySeconds) / ConnectorSetupTokens.CheckDrawInSeconds, 0.0, 1.0);
            progress = ConnectorEasing.Standard(p);
        }

        if (progress <= 0.005) return;
        Color color = tokens.Success;
        float drawn = s_total * (float)progress;

        float t1 = Math.Clamp(drawn / s_len1, 0f, 1f);
        Point end1 = t1 >= 1f
            ? s_p1
            : new Point(s_p0.X + (s_p1.X - s_p0.X) * t1, s_p0.Y + (s_p1.Y - s_p0.Y) * t1);
        dc.DrawLine(s_p0, end1, color, s_stroke);

        if (drawn > s_len1)
        {
            float t2 = Math.Clamp((drawn - s_len1) / s_len2, 0f, 1f);
            Point end2 = t2 >= 1f
                ? s_p2
                : new Point(s_p1.X + (s_p2.X - s_p1.X) * t2, s_p1.Y + (s_p2.Y - s_p1.Y) * t2);
            dc.DrawLine(s_p1, end2, color, s_stroke);
        }
    }
}

/// <summary>
/// Retained 14 × 14 chevron glyph rotating 0° ↔ 180° on <see cref="ConnectorSetupTokens.ChevronSpring"/>.
/// </summary>
internal sealed class ConnectorChevronEngine
{
    private static readonly Stroke s_stroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Point s_left = new(3.5f, 5.25f);
    private static readonly Point s_mid = new(7f, 8.75f);
    private static readonly Point s_right = new(10.5f, 5.25f);

    private ConnectorSpringScalar _angle;
    private bool _expanded;
    private bool _initialized;

    public double Angle => _angle.Value;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _angle.IsAnimating;

    public bool SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _expanded = expanded;
            _angle.Jump(expanded ? 180.0 : 0.0);
            return true;
        }
        if (_expanded == expanded) return false;
        _expanded = expanded;
        _angle.AnimateTo(expanded ? 180.0 : 0.0, ConnectorSetupTokens.ChevronSpring, animate && level == ArcMotionLevel.Full, restDelta: 0.25);
        return true;
    }

    public void Snap() => _angle.Jump(_expanded ? 180.0 : 0.0);

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_angle.IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }
        return _angle.Step(dt, restDelta: 0.25, restVelocity: 0.5);
    }

    public void Paint(DrawingContext dc, ArcDesignTokens tokens)
    {
        dc.Save();
        dc.Translate(7f, 7f);
        if (Math.Abs(_angle.Value) > 0.1)
        {
            dc.Transform(Matrix3x2.CreateRotation((float)(_angle.Value * Math.PI / 180.0)));
        }
        dc.Translate(-7f, -7f);
        Color color = tokens.TextMuted;
        dc.DrawLine(s_left, s_mid, color, s_stroke);
        dc.DrawLine(s_mid, s_right, color, s_stroke);
        dc.Restore();
    }
}

/// <summary>
/// Smooth physical spring height controller for the per-row access details drawer.
/// Drives imperative <c>max-height</c> and <c>opacity</c> overrides with 0 per-frame DOM rebuilds.
/// </summary>
internal sealed class ConnectorHeightEngine
{
    private ConnectorSpringScalar _progress;
    private bool _expanded;
    private bool _initialized;

    public bool IsExpanded => _expanded;
    public double Progress => Math.Clamp(_progress.Value, 0.0, 1.0);
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _progress.IsAnimating;
    public bool IsVisible => _expanded || _progress.Value > 0.005;

    public bool SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _expanded = expanded;
            _progress.Jump(expanded ? 1.0 : 0.0);
            return true;
        }
        if (_expanded == expanded) return false;
        _expanded = expanded;
        _progress.AnimateTo(expanded ? 1.0 : 0.0, ConnectorSetupTokens.PanelSpring, animate && level == ArcMotionLevel.Full, restDelta: 0.003);
        return true;
    }

    public void Snap() => _progress.Jump(_expanded ? 1.0 : 0.0);

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_progress.IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }
        return _progress.Step(dt, restDelta: 0.003, restVelocity: 0.01);
    }
}
