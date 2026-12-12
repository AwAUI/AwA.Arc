using System;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special;

internal sealed partial class ServerRackStageEngine
{
    private enum HitRegion
    {
        UnitFace,
        UnitLid,
        PowerButton,
        LidCycleButton,
    }

    public bool OnPointerMove(Point pos, PointerType pointerType, long pointerId, double surfaceWidth)
    {
        var changed = false;

        // Specular light follows non-touch pointer across the stage
        if (pointerType != PointerType.Touch && surfaceWidth > 0.0)
        {
            _pointerX = ServerRackMath.Clamp(pos.X / surfaceWidth);
            _pointerIn = true;
            changed = true;
        }

        // Active drawer drag (1:1 with rubber-band beyond stops)
        if (_drag is not null && _drag.PointerId == pointerId)
        {
            if (_states.TryGetValue(_drag.UnitId, out var st))
            {
                var dy = pos.Y - _drag.StartY;
                if (!_drag.Moved)
                {
                    if (Math.Abs(dy) < 4.0)
                    {
                        return changed;
                    }
                    _drag.Moved = true;
                    _drag.StartY = pos.Y;
                    _drag.StartS = st.S;
                    _drag.LastY = pos.Y;
                    _drag.LastClock = _clock;
                    st.IsDragging = true;
                    st.V = 0;
                    st.PressTarget = 0;
                    _dragging = true;
                    _interacted = true;
                    _cursor = "ns-resize";
                    return true;
                }

                var lid = Math.Max(1.0, _lidDepth);
                var raw = _drag.StartS + (pos.Y - _drag.StartY) / lid;
                st.S = raw > 1.0
                    ? 1.0 + ServerRackMath.RubberBand((raw - 1.0) * lid, 64.0) / lid
                    : raw < 0.0
                        ? -ServerRackMath.RubberBand(-raw * lid, 8.0) / lid
                        : raw;

                var elapsed = _clock - _drag.LastClock;
                if (elapsed > 0.0005)
                {
                    var instV = (pos.Y - _drag.LastY) / elapsed;
                    _drag.Velocity = 0.55 * _drag.Velocity + 0.45 * instV;
                    _drag.LastY = pos.Y;
                    _drag.LastClock = _clock;
                }
                return true;
            }
            return changed;
        }

        if (UpdateHoverStates(pos, pointerType == PointerType.Mouse))
        {
            changed = true;
        }
        return changed;
    }

    public bool OnPointerLeave()
    {
        _pointerIn = false;
        ClearHoverStates();
        return true;
    }

    public bool OnPointerDown(Point pos, PointerButtons button, long pointerId, out bool capturePointer)
    {
        capturePointer = false;
        if (button != PointerButtons.Left || _drag is not null)
        {
            return false;
        }

        var hit = HitTestInteractive(pos);
        if (hit is null)
        {
            return false;
        }

        var (st, region) = hit.Value;

        if (region == HitRegion.PowerButton)
        {
            st.PowerPressed = true;
            SetFocusTarget(st.Index, ServerRackTargetKind.PowerButton, visible: false);
            StartPowerCycle(st.Id);
            return true;
        }

        if (region == HitRegion.LidCycleButton)
        {
            st.CyclePressed = true;
            SetFocusTarget(st.Index, ServerRackTargetKind.LidCycleButton, visible: false);
            StartPowerCycle(st.Id);
            return true;
        }

        // Unit faceplate or open lid: begin potential drag (or click on release if < 4px movement on faceplate)
        var fromFace = region == HitRegion.UnitFace;
        _drag = new DragSession
        {
            UnitId = st.Id,
            PointerId = pointerId,
            StartY = pos.Y,
            StartS = st.S,
            LastY = pos.Y,
            LastClock = _clock,
            Velocity = 0.0,
            Moved = false,
            FromFace = fromFace,
        };
        if (fromFace)
        {
            st.PressTarget = 1.0;
        }
        capturePointer = true;
        return true;
    }

    public bool OnPointerUp(long pointerId, bool cancelled, out bool releaseCapture)
    {
        for (var i = 0; i < _ordered.Count; i++)
        {
            _ordered[i].PowerPressed = false;
            _ordered[i].CyclePressed = false;
        }
        return FinishDrag(pointerId, cancelled, out releaseCapture);
    }

    private bool FinishDrag(long pointerId, bool cancelled, out bool releaseCapture)
    {
        releaseCapture = false;
        if (_drag is null || _drag.PointerId != pointerId)
        {
            return true;
        }

        var session = _drag;
        _drag = null;
        releaseCapture = true;

        if (!_states.TryGetValue(session.UnitId, out var st))
        {
            _dragging = false;
            _cursor = "default";
            return true;
        }

        st.PressTarget = 0.0;
        if (!session.Moved)
        {
            if (!cancelled && session.FromFace && _clock >= _suppressClickUntil)
            {
                SetFocusTarget(st.Index, ServerRackTargetKind.Unit, visible: false);
                var next = string.Equals(_openTarget, st.Id, StringComparison.Ordinal) ? null : st.Id;
                _owner.RequestOpenUnit(next);
            }
            return true;
        }

        if (session.FromFace)
        {
            _suppressClickUntil = _clock + 0.12;
        }
        st.IsDragging = false;
        _dragging = false;
        _cursor = "default";

        var lid = Math.Max(1.0, _lidDepth);
        var stale = (_clock - session.LastClock) > 0.09;
        var overshot = st.S > 1.0 || st.S < 0.0;
        st.V = stale
            ? 0.0
            : ServerRackMath.Clamp(session.Velocity / lid, -9.0, 9.0) * (overshot ? 0.4 : 1.0);

        var projected = st.S + 0.16 * st.V;
        var shouldOpen = Math.Abs(st.V) > 1.4 ? st.V > 0.0 : projected > 0.5;
        if (shouldOpen)
        {
            _owner.RequestOpenUnit(st.Id);
        }
        else if (string.Equals(_openTarget, st.Id, StringComparison.Ordinal))
        {
            _owner.RequestOpenUnit(null);
        }
        return true;
    }

    public bool OnFocus(FocusOrigin origin)
    {
        if (_ordered.Count == 0)
        {
            return false;
        }
        if (_focusedIndex < 0 || _focusedIndex >= _ordered.Count)
        {
            _focusedIndex = 0;
            if (_openTarget is not null)
            {
                for (var i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].Id, _openTarget, StringComparison.Ordinal))
                    {
                        _focusedIndex = i;
                        break;
                    }
                }
            }
        }
        SetFocusTarget(_focusedIndex, _focusedKind, visible: origin != FocusOrigin.Pointer);
        return true;
    }

    public bool OnBlur()
    {
        _focusedVisible = false;
        for (var i = 0; i < _ordered.Count; i++)
        {
            _ordered[i].FocusTarget = 0.0;
        }
        return true;
    }

    public bool FocusUnit(string unitId, ServerRackTargetKind kind = ServerRackTargetKind.Unit, bool visible = true)
    {
        for (var i = 0; i < _ordered.Count; i++)
        {
            if (string.Equals(_ordered[i].Id, unitId, StringComparison.Ordinal))
            {
                SetFocusTarget(i, kind, visible);
                return true;
            }
        }
        return false;
    }

    private void SetFocusTarget(int index, ServerRackTargetKind kind, bool visible)
    {
        _focusedIndex = index;
        _focusedKind = kind;
        _focusedVisible = visible;
        for (var i = 0; i < _ordered.Count; i++)
        {
            _ordered[i].FocusTarget = visible && i == index && kind == ServerRackTargetKind.Unit ? 1.0 : 0.0;
        }
    }

    public bool OnKeyDown(KeyEvent e)
    {
        if (_ordered.Count == 0)
        {
            return false;
        }

        if (_focusedIndex < 0 || _focusedIndex >= _ordered.Count)
        {
            _focusedIndex = 0;
        }

        var key = e.Key;

        if (string.Equals(key, "Escape", StringComparison.Ordinal))
        {
            if (_openTarget is not null)
            {
                var prev = _openTarget;
                _owner.RequestOpenUnit(null);
                for (var i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].Id, prev, StringComparison.Ordinal))
                    {
                        SetFocusTarget(i, ServerRackTargetKind.Unit, visible: true);
                        break;
                    }
                }
                e.PreventDefault();
                return true;
            }
            return false;
        }

        if (string.Equals(key, "Enter", StringComparison.Ordinal) || string.Equals(key, " ", StringComparison.Ordinal))
        {
            var st = _ordered[_focusedIndex];
            if (_focusedKind == ServerRackTargetKind.Unit)
            {
                var next = string.Equals(_openTarget, st.Id, StringComparison.Ordinal) ? null : st.Id;
                _owner.RequestOpenUnit(next);
            }
            else
            {
                StartPowerCycle(st.Id);
            }
            e.PreventDefault();
            return true;
        }

        if (string.Equals(key, "p", StringComparison.OrdinalIgnoreCase))
        {
            var st = _ordered[_focusedIndex];
            StartPowerCycle(st.Id);
            e.PreventDefault();
            return true;
        }

        if (string.Equals(key, "ArrowRight", StringComparison.Ordinal) || string.Equals(key, "ArrowLeft", StringComparison.Ordinal))
        {
            var st = _ordered[_focusedIndex];
            var isOpen = string.Equals(_openTarget, st.Id, StringComparison.Ordinal);
            var maxKind = isOpen ? 2 : 1;
            var cur = (int)_focusedKind;
            var dir = string.Equals(key, "ArrowRight", StringComparison.Ordinal) ? 1 : -1;
            var nextKind = (ServerRackTargetKind)((cur + dir + (maxKind + 1)) % (maxKind + 1));
            SetFocusTarget(_focusedIndex, nextKind, visible: true);
            e.PreventDefault();
            return true;
        }

        var nextIdx = key switch
        {
            "ArrowDown" => Math.Min(_ordered.Count - 1, _focusedIndex + 1),
            "ArrowUp" => Math.Max(0, _focusedIndex - 1),
            "Home" => 0,
            "End" => _ordered.Count - 1,
            _ => -1,
        };
        if (nextIdx >= 0)
        {
            SetFocusTarget(nextIdx, ServerRackTargetKind.Unit, visible: true);
            e.PreventDefault();
            return true;
        }

        return false;
    }

    private bool UpdateHoverStates(Point pos, bool isMouse)
    {
        var hit = HitTestInteractive(pos);
        var changed = false;

        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            var isHitUnit = hit is not null && ReferenceEquals(hit.Value.State, st);
            var nextHover = isMouse && isHitUnit && hit!.Value.Region == HitRegion.UnitFace ? 1.0 : 0.0;
            var nextPow = isMouse && isHitUnit && hit!.Value.Region == HitRegion.PowerButton;
            var nextCyc = isMouse && isHitUnit && hit!.Value.Region == HitRegion.LidCycleButton;

            if (Math.Abs(st.HoverTarget - nextHover) > 0.01)
            {
                st.HoverTarget = nextHover;
                changed = true;
            }
            if (st.PowerHovered != nextPow)
            {
                st.PowerHovered = nextPow;
                changed = true;
            }
            if (st.CycleHovered != nextCyc)
            {
                st.CycleHovered = nextCyc;
                changed = true;
            }
        }

        if (hit is { Region: HitRegion.PowerButton or HitRegion.LidCycleButton } h)
        {
            _cursor = h.State.Status == ServerRackUnitStatus.Restarting ? "default" : "pointer";
        }
        else if (hit is not null)
        {
            _cursor = "pointer";
        }
        else
        {
            _cursor = "default";
        }

        return changed;
    }

    private void ClearHoverStates()
    {
        for (var i = 0; i < _ordered.Count; i++)
        {
            _ordered[i].HoverTarget = 0.0;
            _ordered[i].PowerHovered = false;
            _ordered[i].CycleHovered = false;
        }
        if (!_dragging)
        {
            _cursor = "default";
        }
    }

    private (ServerRackUnitState State, HitRegion Region)? HitTestInteractive(Point pos)
    {
        var camY = _cam + _bump;

        // Check in reverse z-order: z=3 (open drawer) first, then z=2, then z=1
        for (var layer = 3; layer >= 1; layer--)
        {
            for (var i = _ordered.Count - 1; i >= 0; i--)
            {
                var st = _ordered[i];
                if (GetUnitZLayer(st) != layer)
                {
                    continue;
                }

                var faceRect = GetUnitFaceRect(st, camY);

                // 1. Faceplate power button (with generous 8px hit expansion matching CSS ::before inset:-8px)
                var powRect = GetPowerButtonRect(st, faceRect).Inflate(8f);
                if (powRect.Contains(pos))
                {
                    return (st, HitRegion.PowerButton);
                }

                // 2. Faceplate body
                if (faceRect.Contains(pos))
                {
                    return (st, HitRegion.UnitFace);
                }

                // 3. Open lid & its Power cycle button
                if (st.S > 0.05)
                {
                    var u = ServerRackMath.Clamp(st.S, 0.0, 1.4);
                    var dy = st.S * _lidDepth + 2.2 * st.Hover * (1.0 - 0.6 * u) + 2.0 * st.Pop;
                    var slotTop = _wellTop + st.Top + camY;
                    var lidVisibleRect = new Rect(
                        (float)(_wellLeft + _earWidth),
                        (float)slotTop,
                        (float)Math.Max(0.0, _wellWidth - 2.0 * _earWidth),
                        (float)Math.Max(0.0, dy));

                    if (lidVisibleRect.Contains(pos))
                    {
                        var cycleRect = GetLidCycleButtonRect(st, camY);
                        var expandedCycle = new Rect(cycleRect.X - 4f, cycleRect.Y - 8f, cycleRect.Width + 8f, cycleRect.Height + 16f);
                        if (expandedCycle.Contains(pos))
                        {
                            return (st, HitRegion.LidCycleButton);
                        }
                        return (st, HitRegion.UnitLid);
                    }
                }
            }
        }
        return null;
    }
}
