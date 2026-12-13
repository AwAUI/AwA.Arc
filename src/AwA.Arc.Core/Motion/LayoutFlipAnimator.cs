using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>
/// Zero-rebuild 60Hz 2D FLIP (First-Last-Invert-Play) layout animator for masonry, bento tile,
/// and responsive grid panels (<see cref="WaterfallPanel"/>, <see cref="TilePanel"/>, etc.).
/// <para>
/// Captures each keyed item's visual (X, Y) position and in-flight spring velocity before a layout
/// change commits, measures its post-layout position in <see cref="UIRoot.RequestAfterLayout"/>,
/// synchronously inverts via imperative <see cref="Element.SetStyleOverride"/> (<c>translate3d</c>)
/// before paint (zero-frame flash), and springs smoothly to rest on <see cref="ArcMotionPresets.Smooth"/>
/// with velocity-preserving interruption, zero per-frame VDOM rebuilds, and zero idle timers.
/// </para>
/// </summary>
public sealed class LayoutFlipAnimator : IDisposable
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private sealed class ItemMotionState
    {
        public double OffsetX;
        public double OffsetY;
        public double VelocityX;
        public double VelocityY;
        public bool HasEnter;
        public double EnterElapsed;
        public double EnterDuration;
    }

    private readonly Dictionary<string, Ref<Element>> _itemRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (double X, double Y)> _lastCommittedPos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (double VisualX, double VisualY, double Vx, double Vy)> _pendingSnapshot = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ItemMotionState> _active = new(StringComparer.Ordinal);
    private readonly HashSet<string> _currentIds = new(StringComparer.Ordinal);

    private UIRoot? _root;
    private Element? _hostElement;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _hasCommittedOnce;
    private bool _afterLayoutPending;
    private bool _pendingAnimate;
    private bool _pendingFadeEntering;
    private SpringSpec _spring = ArcMotionPresets.Smooth;

    /// <summary>True only while a 2D FLIP or entrance animation timer is actively scheduled.</summary>
    public bool IsAnimating => _frameSchedule is not null;

    /// <summary>Number of items currently animating.</summary>
    public int ActiveItemCount => _active.Count;

    /// <summary>Spring curve used for 2D position gliding (defaults to <see cref="ArcMotionPresets.Smooth"/>).</summary>
    public SpringSpec Spring
    {
        get => _spring;
        set => _spring = value;
    }

    /// <summary>Returns a stable <see cref="Ref{Element}"/> for the given <paramref name="itemId"/>.</summary>
    public Ref<Element> GetItemRef(string itemId)
    {
        if (!_itemRefs.TryGetValue(itemId, out var r))
        {
            r = new Ref<Element>();
            _itemRefs[itemId] = r;
        }
        return r;
    }

    /// <summary>Reads the current animated offset for <paramref name="itemId"/> (useful for tests &amp; diagnostics).</summary>
    public (double OffsetX, double OffsetY) GetCurrentOffset(string itemId)
        => _active.TryGetValue(itemId, out var state) ? (state.OffsetX, state.OffsetY) : (0.0, 0.0);

    /// <summary>Starts tracking visible item keys for the current <c>Build()</c> pass.</summary>
    public void BeginBuild()
    {
        _currentIds.Clear();
    }

    /// <summary>Registers a keyed item participating in the current <c>Build()</c> pass.</summary>
    public void RegisterItem(string itemId)
    {
        _currentIds.Add(itemId);
    }

    /// <summary>
    /// Finalizes the build pass. When <paramref name="layoutChanged"/> is true and <paramref name="motionLevel"/>
    /// is <see cref="ArcMotionLevel.Full"/>, snapshots current visual coordinates and velocities (supporting
    /// mid-flight interruption) and schedules a same-frame post-layout 2D FLIP pass.
    /// </summary>
    public void EndBuild(
        UIRoot? root,
        Element? hostElement,
        ArcMotionLevel motionLevel,
        bool layoutChanged,
        bool fadeEnteringItems = true)
    {
        _root = root;
        if (hostElement is not null)
        {
            _hostElement = hostElement;
        }

        // Prune refs for items that are no longer mounted and no longer animating.
        if (_itemRefs.Count > _currentIds.Count * 2 + 32)
        {
            List<string>? toRemove = null;
            foreach (var key in _itemRefs.Keys)
            {
                if (!_currentIds.Contains(key) && !_active.ContainsKey(key))
                {
                    toRemove ??= new List<string>(16);
                    toRemove.Add(key);
                }
            }
            if (toRemove is not null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    _itemRefs.Remove(toRemove[i]);
                }
            }
        }

        if (motionLevel != ArcMotionLevel.Full)
        {
            Cancel();
            if (root is not null && !_afterLayoutPending)
            {
                _afterLayoutPending = true;
                root.RequestAfterLayout(OnAfterLayoutCommit);
            }
            return;
        }

        if (!_hasCommittedOnce)
        {
            if (root is not null && !_afterLayoutPending)
            {
                _afterLayoutPending = true;
                root.RequestAfterLayout(OnAfterLayoutCommit);
            }
            return;
        }

        if (!layoutChanged)
        {
            return;
        }

        CaptureCurrentVisualSnapshot(fadeEnteringItems);

        if (root is null)
        {
            _pendingAnimate = false;
            _pendingSnapshot.Clear();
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
        _pendingAnimate = false;
        _pendingFadeEntering = false;
        _afterLayoutPending = false;
    }

    /// <summary>Disposes timers and releases all element references on unmount.</summary>
    public void Dispose()
    {
        Cancel();
        _itemRefs.Clear();
        _lastCommittedPos.Clear();
        _currentIds.Clear();
        _root = null;
        _hostElement = null;
        _hasCommittedOnce = false;
    }

    private void CaptureCurrentVisualSnapshot(bool fadeEnteringItems)
    {
        _pendingSnapshot.Clear();
        _pendingFadeEntering = fadeEnteringItems;

        var host = _hostElement;
        bool hasHost = host is { IsAttached: true } && host.BoundingRect.IsFinite;
        double hostLeft = hasHost ? host!.BoundingRect.Left : 0.0;
        double hostTop = hasHost ? host!.BoundingRect.Top : 0.0;

        foreach (var (id, committed) in _lastCommittedPos)
        {
            double layoutX = committed.X;
            double layoutY = committed.Y;
            if (hasHost &&
                _itemRefs.TryGetValue(id, out var itemRef) &&
                itemRef.Current is { IsAttached: true } el &&
                el.BoundingRect.IsFinite &&
                el.BoundingRect.Width > 0.5f &&
                el.BoundingRect.Height > 0.5f)
            {
                layoutX = el.BoundingRect.Left - hostLeft;
                layoutY = el.BoundingRect.Top - hostTop;
            }

            double curOx = 0.0;
            double curOy = 0.0;
            double curVx = 0.0;
            double curVy = 0.0;
            if (_active.TryGetValue(id, out var anim))
            {
                curOx = anim.OffsetX;
                curOy = anim.OffsetY;
                curVx = anim.VelocityX;
                curVy = anim.VelocityY;
            }

            _pendingSnapshot[id] = (layoutX + curOx, layoutY + curOy, curVx, curVy);
        }

        _pendingAnimate = _pendingSnapshot.Count > 0;
    }

    private void OnAfterLayoutCommit()
    {
        _afterLayoutPending = false;
        if (_root is null)
        {
            return;
        }

        var host = _hostElement;
        bool hasHost = host is { IsAttached: true } && host.BoundingRect.IsFinite;
        double hostLeft = hasHost ? host!.BoundingRect.Left : 0.0;
        double hostTop = hasHost ? host!.BoundingRect.Top : 0.0;

        bool shouldAnimate = _pendingAnimate;
        bool anyMoving = false;

        // Clear stale overrides for items that left the container.
        if (_active.Count > 0)
        {
            List<string>? stale = null;
            foreach (var id in _active.Keys)
            {
                if (!_currentIds.Contains(id))
                {
                    stale ??= new List<string>(8);
                    stale.Add(id);
                }
            }
            if (stale is not null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    ClearItemOverride(stale[i]);
                    _active.Remove(stale[i]);
                }
            }
        }

        _lastCommittedPos.Clear();

        foreach (var id in _currentIds)
        {
            if (!_itemRefs.TryGetValue(id, out var itemRef) ||
                itemRef.Current is not { IsAttached: true } el ||
                !el.BoundingRect.IsFinite)
            {
                continue;
            }

            double newX = hasHost ? el.BoundingRect.Left - hostLeft : el.BoundingRect.Left;
            double newY = hasHost ? el.BoundingRect.Top - hostTop : el.BoundingRect.Top;
            _lastCommittedPos[id] = (newX, newY);

            if (!shouldAnimate)
            {
                continue;
            }

            if (_pendingSnapshot.TryGetValue(id, out var prev))
            {
                double dx = prev.VisualX - newX;
                double dy = prev.VisualY - newY;
                if (Math.Abs(dx) > 0.5 || Math.Abs(dy) > 0.5 || Math.Abs(prev.Vx) > 1.0 || Math.Abs(prev.Vy) > 1.0)
                {
                    _active[id] = new ItemMotionState
                    {
                        OffsetX = dx,
                        OffsetY = dy,
                        VelocityX = prev.Vx,
                        VelocityY = prev.Vy,
                    };
                    anyMoving = true;
                }
                else if (_active.Remove(id))
                {
                    ClearItemOverride(id);
                }
            }
            else if (_pendingFadeEntering && _pendingSnapshot.Count > 0)
            {
                _active[id] = new ItemMotionState
                {
                    OffsetX = 0.0,
                    OffsetY = 6.0,
                    VelocityX = 0.0,
                    VelocityY = 0.0,
                    HasEnter = true,
                    EnterElapsed = 0.0,
                    EnterDuration = 0.24,
                };
                anyMoving = true;
            }
        }

        _hasCommittedOnce = _lastCommittedPos.Count > 0;
        _pendingAnimate = false;
        _pendingFadeEntering = false;
        _pendingSnapshot.Clear();

        if (anyMoving || _active.Count > 0)
        {
            // Synchronously apply initial INVERT transforms BEFORE paint (zero-frame flash).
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
            bool moving = false;

            if (Math.Abs(state.OffsetX) > 0.2 || Math.Abs(state.VelocityX) > 0.8)
            {
                var (nx, vx) = SpringSolver.Evaluate(_spring, state.OffsetX, state.VelocityX, dt);
                if (Math.Abs(nx) <= 0.2 && Math.Abs(vx) <= 0.8)
                {
                    state.OffsetX = 0.0;
                    state.VelocityX = 0.0;
                }
                else
                {
                    state.OffsetX = nx;
                    state.VelocityX = vx;
                    moving = true;
                }
            }
            else
            {
                state.OffsetX = 0.0;
                state.VelocityX = 0.0;
            }

            if (Math.Abs(state.OffsetY) > 0.2 || Math.Abs(state.VelocityY) > 0.8)
            {
                var (ny, vy) = SpringSolver.Evaluate(_spring, state.OffsetY, state.VelocityY, dt);
                if (Math.Abs(ny) <= 0.2 && Math.Abs(vy) <= 0.8)
                {
                    state.OffsetY = 0.0;
                    state.VelocityY = 0.0;
                }
                else
                {
                    state.OffsetY = ny;
                    state.VelocityY = vy;
                    moving = true;
                }
            }
            else
            {
                state.OffsetY = 0.0;
                state.VelocityY = 0.0;
            }

            if (state.HasEnter)
            {
                state.EnterElapsed += dt;
                if (state.EnterElapsed < state.EnterDuration)
                {
                    moving = true;
                }
                else
                {
                    state.HasEnter = false;
                }
            }

            if (!moving)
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
                ClearItemOverride(id);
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
            if (!_itemRefs.TryGetValue(id, out var itemRef) || itemRef.Current is not { IsAttached: true } el)
            {
                continue;
            }

            if (state.HasEnter)
            {
                double t = Math.Clamp(state.EnterElapsed / Math.Max(0.01, state.EnterDuration), 0.0, 1.0);
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                double scale = 0.96 + 0.04 * eased;
                el.SetStyleOverride("opacity", eased.ToString("0.###", CultureInfo.InvariantCulture));
                el.SetStyleOverride(
                    "transform",
                    FormattableString.Invariant($"translate3d({state.OffsetX:0.##}px, {state.OffsetY:0.##}px, 0) scale({scale:0.####})"));
            }
            else
            {
                el.SetStyleOverride("opacity", null);
                if (Math.Abs(state.OffsetX) > 0.05 || Math.Abs(state.OffsetY) > 0.05)
                {
                    el.SetStyleOverride(
                        "transform",
                        FormattableString.Invariant($"translate3d({state.OffsetX:0.##}px, {state.OffsetY:0.##}px, 0)"));
                }
                else
                {
                    el.SetStyleOverride("transform", null);
                }
            }
        }
    }

    private void ClearItemOverride(string id)
    {
        if (_itemRefs.TryGetValue(id, out var itemRef) && itemRef.Current is { } el)
        {
            el.SetStyleOverride("transform", null);
            el.SetStyleOverride("opacity", null);
        }
    }

    private void ClearAllOverrides()
    {
        foreach (var id in _active.Keys)
        {
            ClearItemOverride(id);
        }
    }
}
