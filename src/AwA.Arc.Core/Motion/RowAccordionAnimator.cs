using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>
/// Zero-rebuild 60Hz accordion expand/collapse row height animator for hierarchical Arc components
/// (<c>TreeTable</c>, <c>JsonViewer</c>, etc.).
/// <para>
/// Matches official Arc UI (<c>uiarc.dev</c>): expanding rows smoothly grow <c>height: 0 → rowHeight</c>
/// using <see cref="ArcMotionPresets.Smooth"/> (<c>visualDuration: 0.40s, bounce: 0</c>) with staggered
/// opacity &amp; subtle horizontal slide, while collapsing rows smoothly shrink <c>height: rowHeight → 0</c>
/// before unmounting with zero idle timers and zero per-frame VDOM rebuilds.
/// </para>
/// </summary>
public sealed class RowAccordionAnimator<TRow>
{

    private sealed class AnimState
    {
        public double Height;
        public double HeightVel;
        public double TargetHeight;
        public double OffsetX;
        public double VelX;
        public double TargetX;
        public double Delay;
        public double Elapsed;
        public double OpacityDuration;
        public bool Exiting;

        public double CurrentOpacity
        {
            get
            {
                if (Exiting)
                {
                    double t = Math.Clamp(Elapsed / Math.Max(0.01, OpacityDuration), 0.0, 1.0);
                    return 1.0 - (1.0 - Math.Pow(1.0 - t, 2.5));
                }
                double raw = (Elapsed - Delay) / Math.Max(0.01, OpacityDuration);
                double clamped = Math.Clamp(raw, 0.0, 1.0);
                return 1.0 - Math.Pow(1.0 - clamped, 3.0);
            }
        }
    }

    private readonly Dictionary<string, Ref<Element>> _wrapRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AnimState> _active = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<(string Id, TRow Row)>> _exitingGroups = new(StringComparer.Ordinal);

    private UIRoot? _root;
    private Action? _onExitingSettled;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    /// <summary>True only while expand/collapse height animations are actively running.</summary>
    public bool IsAnimating => _frameSchedule is not null;

    /// <summary>Number of rows currently animating.</summary>
    public int ActiveCount => _active.Count;

    /// <summary>True when a row has an active expand/collapse animation.</summary>
    public bool IsRowAnimating(string rowId) => _active.ContainsKey(rowId);

    /// <summary>Returns the current animated height for <paramref name="rowId"/> (or <paramref name="fallbackHeight"/> if idle).</summary>
    public double GetRowHeight(string rowId, double fallbackHeight)
        => _active.TryGetValue(rowId, out var a) ? a.Height : fallbackHeight;

    /// <summary>Returns a stable <see cref="Ref{Element}"/> for the accordion wrapper of <paramref name="rowId"/>.</summary>
    public Ref<Element> GetWrapRef(string rowId)
    {
        if (!_wrapRefs.TryGetValue(rowId, out var r))
        {
            r = new Ref<Element>();
            _wrapRefs[rowId] = r;
        }
        return r;
    }

    /// <summary>
    /// Starts smooth <c>0 → rowHeight</c> expand animation for <paramref name="revealedRowIds"/>
    /// beneath <paramref name="parentId"/>, preserving velocity if reversing an in-flight collapse.
    /// </summary>
    public void BeginExpand(
        string parentId,
        IReadOnlyList<string> revealedRowIds,
        double rowHeight,
        double staggerSeconds = 0.018,
        int maxStaggerIndex = 8,
        double slideFromX = -4.0)
    {
        _exitingGroups.Remove(parentId);
        int limit = Math.Min(revealedRowIds.Count, 48);
        for (int i = 0; i < limit; i++)
        {
            string id = revealedRowIds[i];
            _exitingGroups.Remove(id);
            double delay = Math.Min(i, maxStaggerIndex) * staggerSeconds;

            if (_active.TryGetValue(id, out var existing))
            {
                existing.Exiting = false;
                existing.TargetHeight = rowHeight;
                existing.TargetX = 0.0;
                existing.Delay = 0.0;
                existing.Elapsed = 0.0;
                existing.OpacityDuration = 0.18;
            }
            else
            {
                _active[id] = new AnimState
                {
                    Height = 0.0,
                    HeightVel = 0.0,
                    TargetHeight = rowHeight,
                    OffsetX = slideFromX,
                    VelX = 0.0,
                    TargetX = 0.0,
                    Delay = delay,
                    Elapsed = 0.0,
                    OpacityDuration = 0.18,
                    Exiting = false,
                };
            }
        }
    }

    /// <summary>
    /// Captures <paramref name="collapsingRows"/> beneath <paramref name="parentId"/> for smooth
    /// <c>rowHeight → 0</c> collapse before unmounting.
    /// </summary>
    public void BeginCollapse(
        string parentId,
        IReadOnlyList<(string Id, TRow Row)> collapsingRows,
        double rowHeight,
        double slideToX = -3.0)
    {
        if (collapsingRows.Count == 0)
        {
            _exitingGroups.Remove(parentId);
            return;
        }

        int limit = Math.Min(collapsingRows.Count, 48);
        var group = new List<(string Id, TRow Row)>(limit);
        for (int i = 0; i < limit; i++)
        {
            var entry = collapsingRows[i];
            group.Add(entry);
            _exitingGroups.Remove(entry.Id);

            if (_active.TryGetValue(entry.Id, out var existing))
            {
                existing.Exiting = true;
                existing.TargetHeight = 0.0;
                existing.TargetX = slideToX;
                existing.Delay = 0.0;
                existing.Elapsed = 0.0;
                existing.OpacityDuration = 0.12;
            }
            else
            {
                _active[entry.Id] = new AnimState
                {
                    Height = rowHeight,
                    HeightVel = 0.0,
                    TargetHeight = 0.0,
                    OffsetX = 0.0,
                    VelX = 0.0,
                    TargetX = slideToX,
                    Delay = 0.0,
                    Elapsed = 0.0,
                    OpacityDuration = 0.12,
                    Exiting = true,
                };
            }
        }

        _exitingGroups[parentId] = group;
    }

    /// <summary>Gets any exiting rows currently collapsing under <paramref name="parentId"/>.</summary>
    public bool TryGetExitingGroup(string parentId, out IReadOnlyList<(string Id, TRow Row)> rows)
    {
        if (_exitingGroups.TryGetValue(parentId, out var list) && list.Count > 0)
        {
            rows = list;
            return true;
        }
        rows = Array.Empty<(string, TRow)>();
        return false;
    }

    /// <summary>Wraps <paramref name="innerRow"/> in an accordion host when <paramref name="rowId"/> is animating.</summary>
    public Node WrapIfAnimating(string rowId, Node innerRow, bool isExiting = false)
    {
        if (!_active.TryGetValue(rowId, out var anim))
        {
            return innerRow;
        }

        var wrap = new Div
        {
            Key = "acc-" + rowId,
            Ref = GetWrapRef(rowId),
            Class = isExiting ? "w-full overflow-hidden pointer-events-none" : "w-full overflow-hidden",
            Style = BuildStyle(anim),
            Children = [innerRow],
        };
        if (isExiting)
        {
            wrap.Attributes["aria-hidden"] = "true";
            wrap.Attributes["data-slot"] = "arc-accordion-exiting";
        }
        return wrap;
    }

    /// <summary>Ensures the 60Hz loop is running whenever there are active row accordion animations.</summary>
    public void SyncLoop(UIRoot? root, ArcMotionLevel motionLevel, Action onExitingSettled)
    {
        _root = root;
        _onExitingSettled = onExitingSettled;

        if (motionLevel != ArcMotionLevel.Full)
        {
            if (_active.Count > 0 || _exitingGroups.Count > 0)
            {
                Cancel();
            }
            return;
        }

        if (_active.Count > 0)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Stops the animation loop and clears all active animations and exiting rows.</summary>
    public void Cancel()
    {
        StopLoop();
        foreach (var id in _active.Keys)
        {
            ClearOverrides(id);
        }
        _active.Clear();
        _exitingGroups.Clear();
    }

    /// <summary>Disposes all refs and active timers on component unmount.</summary>
    public void Dispose()
    {
        Cancel();
        _wrapRefs.Clear();
        _root = null;
        _onExitingSettled = null;
    }

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || _root?.Clock is not { } clock)
        {
            return;
        }
        _tickAction ??= OnTick;
        _frameSchedule = clock.ScheduleFrame(_tickAction);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (_root?.Clock is not { } clock || _active.Count == 0)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        List<string>? done = null;
        bool anyExitingDone = false;

        foreach (var (id, anim) in _active)
        {
            anim.Elapsed += dt;
            bool moving = false;

            if (StepSpring(ref anim.Height, ref anim.HeightVel, anim.TargetHeight, dt, ArcMotionPresets.Smooth, 0.2, 0.8))
            {
                if (anim.Height < 0.0) anim.Height = 0.0;
                moving = true;
            }

            if (anim.Exiting || anim.Elapsed >= anim.Delay)
            {
                var xSpec = anim.Exiting ? ArcMotionPresets.Quick : ArcMotionPresets.Smooth;
                if (StepSpring(ref anim.OffsetX, ref anim.VelX, anim.TargetX, dt, xSpec, 0.1, 0.4))
                {
                    moving = true;
                }
            }
            else
            {
                moving = true;
            }

            double totalOp = anim.Exiting ? anim.OpacityDuration : (anim.Delay + anim.OpacityDuration);
            if (anim.Elapsed < totalOp)
            {
                moving = true;
            }

            if (!moving)
            {
                done ??= new List<string>(4);
                done.Add(id);
                if (anim.Exiting) anyExitingDone = true;
            }
            else
            {
                ApplyOverrides(id, anim);
            }
        }

        if (done is not null)
        {
            for (int i = 0; i < done.Count; i++)
            {
                string id = done[i];
                if (_active.TryGetValue(id, out var finished))
                {
                    _active.Remove(id);
                    if (!finished.Exiting)
                    {
                        ClearOverrides(id);
                    }
                    else if (_wrapRefs.TryGetValue(id, out var wr) && wr.Current is { } el)
                    {
                        el.SetStyleOverride("height", "0px");
                        el.SetStyleOverride("opacity", "0");
                    }
                }
            }
        }

        if (anyExitingDone && _exitingGroups.Count > 0)
        {
            List<string>? finishedGroups = null;
            foreach (var (parentId, list) in _exitingGroups)
            {
                bool stillActive = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (_active.ContainsKey(list[i].Id))
                    {
                        stillActive = true;
                        break;
                    }
                }
                if (!stillActive)
                {
                    finishedGroups ??= new List<string>(2);
                    finishedGroups.Add(parentId);
                }
            }

            if (finishedGroups is not null)
            {
                for (int i = 0; i < finishedGroups.Count; i++)
                {
                    _exitingGroups.Remove(finishedGroups[i]);
                }
                _onExitingSettled?.Invoke();
            }
        }

        if (_active.Count > 0)
        {
            EnsureLoop();
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void ApplyOverrides(string id, AnimState anim)
    {
        if (!_wrapRefs.TryGetValue(id, out var r) || r.Current is not { } el)
        {
            return;
        }
        el.SetStyleOverride("height", FormattableString.Invariant($"{anim.Height:0.##}px"));
        el.SetStyleOverride("overflow", "hidden");
        el.SetStyleOverride("opacity", anim.CurrentOpacity.ToString("0.###", CultureInfo.InvariantCulture));
        el.SetStyleOverride("transform", FormattableString.Invariant($"translateX({anim.OffsetX:0.##}px)"));
    }

    private void ClearOverrides(string id)
    {
        if (_wrapRefs.TryGetValue(id, out var r) && r.Current is { } el)
        {
            // Rest values, not null: the wrapper keeps the start frame it was built with (height 0, opacity 0) until the
            // owner rebuilds, and clearing the overrides would bring that frame back.
            el.SetStyleOverride("height", "auto");
            el.SetStyleOverride("overflow", "visible");
            el.SetStyleOverride("opacity", "1");
            el.SetStyleOverride("transform", "none");
        }
    }

    private static string BuildStyle(AnimState anim) =>
        FormattableString.Invariant(
            $"height: {anim.Height:0.##}px; overflow: hidden; opacity: {anim.CurrentOpacity:0.###}; transform: translateX({anim.OffsetX:0.##}px);");

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }
}
