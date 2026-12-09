using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Runtime state, gesture controller, and zero-allocation cylindrical <see cref="DrawingSurface"/> renderer
/// for one drum column (Day, Month, or Year) of a <see cref="DateReel"/>, matching official <c>TKCode.Arc</c>'s
/// <c>DateReelColumn</c> 1:1.
/// </summary>
internal sealed class DateReelColumnState
{
    private const double DragThresholdPx = 4.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_focusStroke = new(2f);

    private enum DragPhase
    {
        Idle,
        Pending,
        Dragging,
        Rejected,
    }

    private readonly DateReel _owner;
    private readonly DateReelMath.VelocityTracker1D _velocity = new(windowMs: 100.0, staleAfterMs: 60.0);
    private readonly Dictionary<int, TextLayout> _layouts = new();

    private DateReelMath.SpringChannel _spring = new(0.0);
    private double _position;
    private double _dragStartPosition;
    private double _wheelAccum;
    private int _index;
    private int _count;
    private bool _loops;

    // Pointer drag tracking (mirrors TKCode.Arc DragTracker + DragRecognizer vertical axis lock)
    private DragPhase _dragPhase;
    private long _pointerId = -1;
    private Point _dragOrigin;
    private Point _dragLast;
    private bool _pointerFocusing;

    // Focus tracking
    private bool _isFocused;
    private bool _focusVisible;

    // Layout cache invalidation keys
    private TextEngine? _lastTextEngine;
    private float _lastFontSize = float.NaN;

    // Cached delegates (zero per-build allocations)
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<PointerEvent>? _pointerDownDelegate;
    private Action<PointerEvent>? _pointerMoveDelegate;
    private Action<PointerEvent>? _pointerUpDelegate;
    private Action<PointerEvent>? _pointerCancelDelegate;
    private Action<WheelEvent>? _wheelDelegate;
    private Action<KeyEvent>? _keyDownDelegate;
    private Action<FocusEvent>? _focusDelegate;
    private Action<FocusEvent>? _blurDelegate;

    public DateReelColumnState(DateReel owner, DateReelPart part)
    {
        _owner = owner;
        Part = part;
    }

    public DateReelPart Part { get; }

    public Ref<Element> SurfaceRef { get; } = new();

    /// <summary>The row index this drum shows or is heading toward.</summary>
    public int SelectedIndex => _index;

    /// <summary>Current fractional row position of the drum.</summary>
    public double Position => _position;

    public int Count => _count;

    public bool Loops => _loops;

    public bool IsDragging => _dragPhase == DragPhase.Dragging;

    public bool IsTurning => _spring.Active || IsDragging;

    public bool IsFocused => _isFocused;

    public bool IsFocusVisible => _isFocused && _focusVisible;

    public string SlotName => Part switch
    {
        DateReelPart.Day => "arc-date-reel-column-day",
        DateReelPart.Month => "arc-date-reel-column-month",
        _ => "arc-date-reel-column-year",
    };

    public string KeyName => Part switch
    {
        DateReelPart.Day => "day",
        DateReelPart.Month => "month",
        _ => "year",
    };

    public float FlexWeight => Part == DateReelPart.Month ? 1.6f : 1.0f;

    /// <summary>Updates column row count and looping mode; a structural change rests the wheel on <paramref name="index"/>.</summary>
    public void Configure(int count, bool loops, int index)
    {
        bool changed = count != _count || loops != _loops;
        _count = count;
        _loops = loops;
        if (changed)
        {
            _spring.Stop();
            _index = Math.Clamp(index, 0, Math.Max(0, count - 1));
            Jump(_index);
        }
    }

    /// <summary>Clears cached glyph layouts when culture, month name mode, year range, or font changes.</summary>
    public void ClearText()
    {
        _layouts.Clear();
        InvalidatePaint();
    }

    /// <summary>Turns the drum to <paramref name="index"/> along the shortest arc, smoothly or immediately.</summary>
    public void ShowIndex(int index, bool animate)
    {
        if (index == _index || IsDragging)
        {
            return;
        }
        _index = index;
        double target = DateReelMath.PositionFor(_position, index, _count, _loops);
        if (!animate || !_owner.CanAnimate)
        {
            Jump(target);
            SyncAria();
            return;
        }
        _spring.AnimateTo(target, in ArcMotionPresets.Smooth);
        _owner.EnsureLoopRunning();
        SyncAria();
        InvalidatePaint();
    }

    /// <summary>Steps by whole rows from the current target row (keyboard, mouse wheel, or tap).</summary>
    public void MoveBy(int rows)
    {
        if (_count <= 0 || rows == 0)
        {
            return;
        }
        double basePosition = DateReelMath.PositionFor(_position, _index, _count, _loops);
        double target = basePosition + rows;
        if (!_loops)
        {
            target = Math.Clamp(target, 0, _count - 1);
        }
        Commit(IndexOf(target), target, _spring.Active ? _spring.Velocity : 0.0);
    }

    /// <summary>Moves to a specific row index along the shortest arc.</summary>
    public void MoveTo(int index)
    {
        if (_count <= 0)
        {
            return;
        }
        index = Math.Clamp(index, 0, _count - 1);
        Commit(index, DateReelMath.PositionFor(_position, index, _count, _loops), 0.0);
    }

    /// <summary>Advances the column spring by <paramref name="dtSeconds"/>. Returns true while still turning.</summary>
    public bool StepSpring(double dtSeconds)
    {
        if (!_spring.Active)
        {
            return false;
        }
        bool stillActive = _spring.Step(dtSeconds);
        _position = _spring.Value;
        InvalidatePaint();
        return stillActive;
    }

    public void InvalidatePaint()
    {
        if (SurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    public void FocusFromKeyboard()
    {
        _pointerFocusing = false;
        _focusVisible = true;
        SurfaceRef.Current?.Focus();
        InvalidatePaint();
    }

    public void SetFocusVisibleForTest(bool focused, bool focusVisible)
    {
        _isFocused = focused;
        _focusVisible = focusVisible;
        InvalidatePaint();
    }

    public void SyncAria()
    {
        var el = SurfaceRef.Current;
        if (el is null)
        {
            return;
        }
        el.SetAttributeOverride("aria-valuemin", "0");
        el.SetAttributeOverride("aria-valuemax", Math.Max(0, _count - 1).ToString(CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuenow", _index.ToString(CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuetext", _owner.TextOf(Part, _index));
    }

    public DrawingSurface BuildSurface(float totalHeight, int paintVersion)
    {
        _paintDelegate ??= Paint;
        _pointerDownDelegate ??= OnPointerDown;
        _pointerMoveDelegate ??= OnPointerMove;
        _pointerUpDelegate ??= OnPointerUp;
        _pointerCancelDelegate ??= OnPointerCancel;
        _wheelDelegate ??= OnWheel;
        _keyDownDelegate ??= OnKeyDown;
        _focusDelegate ??= OnFocus;
        _blurDelegate ??= OnBlur;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Key = KeyName,
            Ref = SurfaceRef,
            ClipToBounds = false,
            PaintVersion = paintVersion,
            TabIndex = 0,
            AriaLabel = _owner.LabelOf(Part),
            Class = "relative z-10 block select-none touch-none outline-none cursor-grab active:cursor-grabbing",
            Style = FormattableString.Invariant($"flex:{FlexWeight:0.##} 1 0px;min-width:0px;height:{totalHeight:0.##}px;"),
            OnPointerDown = _pointerDownDelegate,
            OnPointerMove = _pointerMoveDelegate,
            OnPointerUp = _pointerUpDelegate,
            OnPointerCancel = _pointerCancelDelegate,
            OnWheel = _wheelDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = SlotName;
        surface.Attributes["role"] = "spinbutton";
        surface.Attributes["aria-valuemin"] = "0";
        surface.Attributes["aria-valuemax"] = Math.Max(0, _count - 1).ToString(CultureInfo.InvariantCulture);
        surface.Attributes["aria-valuenow"] = _index.ToString(CultureInfo.InvariantCulture);
        surface.Attributes["aria-valuetext"] = _owner.TextOf(Part, _index);
        return surface;
    }

    // --- State updates ----------------------------------------------------------------------------

    private int IndexOf(double position) => DateReelMath.IndexAt(position, _count, _loops);

    private void Jump(double position)
    {
        _spring.Jump(position);
        _position = position;
        InvalidatePaint();
    }

    private void Commit(int index, double target, double velocity)
    {
        _index = index;
        if (_owner.CanAnimate)
        {
            _spring.AnimateTo(target, in ArcMotionPresets.Smooth, initialVelocity: velocity);
            _owner.EnsureLoopRunning();
        }
        else
        {
            Jump(target);
        }
        SyncAria();
        InvalidatePaint();
        _owner.OnColumnPicked(this, index);
    }

    // --- Pointer & Wheel Input --------------------------------------------------------------------

    private void OnPointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (_dragPhase == DragPhase.Dragging)
        {
            return;
        }

        e.PreventDefault();

        // Pointer focus must not paint the keyboard focus ring
        _pointerFocusing = true;
        SurfaceRef.Current?.Focus();
        _pointerFocusing = false;
        _focusVisible = false;

        _pointerId = e.PointerId;
        _dragOrigin = e.Position;
        _dragLast = e.Position;
        _dragPhase = DragPhase.Pending;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _velocity.Reset();
        _velocity.AddSample(e.Position.Y, ResolveEventTime(e));
        InvalidatePaint();
    }

    private void OnPointerMove(PointerEvent e)
    {
        if (e.PointerId != _pointerId || _dragPhase is DragPhase.Idle or DragPhase.Rejected)
        {
            return;
        }

        // Mouse released outside viewport safety check
        if (e.PointerType == PointerType.Mouse && (e.Buttons & PointerButtons.Left) == 0)
        {
            FinishPointer(e);
            return;
        }

        TimeSpan now = ResolveEventTime(e);
        _dragLast = e.Position;
        _velocity.AddSample(e.Position.Y, now);

        if (_dragPhase == DragPhase.Pending)
        {
            double dx = e.Position.X - _dragOrigin.X;
            double dy = e.Position.Y - _dragOrigin.Y;
            if (Math.Sqrt(dx * dx + dy * dy) < DragThresholdPx)
            {
                return;
            }
            // Vertical axis lock: reject horizontal swipes so outer scroll/carousel gestures pass through
            if (Math.Abs(dy) < Math.Abs(dx))
            {
                _dragPhase = DragPhase.Rejected;
                e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
                return;
            }
            _dragPhase = DragPhase.Dragging;
            _spring.Stop();
            _dragStartPosition = _position;
        }

        if (_dragPhase == DragPhase.Dragging)
        {
            e.PreventDefault();
            double offsetY = e.Position.Y - _dragOrigin.Y;
            double raw = _dragStartPosition - offsetY / _owner.EffectiveItemHeight;
            if (!_loops)
            {
                raw = RubberBand.Clamp(raw, 0.0, Math.Max(0, _count - 1), _owner.EffectiveVisibleItemCount);
            }
            Jump(raw);
        }
    }

    private void OnPointerUp(PointerEvent e)
    {
        if (e.PointerId != _pointerId || _dragPhase == DragPhase.Idle)
        {
            return;
        }
        if (_dragPhase == DragPhase.Dragging)
        {
            e.PreventDefault();
        }
        FinishPointer(e);
    }

    private void OnPointerCancel(PointerEvent e)
    {
        if (e.PointerId != _pointerId || _dragPhase == DragPhase.Idle)
        {
            return;
        }
        bool wasDragging = _dragPhase == DragPhase.Dragging;
        _dragPhase = DragPhase.Idle;
        _pointerId = -1;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        if (wasDragging)
        {
            double rounded = Math.Round(_position);
            Commit(IndexOf(rounded), rounded, 0.0);
        }
    }

    private void FinishPointer(PointerEvent e)
    {
        DragPhase phase = _dragPhase;
        _dragPhase = DragPhase.Idle;
        long capturedId = _pointerId;
        _pointerId = -1;
        if (phase is DragPhase.Dragging or DragPhase.Pending)
        {
            e.CurrentTarget?.ReleasePointerCapture(capturedId);
        }
        if (phase == DragPhase.Dragging)
        {
            TimeSpan now = ResolveEventTime(e);
            if (e.Position != _dragLast)
            {
                _dragLast = e.Position;
                _velocity.AddSample(e.Position.Y, now);
            }
            double releaseVelocityY = _velocity.GetVelocity(now);
            double velocityRowsPerSec = -releaseVelocityY / _owner.EffectiveItemHeight;
            double target = DateReelMath.Settle(_position, velocityRowsPerSec, _count, _loops, _owner.EffectiveFlickDecay);
            Commit(IndexOf(target), target, velocityRowsPerSec);
            return;
        }

        if (phase == DragPhase.Pending)
        {
            // Plain tap above or below center turns the drum to the tapped row
            Point local = ToLocalPoint(e);
            double height = GetLocalHeight();
            double halfH = height * 0.5;
            double offset = local.Y - halfH;
            double delta = DateReelMath.DeltaAt(offset, DateReelMath.Step(_owner.EffectiveVisibleItemCount), halfH);
            int rows = (int)Math.Round(delta);
            if (rows != 0)
            {
                MoveBy(rows);
            }
        }
    }

    private void OnWheel(WheelEvent e)
    {
        if (MathF.Abs(e.DeltaY) < 0.01f)
        {
            return;
        }

        // DOM/AwAUI WheelEvent.DeltaY is positive scrolling down (+1 row), negative scrolling up (-1 row).
        double delta = e.IsPrecise
            ? e.DeltaY / _owner.EffectiveItemHeight
            : Math.Sign(e.DeltaY);

        _wheelAccum += delta;
        int rows = (int)Math.Truncate(_wheelAccum);
        if (rows != 0)
        {
            _wheelAccum -= rows;
            MoveBy(rows);
        }
        e.PreventDefault();
    }

    // --- Keyboard & Focus -------------------------------------------------------------------------

    private void OnKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "ArrowUp":
                _focusVisible = _isFocused;
                MoveBy(-1);
                break;
            case "ArrowDown":
                _focusVisible = _isFocused;
                MoveBy(1);
                break;
            case "PageUp":
                _focusVisible = _isFocused;
                MoveBy(-_owner.EffectivePageRows);
                break;
            case "PageDown":
                _focusVisible = _isFocused;
                MoveBy(_owner.EffectivePageRows);
                break;
            case "Home":
                _focusVisible = _isFocused;
                MoveTo(0);
                break;
            case "End":
                _focusVisible = _isFocused;
                MoveTo(_count - 1);
                break;
            case "ArrowLeft":
                _owner.FocusNext(this, -1);
                break;
            case "ArrowRight":
                _owner.FocusNext(this, 1);
                break;
            default:
                return;
        }
        e.PreventDefault();
    }

    private void OnFocus(FocusEvent e)
    {
        _isFocused = true;
        _focusVisible = !_pointerFocusing;
        InvalidatePaint();
    }

    private void OnBlur(FocusEvent e)
    {
        _isFocused = false;
        _focusVisible = false;
        InvalidatePaint();
    }

    // --- Cylindrical 3D Drum Rendering ------------------------------------------------------------

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (_count <= 0 || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        float fontSize = (float)tokens.TypeLG;
        EnsureCacheValid(ctx.TextEngine, fontSize);

        float centerX = bounds.X + bounds.Width * 0.5f;
        float centerY = bounds.Y + bounds.Height * 0.5f;
        double radius = bounds.Height * 0.5;
        double step = DateReelMath.Step(_owner.EffectiveVisibleItemCount);
        double reach = (Math.PI / 2.0) / step;
        double fade = _owner.EffectiveEdgeFade;
        long first = (long)Math.Floor(_position - reach);
        long last = (long)Math.Ceiling(_position + reach);

        // Matches official TKCode.Arc DateReelColumn (ClipToBounds = false): rows fade and flatten
        // naturally to scale < 0.05 / |angle| >= pi/2 without razor-clipping descenders at the rim.
        for (long k = first; k <= last; k++)
        {
            if (!_loops && (k < 0 || k >= _count))
            {
                continue;
            }
            var (offset, scale, angle, visible) = DateReelMath.Project(k - _position, step, radius);
            if (!visible || scale < 0.05)
            {
                continue;
            }

            int index = _loops ? DateReelMath.Wrap(k, _count) : (int)k;
            var layout = GetOrCreateLayout(ctx.TextEngine, index, fontSize);
            double opacity = DateReelMath.OpacityAt(angle, fade, _owner.IsAllowed(Part, index));
            if (opacity <= 0.004)
            {
                continue;
            }

            Color textColor = ArcSpecialParts.WithAlpha(tokens.Foreground, (float)opacity);

            dc.Save();
            dc.Translate(centerX, centerY + (float)offset);
            if (scale < 0.9995)
            {
                dc.Transform(Matrix3x2.CreateScale(1f, (float)scale));
            }
            layout.Paint(dc, new Point(-layout.Width * 0.5f, -layout.Height * 0.5f), new Paint(textColor));
            dc.Restore();
        }

        // Keyboard :focus-visible ring around the middle row of this column (exact TKCode.Arc geometry)
        if (_isFocused && _focusVisible)
        {
            float itemH = (float)_owner.EffectiveItemHeight;
            float ringRadius = _owner.EffectiveBandCornerRadius + 2f;
            var ring = new Rect(
                bounds.X - 2f,
                centerY - itemH * 0.5f - 2f,
                bounds.Width + 4f,
                itemH + 4f);
            dc.StrokeRoundRect(new RoundRect(ring, ringRadius), tokens.FocusRing, s_focusStroke);
        }
    }

    private void EnsureCacheValid(TextEngine engine, float fontSize)
    {
        if (!ReferenceEquals(_lastTextEngine, engine) || MathF.Abs(_lastFontSize - fontSize) > 0.05f)
        {
            _lastTextEngine = engine;
            _lastFontSize = fontSize;
            _layouts.Clear();
        }
    }

    private TextLayout GetOrCreateLayout(TextEngine engine, int index, float fontSize)
    {
        if (_layouts.TryGetValue(index, out var cached))
        {
            return cached;
        }

        string text = _owner.TextOf(Part, index);
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
            Features = Part == DateReelPart.Month ? Array.Empty<FontFeature>() : s_tabularFeatures,
        };
        var layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);

        // Guard against unbounded cache growth on very wide year spans
        if (_layouts.Count > 256)
        {
            _layouts.Clear();
        }
        _layouts[index] = layout;
        return layout;
    }

    // --- Coordinate & Time Helpers ----------------------------------------------------------------

    private TimeSpan ResolveEventTime(PointerEvent e)
        => e.Timestamp != TimeSpan.Zero ? e.Timestamp : _owner.CurrentClockTime;

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = SurfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(e.Position.X - b.Left, e.Position.Y - b.Top);
    }

    private double GetLocalHeight()
    {
        var el = SurfaceRef.Current;
        if (el is not null)
        {
            var b = el.BoundingRect;
            if (!b.IsFinite || b.Height <= 0f)
            {
                b = el.GetBoundingClientRect();
            }
            if (b.IsFinite && b.Height > 0f)
            {
                return b.Height;
            }
        }
        return _owner.EffectiveVisibleItemCount * _owner.EffectiveItemHeight;
    }
}
