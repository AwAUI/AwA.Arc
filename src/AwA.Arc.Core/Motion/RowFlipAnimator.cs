using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>
/// Zero-rebuild 60Hz FLIP (First-Last-Invert-Play) row position animator for Arc table,
/// tree-table, and data-grid components.
/// <para>
/// Matches official Arc UI (<c>uiarc.dev</c>) motion physics: rows glide smoothly between sort/reorder
/// positions via <see cref="ArcMotionPresets.Smooth"/> (<c>visualDuration: 0.40s, bounce: 0</c>, critically
/// damped with velocity-preserving interruption) using imperative <see cref="Element.SetStyleOverride"/>
/// updates (zero per-frame VDOM rebuilds, zero idle timers).
/// </para>
/// </summary>
public sealed class RowFlipAnimator
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private sealed class RowMotionState
    {
        public double OffsetY;
        public double VelocityY;
        public double BaseY;
        public bool IsAbsolute;
        public bool HasFade;
        public double FadeElapsed;
        public double FadeDelay;
        public double FadeDuration;
    }

    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _lastCommittedY = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _currentLogicalY = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RowMotionState> _active = new(StringComparer.Ordinal);
    private readonly HashSet<string> _visibleIdsScratch = new(StringComparer.Ordinal);

    private readonly Dictionary<string, (double VisualY, double VelocityY)> _pendingSnapshot = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pendingFadeIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _pendingFadeDelays = new(StringComparer.Ordinal);

    private UIRoot? _root;
    private Element? _hostElement;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _hasCommittedOnce;
    private bool _afterLayoutPending;
    private bool _pendingAnimate;
    private bool _pendingAbsolute;
    private bool _pendingFadeNewRows;
    private SpringSpec _spring = ArcMotionPresets.Smooth;

    /// <summary>True only while a FLIP row glide or reveal animation timer is actively running.</summary>
    public bool IsAnimating => _frameSchedule is not null;

    /// <summary>Number of rows currently animating.</summary>
    public int ActiveRowCount => _active.Count;

    /// <summary>Spring preset used for FLIP gliding (defaults to <see cref="ArcMotionPresets.Smooth"/>).</summary>
    public SpringSpec Spring
    {
        get => _spring;
        set => _spring = value;
    }

    /// <summary>Returns a stable <see cref="Ref{Element}"/> for the given <paramref name="rowId"/>.</summary>
    public Ref<Element> GetRowRef(string rowId)
    {
        if (!_rowRefs.TryGetValue(rowId, out var r))
        {
            r = new Ref<Element>();
            _rowRefs[rowId] = r;
        }
        return r;
    }

    /// <summary>
    /// Captures the current visual Y position and velocity of every visible row BEFORE a sort/reorder
    /// state update commits. Safe to call repeatedly during rapid mid-flight clicks (preserves velocity).
    /// </summary>
    public void CaptureBeforeReorder(Element? hostElement = null, bool fadeNewRows = false, bool includeTransforms = false)
    {
        if (!_hasCommittedOnce)
        {
            return;
        }

        _pendingSnapshot.Clear();
        _pendingFadeIds.Clear();
        _pendingFadeDelays.Clear();
        _pendingFadeNewRows = fadeNewRows;

        Element? host = hostElement ?? _hostElement;
        double hostTop = host is not null && host.BoundingRect.Height > 0.5f
            ? (includeTransforms ? host.GetBoundingClientRect().Top : host.BoundingRect.Top)
            : double.NaN;

        foreach (var (id, logicalY) in _currentLogicalY)
        {
            double layoutY = logicalY;
            if (!_pendingAbsolute &&
                !double.IsNaN(hostTop) &&
                _rowRefs.TryGetValue(id, out var rowRef) &&
                rowRef.Current is { } el &&
                el.BoundingRect.Height > 0.5f)
            {
                layoutY = (includeTransforms ? el.GetBoundingClientRect().Top : el.BoundingRect.Top) - hostTop;
            }
            else if (_lastCommittedY.TryGetValue(id, out double committed))
            {
                layoutY = committed;
            }

            double curOffset = 0.0;
            double curVel = 0.0;
            if (!includeTransforms && _active.TryGetValue(id, out var anim))
            {
                curOffset = anim.OffsetY;
                curVel = anim.VelocityY;
            }

            _pendingSnapshot[id] = (layoutY + curOffset, curVel);
        }

        _pendingAnimate = _pendingSnapshot.Count > 0;
    }

    /// <summary>
    /// Marks specific newly-expanding child row IDs for official Arc staggered reveal
    /// (<c>18ms</c> stagger up to 8 rows, matching <c>TreeTable</c>).
    /// </summary>
    public void MarkStaggeredReveal(IReadOnlyList<string> rowIds, double staggerSeconds = 0.018, int maxStaggerIndex = 8)
    {
        for (int i = 0; i < rowIds.Count; i++)
        {
            string id = rowIds[i];
            _pendingFadeIds.Add(id);
            _pendingFadeDelays[id] = Math.Min(i, maxStaggerIndex) * staggerSeconds;
        }
    }

    /// <summary>Begins tracking visible rows for the current <c>Build()</c> pass.</summary>
    public void BeginBuild(bool isAbsolutePositioned = false)
    {
        _currentLogicalY.Clear();
        _visibleIdsScratch.Clear();
        _pendingAbsolute = isAbsolutePositioned;
    }

    /// <summary>Registers a materialized row's logical Y coordinate for the current <c>Build()</c> pass.</summary>
    public void RegisterRow(string rowId, double logicalY)
    {
        _currentLogicalY[rowId] = logicalY;
        _visibleIdsScratch.Add(rowId);
    }

    /// <summary>
    /// Finalizes the build pass. Schedules a same-frame post-layout FLIP pass via
    /// <see cref="UIRoot.RequestAfterLayout"/> when a reorder was captured and motion is <see cref="ArcMotionLevel.Full"/>.
    /// </summary>
    public void EndBuild(UIRoot? root, Element? hostElement, ArcMotionLevel motionLevel)
    {
        _root = root;
        if (hostElement is not null)
        {
            _hostElement = hostElement;
        }

        // Keep ref cache bounded to visible rows for 5,000+ row virtualized tables.
        if (_rowRefs.Count > _visibleIdsScratch.Count * 2 + 64)
        {
            List<string>? toRemove = null;
            foreach (var key in _rowRefs.Keys)
            {
                if (!_visibleIdsScratch.Contains(key) && !_active.ContainsKey(key))
                {
                    toRemove ??= new List<string>(32);
                    toRemove.Add(key);
                }
            }
            if (toRemove is not null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    _rowRefs.Remove(toRemove[i]);
                }
            }
        }

        if (motionLevel != ArcMotionLevel.Full)
        {
            Cancel();
            CommitLogicalPositionsOnly();
            return;
        }

        if (!_hasCommittedOnce)
        {
            CommitLogicalPositionsOnly();
            _hasCommittedOnce = true;
            if (root is not null && !_afterLayoutPending)
            {
                _afterLayoutPending = true;
                root.RequestAfterLayout(OnAfterLayoutCommit);
            }
            return;
        }

        if (!_pendingAnimate && _pendingFadeIds.Count == 0)
        {
            // Keep base positions up to date on non-reorder builds (scroll, hover, selection)
            // without disturbing any in-flight animation.
            if (!IsAnimating)
            {
                CommitLogicalPositionsOnly();
            }
            return;
        }

        if (root is null)
        {
            // No mounted root yet: fall back cleanly without timers.
            _pendingAnimate = false;
            _pendingSnapshot.Clear();
            _pendingFadeIds.Clear();
            CommitLogicalPositionsOnly();
            return;
        }

        if (!_afterLayoutPending)
        {
            _afterLayoutPending = true;
            root.RequestAfterLayout(OnAfterLayoutCommit);
        }
    }

    /// <summary>Stops any active animation loop and clears all imperative style overrides.</summary>
    public void Cancel()
    {
        StopLoop();
        ClearAllOverrides();
        _active.Clear();
        _pendingSnapshot.Clear();
        _pendingFadeIds.Clear();
        _pendingFadeDelays.Clear();
        _pendingAnimate = false;
        _afterLayoutPending = false;
    }

    /// <summary>Resets all state on component unmount.</summary>
    public void Dispose()
    {
        Cancel();
        _rowRefs.Clear();
        _lastCommittedY.Clear();
        _currentLogicalY.Clear();
        _visibleIdsScratch.Clear();
        _root = null;
        _hostElement = null;
        _hasCommittedOnce = false;
    }

    /// <summary>Reads the current animated offset for a row (useful for tests &amp; diagnostics).</summary>
    public double GetCurrentOffsetY(string rowId)
        => _active.TryGetValue(rowId, out var state) ? state.OffsetY : 0.0;

    private void CommitLogicalPositionsOnly()
    {
        _lastCommittedY.Clear();
        foreach (var (id, y) in _currentLogicalY)
        {
            _lastCommittedY[id] = y;
        }
    }

    private void OnAfterLayoutCommit()
    {
        _afterLayoutPending = false;
        if (_root is null)
        {
            return;
        }

        double hostTop = _hostElement is not null && _hostElement.BoundingRect.Height > 0.5f
            ? _hostElement.BoundingRect.Top
            : double.NaN;

        bool anyMoving = false;
        bool shouldAnimate = _pendingAnimate || _pendingFadeIds.Count > 0;

        // First clear stale overrides for rows no longer visible
        if (_active.Count > 0)
        {
            List<string>? stale = null;
            foreach (var id in _active.Keys)
            {
                if (!_currentLogicalY.ContainsKey(id))
                {
                    stale ??= new List<string>(8);
                    stale.Add(id);
                }
            }
            if (stale is not null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    ClearRowOverride(stale[i]);
                    _active.Remove(stale[i]);
                }
            }
        }

        _lastCommittedY.Clear();

        foreach (var (id, logicalY) in _currentLogicalY)
        {
            double newLayoutY = logicalY;
            if (!_pendingAbsolute &&
                !double.IsNaN(hostTop) &&
                _rowRefs.TryGetValue(id, out var rowRef) &&
                rowRef.Current is { } el &&
                el.BoundingRect.Height > 0.5f)
            {
                newLayoutY = el.BoundingRect.Top - hostTop;
            }
            _lastCommittedY[id] = newLayoutY;

            if (!shouldAnimate)
            {
                continue;
            }

            if (_pendingSnapshot.TryGetValue(id, out var prev))
            {
                double deltaY = prev.VisualY - newLayoutY;
                if (Math.Abs(deltaY) > 0.5 || Math.Abs(prev.VelocityY) > 1.0)
                {
                    _active[id] = new RowMotionState
                    {
                        OffsetY = deltaY,
                        VelocityY = prev.VelocityY,
                        BaseY = _pendingAbsolute ? logicalY : 0.0,
                        IsAbsolute = _pendingAbsolute,
                    };
                    anyMoving = true;
                }
                else if (_active.Remove(id))
                {
                    ClearRowOverride(id);
                }
            }
            else if (_pendingFadeIds.Contains(id))
            {
                double delay = _pendingFadeDelays.TryGetValue(id, out double d) ? d : 0.0;
                _active[id] = new RowMotionState
                {
                    OffsetY = -5.0,
                    VelocityY = 0.0,
                    BaseY = _pendingAbsolute ? logicalY : 0.0,
                    IsAbsolute = _pendingAbsolute,
                    HasFade = true,
                    FadeElapsed = 0.0,
                    FadeDelay = delay,
                    FadeDuration = 0.24,
                };
                anyMoving = true;
            }
            else if (_pendingFadeNewRows && _pendingSnapshot.Count > 0)
            {
                _active[id] = new RowMotionState
                {
                    OffsetY = 0.0,
                    VelocityY = 0.0,
                    BaseY = _pendingAbsolute ? logicalY : 0.0,
                    IsAbsolute = _pendingAbsolute,
                    HasFade = true,
                    FadeElapsed = 0.0,
                    FadeDelay = 0.0,
                    FadeDuration = 0.24,
                };
                anyMoving = true;
            }
        }

        _pendingAnimate = false;
        _pendingSnapshot.Clear();
        _pendingFadeIds.Clear();
        _pendingFadeDelays.Clear();
        _pendingFadeNewRows = false;

        if (anyMoving || _active.Count > 0)
        {
            // Apply initial INVERT transforms synchronously BEFORE paint in this exact frame (0-frame flash!).
            ApplyAllOverrides();
            _hasLastTickTime = false;
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || _root?.Clock is not { } clock)
        {
            return;
        }
        _tickAction ??= OnTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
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
        if (dt <= 0.0005 || dt > 0.08)
        {
            dt = 0.016;
        }

        List<string>? settled = null;

        foreach (var (id, state) in _active)
        {
            bool rowMoving = false;

            if (Math.Abs(state.OffsetY) > 0.2 || Math.Abs(state.VelocityY) > 0.8)
            {
                var (nextDisp, nextVel) = SpringSolver.Evaluate(_spring, state.OffsetY, state.VelocityY, dt);
                if (Math.Abs(nextDisp) <= 0.2 && Math.Abs(nextVel) <= 0.8)
                {
                    state.OffsetY = 0.0;
                    state.VelocityY = 0.0;
                }
                else
                {
                    state.OffsetY = nextDisp;
                    state.VelocityY = nextVel;
                    rowMoving = true;
                }
            }
            else
            {
                state.OffsetY = 0.0;
                state.VelocityY = 0.0;
            }

            if (state.HasFade)
            {
                state.FadeElapsed += dt;
                if (state.FadeElapsed < state.FadeDelay + state.FadeDuration)
                {
                    rowMoving = true;
                }
                else
                {
                    state.HasFade = false;
                }
            }

            if (!rowMoving)
            {
                settled ??= new List<string>(8);
                settled.Add(id);
            }
        }

        if (settled is not null)
        {
            for (int i = 0; i < settled.Count; i++)
            {
                string id = settled[i];
                _active.Remove(id);
                ClearRowOverride(id);
            }
        }

        ApplyAllOverrides();

        if (_active.Count > 0)
        {
            EnsureLoop();
        }
    }

    private void ApplyAllOverrides()
    {
        foreach (var (id, state) in _active)
        {
            if (!_rowRefs.TryGetValue(id, out var rowRef) || rowRef.Current is not { } el)
            {
                continue;
            }

            double y = state.IsAbsolute ? state.BaseY + state.OffsetY : state.OffsetY;
            if (state.IsAbsolute || Math.Abs(state.OffsetY) > 0.05)
            {
                el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({y:0.##}px)"));
            }
            else
            {
                el.SetStyleOverride("transform", null);
            }

            if (state.HasFade)
            {
                double raw = (state.FadeElapsed - state.FadeDelay) / Math.Max(0.01, state.FadeDuration);
                double t = Math.Clamp(raw, 0.0, 1.0);
                // Arc ease-enter: cubic-bezier(0.16, 1, 0.3, 1) approximation (smooth ease-out)
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                el.SetStyleOverride("opacity", eased.ToString("0.###", CultureInfo.InvariantCulture));
            }
            else
            {
                el.SetStyleOverride("opacity", null);
            }
        }
    }

    private void ClearRowOverride(string id)
    {
        if (_rowRefs.TryGetValue(id, out var rowRef) && rowRef.Current is { } el)
        {
            el.SetStyleOverride("transform", null);
            el.SetStyleOverride("opacity", null);
        }
    }

    private void ClearAllOverrides()
    {
        foreach (var id in _active.Keys)
        {
            ClearRowOverride(id);
        }
    }
}
