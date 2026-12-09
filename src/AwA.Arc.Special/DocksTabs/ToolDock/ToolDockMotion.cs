using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>Easing curves matching official <c>TKCode.Arc</c> (<c>ToolDockItem.EaseOut</c>, <c>ArcEasings.Standard</c>, <c>ArcEasings.Enter</c>).</summary>
internal enum ToolDockEase : byte
{
    Linear = 0,
    EaseOut = 1,   // cubic-bezier(0, 0, 0.58, 1)
    Standard = 2,  // cubic-bezier(0.2, 0, 0, 1)
    Enter = 3,     // cubic-bezier(0, 0, 0.2, 1)
}

/// <summary>Evaluates CSS cubic-bezier curves accurately with Newton-Raphson refinement.</summary>
internal static class ToolDockEasings
{
    public static double Evaluate(ToolDockEase ease, double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return ease switch
        {
            ToolDockEase.EaseOut => CubicBezier(0.0, 0.0, 0.58, 1.0, t),
            ToolDockEase.Standard => CubicBezier(0.2, 0.0, 0.0, 1.0, t),
            ToolDockEase.Enter => CubicBezier(0.0, 0.0, 0.2, 1.0, t),
            _ => t,
        };
    }

    private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - bx / dx, 0.0, 1.0);
        }
        return SampleBezier(y1, y2, u);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * t * p1 + 3.0 * mt * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * p1 + 6.0 * mt * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}

/// <summary>
/// Single scalar channel that can be driven either by an analytical damped-harmonic <see cref="SpringSpec"/>
/// (with optional delay and velocity handoff) or by a timed cubic-bezier tween. Zero per-frame allocations.
/// </summary>
internal struct ToolDockChannel
{
    private enum Mode : byte { Idle = 0, Spring = 1, Tween = 2 }

    private Mode _mode;
    private SpringSpec _spring;
    private ToolDockEase _ease;
    private double _from;
    private double _elapsed;
    private double _duration;
    private double _delay;

    public double Value;
    public double Velocity;
    public double Target;

    public ToolDockChannel(double initial)
    {
        Value = initial;
        Target = initial;
        Velocity = 0.0;
        _mode = Mode.Idle;
        _spring = default;
        _ease = ToolDockEase.Linear;
        _from = initial;
        _elapsed = 0.0;
        _duration = 0.0;
        _delay = 0.0;
    }

    public readonly bool IsAnimating => _mode != Mode.Idle;

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        _mode = Mode.Idle;
        _delay = 0.0;
        _elapsed = 0.0;
    }

    public void SpringTo(double target, in SpringSpec spec, double delaySeconds = 0.0, double? initialVelocity = null)
    {
        if (initialVelocity.HasValue)
        {
            Velocity = initialVelocity.Value;
        }
        Target = target;
        _spring = spec;
        _delay = Math.Max(0.0, delaySeconds);
        if (_delay <= 0.0 && Math.Abs(Value - target) < 0.0005 && Math.Abs(Velocity) < 0.005)
        {
            Jump(target);
            return;
        }
        _mode = Mode.Spring;
    }

    public void TweenTo(double target, double durationSeconds, ToolDockEase ease, double delaySeconds = 0.0)
    {
        Target = target;
        if (durationSeconds <= 0.0)
        {
            Jump(target);
            return;
        }
        if (Math.Abs(Value - target) < 0.0005 && delaySeconds <= 0.0)
        {
            Jump(target);
            return;
        }
        _from = Value;
        _elapsed = 0.0;
        _duration = durationSeconds;
        _ease = ease;
        _delay = Math.Max(0.0, delaySeconds);
        Velocity = 0.0;
        _mode = Mode.Tween;
    }

    public bool Step(double dt, double restDelta = 0.001, double restSpeed = 0.01)
    {
        if (_mode == Mode.Idle) return false;
        if (dt <= 0.0) return true;

        if (_delay > 0.0)
        {
            if (dt < _delay)
            {
                _delay -= dt;
                return true;
            }
            dt -= _delay;
            _delay = 0.0;
        }

        if (_mode == Mode.Spring)
        {
            double dx = Value - Target;
            var (nextDx, nextV) = SpringSolver.Evaluate(_spring, dx, Velocity, dt);
            Value = Target + nextDx;
            Velocity = nextV;
            if (Math.Abs(nextDx) < restDelta && Math.Abs(nextV) < restSpeed)
            {
                Value = Target;
                Velocity = 0.0;
                _mode = Mode.Idle;
                return false;
            }
            return true;
        }

        _elapsed += dt;
        if (_elapsed >= _duration)
        {
            Value = Target;
            Velocity = 0.0;
            _mode = Mode.Idle;
            return false;
        }
        double p = ToolDockEasings.Evaluate(_ease, _elapsed / _duration);
        double prev = Value;
        Value = _from + (Target - _from) * p;
        Velocity = dt > 1e-6 ? (Value - prev) / dt : 0.0;
        return true;
    }
}

/// <summary>
/// Pure geometry engine for <see cref="ToolDock"/>: bar/slot/tray rectangles, exact <c>TrayInset = 30px</c>
/// placement clamping, dynamic corner/fillet clamping during tray grow/shrink, and the seamless single-path
/// unified bar + filleted tray outline (<see cref="VectorPath"/>).
/// </summary>
internal static class ToolDockGeometry
{
    private const float QuarterKappa = 0.5522847498f;

    public static double SlotPitch => ToolDockMetrics.SlotSize + ToolDockMetrics.SlotSpacing;

    public static Size BarSize(int slotCount, ToolDockOrientation orientation)
    {
        int count = Math.Max(1, slotCount);
        double along = count * ToolDockMetrics.SlotSize
                     + Math.Max(0, count - 1) * ToolDockMetrics.SlotSpacing
                     + 2.0 * ToolDockMetrics.BarPadding;
        double across = ToolDockMetrics.SlotSize + 2.0 * ToolDockMetrics.BarPadding;
        return orientation == ToolDockOrientation.Horizontal
            ? new Size((float)along, (float)across)
            : new Size((float)across, (float)along);
    }

    public static Rect SlotRect(int index, ToolDockOrientation orientation)
    {
        double along = ToolDockMetrics.BarPadding + index * SlotPitch;
        double across = ToolDockMetrics.BarPadding;
        return orientation == ToolDockOrientation.Horizontal
            ? new Rect((float)along, (float)across, (float)ToolDockMetrics.SlotSize, (float)ToolDockMetrics.SlotSize)
            : new Rect((float)across, (float)along, (float)ToolDockMetrics.SlotSize, (float)ToolDockMetrics.SlotSize);
    }

    public static Size TraySize(int memberCount, ToolDockOrientation orientation)
    {
        int count = Math.Max(1, memberCount);
        double along = count * ToolDockMetrics.MemberSize
                     + Math.Max(0, count - 1) * ToolDockMetrics.TraySpacing
                     + 2.0 * ToolDockMetrics.TrayPadding;
        double across = ToolDockMetrics.MemberSize + 2.0 * ToolDockMetrics.TrayPadding;
        return orientation == ToolDockOrientation.Horizontal
            ? new Size((float)along, (float)across)
            : new Size((float)across, (float)along);
    }

    /// <summary>
    /// Computes the tray placement rectangle in bar-local coordinates:
    /// Horizontal: centered over the group slot above the bar (<c>Y = -trayHeight</c>), clamped <see cref="ToolDockMetrics.TrayInset"/> from bar ends.
    /// Vertical: centered beside the group slot to the right of the bar (<c>X = barWidth</c>), clamped <see cref="ToolDockMetrics.TrayInset"/> from bar ends.
    /// </summary>
    public static Rect TrayPlacement(int groupIndex, int memberCount, int slotCount, ToolDockOrientation orientation)
    {
        var bar = BarSize(slotCount, orientation);
        var slot = SlotRect(groupIndex, orientation);
        var tray = TraySize(memberCount, orientation);
        double inset = ToolDockMetrics.TrayInset;

        if (orientation == ToolDockOrientation.Horizontal)
        {
            double x = slot.Center.X - tray.Width * 0.5;
            if (bar.Width - 2.0 * inset < tray.Width)
            {
                x = (bar.Width - tray.Width) * 0.5;
            }
            else
            {
                x = Math.Clamp(x, inset, bar.Width - inset - tray.Width);
            }
            return new Rect((float)x, -tray.Height, tray.Width, tray.Height);
        }
        else
        {
            double y = slot.Center.Y - tray.Height * 0.5;
            if (bar.Height - 2.0 * inset < tray.Height)
            {
                y = (bar.Height - tray.Height) * 0.5;
            }
            else
            {
                y = Math.Clamp(y, inset, bar.Height - inset - tray.Height);
            }
            return new Rect(bar.Width, (float)y, tray.Width, tray.Height);
        }
    }

    public static Rect MemberRect(Rect trayPlacement, int memberIndex, ToolDockOrientation orientation)
    {
        double pitch = ToolDockMetrics.MemberSize + ToolDockMetrics.TraySpacing;
        double offset = ToolDockMetrics.TrayPadding + memberIndex * pitch;
        return orientation == ToolDockOrientation.Horizontal
            ? new Rect(
                (float)(trayPlacement.Left + offset),
                (float)(trayPlacement.Top + ToolDockMetrics.TrayPadding),
                (float)ToolDockMetrics.MemberSize,
                (float)ToolDockMetrics.MemberSize)
            : new Rect(
                (float)(trayPlacement.Left + ToolDockMetrics.TrayPadding),
                (float)(trayPlacement.Top + offset),
                (float)ToolDockMetrics.MemberSize,
                (float)ToolDockMetrics.MemberSize);
    }

    /// <summary>
    /// Clamps an animating tab against the bar's rounded corners and shrinks corner/fillet radii while short
    /// (1:1 port of <c>ToolDockSurface.TryPlaceTab</c>).
    /// <paramref name="tabPos"/> is the leading edge along the bar; <paramref name="tabSpan"/> is its length along the bar;
    /// <paramref name="tabDepth"/> is its protrusion depth out of the bar edge.
    /// </summary>
    public static bool TryPlaceTab(
        Size barSize,
        double barRadius,
        double trayCornerRadius,
        double tabPos,
        double tabSpan,
        double tabDepth,
        ToolDockOrientation orientation,
        out Rect placedTab,
        out double corner,
        out double fillet)
    {
        if (tabDepth <= 0.25 || tabSpan <= 0.5)
        {
            placedTab = default;
            corner = 0;
            fillet = 0;
            return false;
        }

        fillet = Math.Max(0.0, Math.Min(ToolDockMetrics.FilletRadius, tabDepth * ToolDockMetrics.FilletShare));
        double barAlong = orientation == ToolDockOrientation.Horizontal ? barSize.Width : barSize.Height;
        double start = Math.Max(tabPos, barRadius + fillet);
        double end = Math.Min(tabPos + tabSpan, barAlong - barRadius - fillet);
        double clampedSpan = Math.Max(0.0, end - start);

        placedTab = orientation == ToolDockOrientation.Horizontal
            ? new Rect((float)start, (float)-tabDepth, (float)clampedSpan, (float)tabDepth)
            : new Rect(barSize.Width, (float)start, (float)tabDepth, (float)clampedSpan);

        corner = Math.Max(0.0, Math.Min(Math.Min(trayCornerRadius, tabDepth * ToolDockMetrics.CornerShare), clampedSpan * 0.5));
        return clampedSpan > 0.5;
    }

    /// <summary>
    /// Builds the single seamless closed <see cref="VectorPath"/> combining the dock bar and its protruding tray
    /// with inward concave fillets where they meet (1:1 port of <c>ToolDockSurface.BuildOutline</c>).
    /// </summary>
    public static VectorPath BuildUnifiedOutline(
        Size barSize,
        float r,
        Rect tab,
        float corner,
        float fillet,
        ToolDockOrientation orientation)
    {
        float w = barSize.Width;
        float h = barSize.Height;
        float k = QuarterKappa;
        var pb = new PathBuilder();

        if (orientation == ToolDockOrientation.Horizontal)
        {
            float tl = tab.Left;
            float tr = tab.Right;
            float ty = tab.Top; // negative (above y = 0)

            pb.MoveTo(0f, r);
            // Bar top-left (CW)
            QuadArcCW(pb, 0f, r, r, 0f, 0f, r * (1f - k), r * (1f - k), 0f, r);
            // Top bar edge -> left inward fillet (CCW)
            pb.LineTo(tl - fillet, 0f);
            QuadArc(pb, tl - fillet, 0f, tl, -fillet, tl - fillet * (1f - k), 0f, tl, -fillet * (1f - k), fillet);
            // Left tray edge -> tray top-left (CW)
            pb.LineTo(tl, ty + corner);
            QuadArc(pb, tl, ty + corner, tl + corner, ty, tl, ty + corner * (1f - k), tl + corner * (1f - k), ty, corner);
            // Top tray edge -> tray top-right (CW)
            pb.LineTo(tr - corner, ty);
            QuadArc(pb, tr - corner, ty, tr, ty + corner, tr - corner * (1f - k), ty, tr, ty + corner * (1f - k), corner);
            // Right tray edge -> right inward fillet (CCW)
            pb.LineTo(tr, -fillet);
            QuadArc(pb, tr, -fillet, tr + fillet, 0f, tr, -fillet * (1f - k), tr + fillet * (1f - k), 0f, fillet);
            // Top bar edge -> bar top-right (CW)
            pb.LineTo(w - r, 0f);
            QuadArcCW(pb, w - r, 0f, w, r, w - r * (1f - k), 0f, w, r * (1f - k), r);
            // Right bar edge -> bar bottom-right (CW)
            pb.LineTo(w, h - r);
            QuadArcCW(pb, w, h - r, w - r, h, w, h - r * (1f - k), w - r * (1f - k), h, r);
            // Bottom bar edge -> bar bottom-left (CW)
            pb.LineTo(r, h);
            QuadArcCW(pb, r, h, 0f, h - r, r * (1f - k), h, 0f, h - r * (1f - k), r);
            pb.Close();
        }
        else
        {
            float tt = tab.Top;
            float tb = tab.Bottom;
            float tr = tab.Right; // w + tab.Width

            pb.MoveTo(0f, r);
            // Bar top-left (CW)
            QuadArcCW(pb, 0f, r, r, 0f, 0f, r * (1f - k), r * (1f - k), 0f, r);
            // Top bar edge -> bar top-right (CW)
            pb.LineTo(w - r, 0f);
            QuadArcCW(pb, w - r, 0f, w, r, w - r * (1f - k), 0f, w, r * (1f - k), r);
            // Right bar edge -> top inward fillet (CCW)
            pb.LineTo(w, tt - fillet);
            QuadArc(pb, w, tt - fillet, w + fillet, tt, w, tt - fillet * (1f - k), w + fillet * (1f - k), tt, fillet);
            // Top tray edge -> tray top-right (CW)
            pb.LineTo(tr - corner, tt);
            QuadArc(pb, tr - corner, tt, tr, tt + corner, tr - corner * (1f - k), tt, tr, tt + corner * (1f - k), corner);
            // Right tray edge -> tray bottom-right (CW)
            pb.LineTo(tr, tb - corner);
            QuadArc(pb, tr, tb - corner, tr - corner, tb, tr, tb - corner * (1f - k), tr - corner * (1f - k), tb, corner);
            // Bottom tray edge -> bottom inward fillet (CCW)
            pb.LineTo(w + fillet, tb);
            QuadArc(pb, w + fillet, tb, w, tb + fillet, w + fillet * (1f - k), tb, w, tb + fillet * (1f - k), fillet);
            // Right bar edge -> bar bottom-right (CW)
            pb.LineTo(w, h - r);
            QuadArcCW(pb, w, h - r, w - r, h, w, h - r * (1f - k), w - r * (1f - k), h, r);
            // Bottom bar edge -> bar bottom-left (CW)
            pb.LineTo(r, h);
            QuadArcCW(pb, r, h, 0f, h - r, r * (1f - k), h, 0f, h - r * (1f - k), r);
            pb.Close();
        }

        return pb.ToPath();
    }

    private static void QuadArcCW(PathBuilder pb, float sx, float sy, float ex, float ey, float c1x, float c1y, float c2x, float c2y, float radius)
        => QuadArc(pb, sx, sy, ex, ey, c1x, c1y, c2x, c2y, radius);

    private static void QuadArc(PathBuilder pb, float sx, float sy, float ex, float ey, float c1x, float c1y, float c2x, float c2y, float radius)
    {
        if (radius <= 0.01f)
        {
            pb.LineTo(ex, ey);
            return;
        }
        _ = sx;
        _ = sy;
        pb.CubicTo(new Point(c1x, c1y), new Point(c2x, c2y), new Point(ex, ey));
    }
}

/// <summary>Rolling odometer badge state for one slot (matches <c>ToolDockBadge</c>).</summary>
internal sealed class ToolDockBadgeState
{
    private int[] _from = new int[3];
    private int[] _to = new int[3];
    private ToolDockChannel _roll = new(1.0);
    private ToolDockChannel _pop = new(1.0);
    private ToolDockChannel _fade = new(0.0);

    public int Count { get; private set; }
    public int DigitCount { get; private set; }
    public bool IsVisible { get; private set; }

    public double PopScale => _pop.Value;
    public double Opacity => _fade.Value;
    public double RollProgress => _roll.Value;

    public double DigitPosition(int col)
    {
        double p = Math.Clamp(_roll.Value, 0.0, 1.0);
        return _from[col] + (_to[col] - _from[col]) * p;
    }

    public bool SetCount(int next, bool animate, ArcMotionLevel motion)
    {
        next = Math.Max(0, next);
        int was = Count;
        if (next == was && (next == 0 || IsVisible))
        {
            return false;
        }

        Count = next;
        bool allowAnim = animate && motion != ArcMotionLevel.Off;

        if (next > 0)
        {
            string text = next.ToString(CultureInfo.InvariantCulture);
            int cols = text.Length;
            int oldCols = DigitCount;
            var from = new int[cols];
            var to = new int[cols];
            bool rollMoves = false;
            bool shouldRoll = allowAnim && was > 0;
            for (int i = 0; i < cols; i++)
            {
                int oldIdx = i - (cols - oldCols);
                from[i] = shouldRoll && oldIdx >= 0 && oldIdx < oldCols
                    ? (int)Math.Round(DigitPosition(oldIdx))
                    : text[i] - '0';
                to[i] = text[i] - '0';
                rollMoves |= from[i] != to[i];
            }
            _from = from;
            _to = to;
            DigitCount = cols;

            if (shouldRoll && rollMoves)
            {
                _roll.Jump(0.0);
                _roll.SpringTo(1.0, ToolDockMetrics.BadgeRollSpring);
            }
            else
            {
                _roll.Jump(1.0);
            }

            if (was == 0 || !IsVisible)
            {
                IsVisible = true;
                if (!allowAnim)
                {
                    _pop.Jump(1.0);
                    _fade.Jump(1.0);
                    return false;
                }
                _pop.Jump(motion == ArcMotionLevel.Full ? 0.5 : 1.0);
                _fade.Jump(0.0);
                if (motion == ArcMotionLevel.Full)
                {
                    _pop.SpringTo(1.0, ToolDockMetrics.EnterSpring);
                }
                _fade.TweenTo(1.0, ToolDockMetrics.BadgeFadeSeconds, ToolDockEase.EaseOut);
                return true;
            }
            return _roll.IsAnimating;
        }

        if (was == 0)
        {
            IsVisible = false;
            return false;
        }

        if (!allowAnim)
        {
            _fade.Jump(0.0);
            _pop.Jump(1.0);
            IsVisible = false;
            return false;
        }

        if (motion == ArcMotionLevel.Full)
        {
            _pop.TweenTo(0.5, ToolDockMetrics.BadgeFadeSeconds, ToolDockEase.EaseOut);
        }
        _fade.TweenTo(0.0, ToolDockMetrics.BadgeFadeSeconds, ToolDockEase.EaseOut);
        return true;
    }

    public bool Step(double dt)
    {
        bool active = _roll.Step(dt, 0.001, 0.01);
        active |= _pop.Step(dt, 0.001, 0.01);
        active |= _fade.Step(dt, 0.001, 0.01);
        if (Count == 0 && !_fade.IsAnimating && _fade.Value <= 0.001)
        {
            IsVisible = false;
        }
        return active;
    }
}

/// <summary>Dual-layer blur+scale crossfade state for a slot's glyph (matches <c>ToolDockGlyph</c>).</summary>
internal sealed class ToolDockGlyphState
{
    public SvgDocument? FrontGlyph;
    public SvgDocument? BackGlyph;
    public ToolDockChannel FrontOpacity = new(1.0);
    public ToolDockChannel FrontMorph = new(0.0);
    public ToolDockChannel BackOpacity = new(0.0);
    public ToolDockChannel BackMorph = new(0.0);

    public bool Show(SvgDocument? glyph, bool animate, ArcMotionLevel motion)
    {
        if (ReferenceEquals(FrontGlyph, glyph))
        {
            return false;
        }
        if (!animate || motion == ArcMotionLevel.Off || FrontGlyph is null)
        {
            FrontGlyph = glyph;
            BackGlyph = null;
            FrontOpacity.Jump(1.0);
            FrontMorph.Jump(0.0);
            BackOpacity.Jump(0.0);
            BackMorph.Jump(0.0);
            return false;
        }

        BackGlyph = FrontGlyph;
        BackOpacity.Jump(FrontOpacity.Value);
        BackMorph.Jump(FrontMorph.Value);
        FrontGlyph = glyph;

        bool full = motion == ArcMotionLevel.Full;
        BackOpacity.TweenTo(0.0, ToolDockMetrics.GlyphOutSeconds, ToolDockEase.EaseOut);
        if (full)
        {
            BackMorph.TweenTo(1.0, ToolDockMetrics.GlyphOutSeconds, ToolDockEase.EaseOut);
            FrontMorph.Jump(1.0);
            FrontMorph.SpringTo(0.0, ToolDockMetrics.EnterSpring);
        }
        else
        {
            BackMorph.Jump(0.0);
            FrontMorph.Jump(0.0);
        }
        FrontOpacity.Jump(0.0);
        FrontOpacity.TweenTo(1.0, full ? ToolDockMetrics.GlyphInSeconds : ToolDockMetrics.GlyphOutSeconds, ToolDockEase.EaseOut);
        return true;
    }

    public bool Step(double dt)
    {
        bool active = FrontOpacity.Step(dt);
        active |= FrontMorph.Step(dt);
        active |= BackOpacity.Step(dt);
        active |= BackMorph.Step(dt);
        if (BackOpacity.Value <= 0.001 && !BackOpacity.IsAnimating)
        {
            BackGlyph = null;
        }
        return active;
    }
}

/// <summary>Runtime animation state for a single dock slot.</summary>
internal sealed class ToolDockSlotState
{
    public ToolDockItem Item;
    public ToolDockGlyphState Glyph = new();
    public ToolDockBadgeState Badge = new();
    public ToolDockChannel Press = new(1.0);
    public ToolDockChannel Lift = new(1.0);
    public ToolDockChannel Offset = new(0.0);
    public ToolDockChannel Hover = new(0.0);
    public ToolDockChannel SelectedMix = new(0.0);
    public bool IsHovered;
    public bool IsPressed;
    public bool IsDragged;

    public ToolDockSlotState(ToolDockItem item)
    {
        Item = item;
    }

    public bool Step(double dt)
    {
        bool active = Glyph.Step(dt);
        active |= Badge.Step(dt);
        active |= Press.Step(dt, 0.0005, 0.005);
        active |= Lift.Step(dt, 0.0005, 0.005);
        active |= Offset.Step(dt, 0.1, 0.5);
        active |= Hover.Step(dt, 0.002, 0.01);
        active |= SelectedMix.Step(dt, 0.002, 0.01);
        return active;
    }
}

/// <summary>Runtime animation state for one member button inside an open group tray.</summary>
internal sealed class ToolDockTrayMemberState
{
    public ToolDockItem Member;
    public ToolDockChannel EntryOpacity = new(1.0);
    public ToolDockChannel EntryScale = new(1.0);
    public ToolDockChannel EntryRise = new(0.0);
    public ToolDockChannel Hover = new(0.0);
    public ToolDockChannel Press = new(1.0);
    public bool IsHovered;
    public bool IsPressed;
    public bool IsSelected;

    public ToolDockTrayMemberState(ToolDockItem member)
    {
        Member = member;
    }

    public bool Step(double dt)
    {
        bool active = EntryOpacity.Step(dt, 0.001, 0.01);
        active |= EntryScale.Step(dt, 0.0005, 0.005);
        active |= EntryRise.Step(dt, 0.05, 0.2);
        active |= Hover.Step(dt, 0.002, 0.01);
        active |= Press.Step(dt, 0.001, 0.01);
        return active;
    }
}

/// <summary>One text+shortcut layer inside the floating label (two layers crossfade with 2px blur).</summary>
internal sealed class ToolDockLabelLayer
{
    public string Text = "";
    public string? Shortcut;
    public TextLayout? TextLayout;
    public TextLayout? ShortcutLayout;
    public TextEngine? CachedEngine;
    public double ContentWidth;
    public double ContentHeight;
    public double ShortcutWidth;
    public ToolDockChannel Opacity = new(0.0);
    public bool UseBlur;

    public void SetContent(string text, string? shortcut)
    {
        shortcut = string.IsNullOrEmpty(shortcut) ? null : shortcut;
        if (string.Equals(Text, text, StringComparison.Ordinal) && string.Equals(Shortcut, shortcut, StringComparison.Ordinal))
        {
            return;
        }
        Text = text;
        Shortcut = shortcut;
        TextLayout = null;
        ShortcutLayout = null;
        CachedEngine = null;
    }

    public bool EnsureMeasured(TextEngine engine)
    {
        if (ReferenceEquals(CachedEngine, engine) && TextLayout is not null)
        {
            return false;
        }
        CachedEngine = engine;
        TextLayout = ToolDockPainter.CreateLabelTextLayout(engine, Text);
        ShortcutLayout = Shortcut is null ? null : ToolDockPainter.CreateShortcutTextLayout(engine, Shortcut);
        double textW = Math.Ceiling(TextLayout.Width);
        double shortcutW = ShortcutLayout is null
            ? 0.0
            : Math.Max(ToolDockMetrics.ShortcutSize, Math.Ceiling(ShortcutLayout.Width) + 2.0 * ToolDockMetrics.ShortcutPaddingX);
        ShortcutWidth = shortcutW;
        ContentWidth = ShortcutLayout is null ? textW : textW + ToolDockMetrics.ShortcutSpacing + shortcutW;
        ContentHeight = Math.Max(TextLayout.Height, ShortcutLayout is null ? 0.0 : ToolDockMetrics.ShortcutSize);
        return true;
    }

    /// <summary>Fallback approximate width before the first paint pass provides a real <see cref="TextEngine"/>.</summary>
    public double EstimateWidth()
    {
        if (TextLayout is not null) return ContentWidth;
        double textW = Math.Ceiling(Text.Length * 6.8);
        if (Shortcut is null) return textW;
        double keyW = Math.Max(ToolDockMetrics.ShortcutSize, Math.Ceiling(Shortcut.Length * 6.2) + 2.0 * ToolDockMetrics.ShortcutPaddingX);
        return textW + ToolDockMetrics.ShortcutSpacing + keyW;
    }
}

/// <summary>Floating label animation state (matches <c>ToolDockLabel</c>).</summary>
internal sealed class ToolDockLabelState
{
    public readonly ToolDockLabelLayer LayerA = new();
    public readonly ToolDockLabelLayer LayerB = new();
    public bool FrontIsA = true;
    public bool IsShown;
    public ToolDockChannel AnchorX = new(0.0);
    public ToolDockChannel AnchorY = new(0.0);
    public ToolDockChannel Width = new(0.0);
    public ToolDockChannel Presence = new(0.0);
    public bool NeedsWidthReconcile;

    public ToolDockLabelLayer Front => FrontIsA ? LayerA : LayerB;
    public ToolDockLabelLayer Back => FrontIsA ? LayerB : LayerA;

    public string CurrentText => Front.Text;
    public string? CurrentShortcut => Front.Shortcut;

    public void ShowAt(string text, string? shortcut, double anchorX, double anchorY, ArcMotionLevel motion)
    {
        shortcut = string.IsNullOrEmpty(shortcut) ? null : shortcut;
        bool visible = Presence.Value > 0.01;
        bool textChanged = !string.Equals(Front.Text, text, StringComparison.Ordinal)
                        || !string.Equals(Front.Shortcut, shortcut, StringComparison.Ordinal);

        if (textChanged)
        {
            var outgoing = Front;
            FrontIsA = !FrontIsA;
            var incoming = Front;
            incoming.SetContent(text, shortcut);

            if (motion == ArcMotionLevel.Off || (!visible && !IsShown))
            {
                outgoing.UseBlur = false;
                outgoing.Opacity.Jump(0.0);
                incoming.UseBlur = motion == ArcMotionLevel.Full;
                if (motion == ArcMotionLevel.Full)
                {
                    incoming.Opacity.Jump(0.0);
                    incoming.Opacity.TweenTo(1.0, ToolDockMetrics.LabelTextInSeconds, ToolDockEase.Enter);
                }
                else
                {
                    incoming.Opacity.Jump(1.0);
                }
            }
            else
            {
                bool full = motion == ArcMotionLevel.Full;
                outgoing.UseBlur = full;
                incoming.UseBlur = full;
                outgoing.Opacity.TweenTo(0.0, full ? ToolDockMetrics.LabelTextOutSeconds : ToolDockMetrics.LabelReducedFadeSeconds, ToolDockEase.EaseOut);
                incoming.Opacity.Jump(0.0);
                incoming.Opacity.TweenTo(1.0, full ? ToolDockMetrics.LabelTextInSeconds : ToolDockMetrics.LabelReducedFadeSeconds, full ? ToolDockEase.Enter : ToolDockEase.Standard);
            }
        }
        else if (Front.Opacity.Value < 1.0 && !Front.Opacity.IsAnimating)
        {
            Front.UseBlur = false;
            Front.Opacity.Jump(1.0);
        }

        double desiredWidth = Math.Ceiling(Front.EstimateWidth()) + 2.0 * ToolDockMetrics.LabelPaddingX;
        NeedsWidthReconcile = Front.TextLayout is null;

        if (visible && motion == ArcMotionLevel.Full)
        {
            AnchorX.SpringTo(anchorX, ToolDockMetrics.LabelGlideSpring);
            AnchorY.SpringTo(anchorY, ToolDockMetrics.LabelGlideSpring);
            Width.SpringTo(desiredWidth, ToolDockMetrics.SmoothSpring);
        }
        else
        {
            AnchorX.Jump(anchorX);
            AnchorY.Jump(anchorY);
            Width.Jump(desiredWidth);
        }

        if (!IsShown)
        {
            IsShown = true;
            switch (motion)
            {
                case ArcMotionLevel.Full:
                    Presence.SpringTo(1.0, ToolDockMetrics.LabelShowSpring);
                    break;
                case ArcMotionLevel.Reduced:
                    Presence.TweenTo(1.0, ToolDockMetrics.LabelReducedFadeSeconds, ToolDockEase.Standard);
                    break;
                default:
                    Presence.Jump(1.0);
                    break;
            }
        }
    }

    public void Hide(ArcMotionLevel motion)
    {
        if (!IsShown) return;
        IsShown = false;
        switch (motion)
        {
            case ArcMotionLevel.Full:
                Presence.TweenTo(0.0, ToolDockMetrics.LabelHideSeconds, ToolDockEase.Standard);
                break;
            case ArcMotionLevel.Reduced:
                Presence.TweenTo(0.0, ToolDockMetrics.LabelReducedFadeSeconds, ToolDockEase.Standard);
                break;
            default:
                Presence.Jump(0.0);
                break;
        }
    }

    public void ReconcileWidth(TextEngine engine, ArcMotionLevel motion)
    {
        LayerA.EnsureMeasured(engine);
        LayerB.EnsureMeasured(engine);
        double exactWidth = Math.Ceiling(Front.ContentWidth) + 2.0 * ToolDockMetrics.LabelPaddingX;
        if (Math.Abs(Width.Target - exactWidth) > 0.5)
        {
            if (NeedsWidthReconcile || Presence.Value <= 0.05 || motion != ArcMotionLevel.Full)
            {
                Width.Jump(exactWidth);
            }
            else
            {
                Width.SpringTo(exactWidth, ToolDockMetrics.SmoothSpring);
            }
        }
        NeedsWidthReconcile = false;
    }

    public Rect PillRect(ToolDockOrientation orientation)
    {
        double w = Math.Max(0.0, Width.Value);
        double h = ToolDockMetrics.LabelHeight;
        if (orientation == ToolDockOrientation.Horizontal)
        {
            return new Rect((float)(AnchorX.Value - w * 0.5), (float)(AnchorY.Value - h), (float)w, (float)h);
        }
        // Vertical: AnchorX is left edge of pill (to the right of bar/tray), AnchorY is vertical center of target.
        return new Rect((float)AnchorX.Value, (float)(AnchorY.Value - h * 0.5), (float)w, (float)h);
    }

    public bool Step(double dt)
    {
        bool active = AnchorX.Step(dt, 0.08, 0.4);
        active |= AnchorY.Step(dt, 0.08, 0.4);
        active |= Width.Step(dt, 0.08, 0.4);
        active |= Presence.Step(dt, 0.001, 0.01);
        active |= LayerA.Opacity.Step(dt, 0.002, 0.01);
        active |= LayerB.Opacity.Step(dt, 0.002, 0.01);
        return active;
    }
}
