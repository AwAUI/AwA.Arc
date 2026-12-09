using System;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special;

// Pointer, keyboard, hover and focus.
public sealed partial class SlideToConfirm
{
    private long _activePointerId = -1;
    private bool _pointerPending;
    private Point _pressPoint;
    private double _grabOffset;

    private bool AcceptsInput => !IsEffectivelyDisabled && !IsBusy;

    private Point ToLocalPoint(PointerEvent e)
    {
        if (_trackRef.Current is not { } el)
        {
            return e.Position;
        }
        Rect rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
    }

    private void OnPointerEnterTrack(PointerEvent e)
    {
        if (e.PointerType != PointerType.Touch)
        {
            _hovered = true;
            UpdateTint();
        }
    }

    private void OnPointerLeaveTrack(PointerEvent e)
    {
        _hovered = false;
        UpdateTint();
    }

    private void OnFocusTrack(FocusEvent e)
    {
        _focused = true;
        _focusVisible = e.Origin == FocusOrigin.Keyboard;
        UpdateTint();
        InvalidateSurface();
    }

    private void OnBlurTrack(FocusEvent e)
    {
        _focused = false;
        _focusVisible = false;
        EndGlide(springBack: true);
        UpdateTint();
        InvalidateSurface();
    }

    private void UpdateTint() => SetTint((_hovered && AcceptsInput) || (_focused && _focusVisible));

    private void OnPointerDownTrack(PointerEvent e)
    {
        if (!AcceptsInput || _activePointerId >= 0)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left && !e.Buttons.HasFlag(PointerButtons.Left))
        {
            return;
        }

        Point p = ToLocalPoint(e);
        _touched = true;
        CancelHint();
        _trackRef.Current?.Focus();
        _focusVisible = false;

        double cx = (_h * 0.5) + _pos;
        if (Math.Abs(p.X - cx) > SlideToConfirmMath.GrabReach * Scale)
        {
            // A press on the track away from the thumb does not move it; a small nudge shows what does.
            PlayNudge(0.38, 3.2);
            e.PreventDefault();
            return;
        }

        _activePointerId = e.PointerId;
        _pressPoint = p;
        _grabOffset = p.X - cx;
        e.PreventDefault();

        if (e.PointerType == PointerType.Touch)
        {
            // Touch waits for a horizontal intent so a vertical swipe still scrolls the page.
            _pointerPending = true;
            return;
        }

        StartDrag(e.PointerId);
    }

    private void StartDrag(long pointerId)
    {
        _pointerPending = false;
        _trackRef.Current?.SetPointerCapture(pointerId);
        _glideKey = null;
        _keyValue = -1;
        _showError = false;
        _dragTarget = _pos;
        _pressTarget = 1;
        _mode = Mode.Drag;
        SetState(SlideToConfirmState.Dragging);
        InvalidateText();
        Kick();
    }

    private void OnPointerMoveTrack(PointerEvent e)
    {
        if (_activePointerId < 0 || e.PointerId != _activePointerId)
        {
            return;
        }
        Point p = ToLocalPoint(e);
        if (_pointerPending)
        {
            double dx = Math.Abs(p.X - _pressPoint.X);
            double dy = Math.Abs(p.Y - _pressPoint.Y);
            if (dy > 6 && dy > dx)
            {
                _activePointerId = -1;
                _pointerPending = false;
                return;
            }
            if (dx < 6)
            {
                return;
            }
            StartDrag(e.PointerId);
        }

        double raw = p.X - _grabOffset - (_h * 0.5);
        _dragTarget = raw <= _travel
            ? Math.Max(0, raw)
            : _travel + SlideToConfirmMath.RubberThumb(raw - _travel, Scale);
        e.PreventDefault();
        Kick();
    }

    private void OnPointerUpTrack(PointerEvent e)
    {
        if (_activePointerId < 0 || e.PointerId != _activePointerId)
        {
            return;
        }
        long id = _activePointerId;
        e.PreventDefault();
        EndDrag(release: true);
        _trackRef.Current?.ReleasePointerCapture(id);
    }

    private void OnPointerCancelTrack(PointerEvent e)
    {
        if (_activePointerId < 0 || e.PointerId != _activePointerId)
        {
            return;
        }
        long id = _activePointerId;
        EndDrag(release: false);
        _trackRef.Current?.ReleasePointerCapture(id);
    }

    private void EndDrag(bool release)
    {
        bool wasPending = _pointerPending;
        _activePointerId = -1;
        _pointerPending = false;
        if (wasPending || _mode != Mode.Drag)
        {
            return;
        }
        _pressTarget = 0;
        if (release && _travel > 0 && _pos >= EffectiveThreshold * _travel - 0.01)
        {
            BeginCommit();
            return;
        }
        SpringBack();
    }

    private void SpringBack()
    {
        _pressTarget = 0;
        SetMode(Mode.Spring, 0, SlideToConfirmMath.Release);
        if (_state == SlideToConfirmState.Dragging)
        {
            SetState(SlideToConfirmState.Idle);
        }
        Kick();
    }

    /// <summary>Ends a pointer drag or a key glide without confirming (disabled, unmounted, focus lost).</summary>
    private void CancelGesture()
    {
        if (_activePointerId >= 0)
        {
            long id = _activePointerId;
            _activePointerId = -1;
            _pointerPending = false;
            _trackRef.Current?.ReleasePointerCapture(id);
            if (_mode == Mode.Drag)
            {
                SpringBack();
            }
        }
        EndGlide(springBack: true);
    }

    private void OnKeyDownTrack(KeyEvent e)
    {
        if (e.DefaultPrevented || !AcceptsInput || _activePointerId >= 0)
        {
            return;
        }

        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowUp:
                MoveByKey(SlideToConfirmMath.ArrowStep(KeyBase(), 1));
                break;
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowDown:
                MoveByKey(SlideToConfirmMath.ArrowStep(KeyBase(), -1));
                break;
            case PhysicalKey.PageUp:
                MoveByKey(SlideToConfirmMath.PageStep(KeyBase(), 1));
                break;
            case PhysicalKey.PageDown:
                MoveByKey(SlideToConfirmMath.PageStep(KeyBase(), -1));
                break;
            case PhysicalKey.Home:
                _touched = true;
                CancelHint();
                _keyValue = -1;
                _showError = false;
                SpringBack();
                InvalidateText();
                break;
            case PhysicalKey.End:
                _touched = true;
                BeginCommit();
                break;
            case PhysicalKey.Space:
            case PhysicalKey.Enter:
                if (_glideKey is null)
                {
                    StartGlide(e.PhysicalKey == PhysicalKey.Space ? "Space" : "Enter");
                }
                break;
            default:
                if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
                {
                    MoveByKey(SlideToConfirmMath.ArrowStep(KeyBase(), 1));
                }
                else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal) || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
                {
                    MoveByKey(SlideToConfirmMath.ArrowStep(KeyBase(), -1));
                }
                else if (string.Equals(e.Key, "PageUp", StringComparison.Ordinal))
                {
                    MoveByKey(SlideToConfirmMath.PageStep(KeyBase(), 1));
                }
                else if (string.Equals(e.Key, "PageDown", StringComparison.Ordinal))
                {
                    MoveByKey(SlideToConfirmMath.PageStep(KeyBase(), -1));
                }
                else if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
                {
                    _touched = true;
                    CancelHint();
                    _keyValue = -1;
                    _showError = false;
                    SpringBack();
                    InvalidateText();
                }
                else if (string.Equals(e.Key, "End", StringComparison.Ordinal))
                {
                    _touched = true;
                    BeginCommit();
                }
                else if (string.Equals(e.Key, " ", StringComparison.Ordinal) || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                {
                    if (_glideKey is null)
                    {
                        StartGlide(string.Equals(e.Key, " ", StringComparison.Ordinal) ? "Space" : "Enter");
                    }
                }
                else
                {
                    return;
                }
                break;
        }
        e.PreventDefault();
    }

    private void OnKeyUpTrack(KeyEvent e)
    {
        if (_glideKey is null)
        {
            return;
        }
        bool matches = (_glideKey == "Space" && (e.PhysicalKey == PhysicalKey.Space || string.Equals(e.Key, " ", StringComparison.Ordinal)))
                       || (_glideKey == "Enter" && (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal)));
        if (matches)
        {
            e.PreventDefault();
            EndGlide(springBack: true);
        }
    }

    private double KeyBase() => _keyValue >= 0 ? _keyValue : (_travel > 0 ? Math.Clamp(_pos / _travel, 0, 1) : 0);

    /// <summary>Moves the thumb to <paramref name="value"/> (0-1) on the key spring; keys never confirm on their own.</summary>
    internal void MoveByKey(double value)
    {
        if (!AcceptsInput)
        {
            return;
        }
        _touched = true;
        CancelHint();
        _showError = false;
        _keyValue = value;
        _pressTarget = 0;
        SetMode(Mode.Spring, value * _travel, SlideToConfirmMath.Key);
        if (_state is SlideToConfirmState.Dragging or SlideToConfirmState.Error)
        {
            SetState(SlideToConfirmState.Idle);
        }
        InvalidateText();
        Kick();
    }

    private void StartGlide(string key)
    {
        _touched = true;
        CancelHint();
        if (!CanAnimate)
        {
            // No frames to glide with: holding the key confirms at once.
            BeginCommit();
            return;
        }
        _glideKey = key;
        _keyValue = -1;
        _showError = false;
        _glideTarget = Math.Max(0, _pos);
        _pressTarget = 1;
        _mode = Mode.Glide;
        SetState(SlideToConfirmState.Dragging);
        InvalidateText();
        Kick();
    }

    private void EndGlide(bool springBack)
    {
        if (_glideKey is null)
        {
            return;
        }
        _glideKey = null;
        if (_mode == Mode.Glide && springBack)
        {
            SpringBack();
        }
    }
}
