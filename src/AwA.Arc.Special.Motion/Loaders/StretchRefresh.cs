using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A feed that refreshes when it is pulled down past its top (1:1 AwAUI port of official TKCode.Arc StretchRefresh).
/// <para>
/// A header with title, rise-swapping subtitle, and 36 px round refresh button sits over a muted well; the rows lie on a
/// surface sheet that covers the well. Pulling the sheet down at the top of the feed (mouse, pen, touch, or wheel/trackpad
/// scrolling up) moves it with rubber-band resistance <c>280·d / (d + 400)</c> while the sheet's top corners peel to 26 px,
/// rows spread apart (<c>index · tension · 0.05</c>), and a 72 × 3 pill line grows from its centre until it reaches full
/// length exactly at <see cref="Threshold"/>. Releasing past it runs <see cref="RefreshHandler"/> (or <see cref="OnRefresh"/>
/// / built-in sample feed): the sheet rests at 60 px, the line runs back and forth, and the header glyph spins; on completion
/// the result shows with a stroke-drawn check (or cross on failure), new rows drop in staggered while surviving rows FLIP-slide,
/// and the sheet springs back.
/// </para>
/// <para>
/// All continuous animations (pull, spring return, peel radius, meter fill/run/over-stretch, header icon spin/swap,
/// status mark stroke-draw, row spread, FLIP slide, and row entrance) run via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> and imperative <see cref="Element.SetStyleOverride"/> with ZERO
/// per-frame DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class StretchRefresh : Component
{
    private const double FrameDt = 0.016;

    private struct ScalarSpring
    {
        public double Value;
        public double Velocity;
        public double Target;
        public SpringSpec Spec;
        public bool Active;
        public double DelayRemaining;

        public void Jump(double v)
        {
            Value = v;
            Target = v;
            Velocity = 0;
            Active = false;
            DelayRemaining = 0;
        }

        public void AnimateTo(double target, SpringSpec spec, double delaySeconds = 0, bool instant = false)
        {
            if (instant)
            {
                Jump(target);
                return;
            }
            Target = target;
            Spec = spec;
            DelayRemaining = Math.Max(0, delaySeconds);
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            if (DelayRemaining > 0)
            {
                DelayRemaining -= dt;
                if (DelayRemaining > 0) return true;
                dt = Math.Max(0, -DelayRemaining);
                DelayRemaining = 0;
                if (dt <= 0) return true;
            }

            double dx = Value - Target;
            if (Math.Abs(dx) < 0.002 && Math.Abs(Velocity) < 0.01)
            {
                Value = Target;
                Velocity = 0;
                Active = false;
                return false;
            }

            var (nextDx, nextV) = SpringSolver.Evaluate(Spec, dx, Velocity, dt);
            Value = Target + nextDx;
            Velocity = nextV;
            if (Math.Abs(nextDx) < 0.002 && Math.Abs(nextV) < 0.01)
            {
                Value = Target;
                Velocity = 0;
                Active = false;
                return false;
            }
            return true;
        }
    }

    private enum TweenEase : byte
    {
        Linear,
        EaseOut,
        Standard,
        Enter,
    }

    private struct ScalarTween
    {
        public double Value;
        public double From;
        public double To;
        public double Elapsed;
        public double Duration;
        public double DelayRemaining;
        public TweenEase Ease;
        public bool Active;

        public void Jump(double v)
        {
            Value = v;
            From = v;
            To = v;
            Elapsed = 0;
            Duration = 0;
            DelayRemaining = 0;
            Active = false;
        }

        public void AnimateTo(double target, double durationSeconds, TweenEase ease, double delaySeconds = 0, bool instant = false)
        {
            if (instant || durationSeconds <= 0)
            {
                Jump(target);
                return;
            }
            From = Value;
            To = target;
            Elapsed = 0;
            Duration = durationSeconds;
            DelayRemaining = Math.Max(0, delaySeconds);
            Ease = ease;
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            if (DelayRemaining > 0)
            {
                DelayRemaining -= dt;
                if (DelayRemaining > 0) return true;
                dt = Math.Max(0, -DelayRemaining);
                DelayRemaining = 0;
                if (dt <= 0) return true;
            }

            Elapsed += dt;
            double t = Math.Clamp(Elapsed / Duration, 0.0, 1.0);
            double e = Ease switch
            {
                TweenEase.EaseOut => StretchRefreshMath.EaseOut(t),
                TweenEase.Standard => StretchRefreshMath.EaseStandard(t),
                TweenEase.Enter => StretchRefreshMath.EaseEnter(t),
                _ => t,
            };
            Value = From + (To - From) * e;
            if (t >= 1.0)
            {
                Value = To;
                Active = false;
                return false;
            }
            return true;
        }
    }

    private sealed class RowMotionState
    {
        public Ref<Element> Ref = new();
        public int Index;
        public double LastMeasuredTop = double.NaN;
        public ScalarSpring Slide;
        public ScalarSpring EnterY;
        public ScalarSpring EnterScale;
        public ScalarTween EnterFade;
        public bool EnterFull;

        public RowMotionState()
        {
            EnterScale.Jump(1.0);
            EnterFade.Jump(1.0);
        }

        public double DrawnTop(Element? el)
        {
            double top = el is { IsAttached: true } attached
                ? attached.BoundingRect.Top
                : (double.IsNaN(LastMeasuredTop) ? 0.0 : LastMeasuredTop);
            return top + Slide.Value;
        }
    }

    private readonly StretchRefreshMachine _machine = new();
    private readonly StretchRefreshPullGesture _gesture = new();
    private readonly ScrollController _scrollController = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerRef = new();
    private readonly Ref<Element> _wellRef = new();
    private readonly Ref<Element> _anchorRef = new();
    private readonly Ref<Element> _meterSurfaceRef = new();
    private readonly Ref<Element> _markHostRef = new();
    private readonly Ref<Element> _markSurfaceRef = new();
    private readonly Ref<Element> _statusWrapRef = new();
    private readonly Ref<Element> _headerIconSurfaceRef = new();
    private readonly Ref<Element> _buttonRef = new();
    private readonly Ref<Element> _sheetRef = new();
    private readonly Ref<Element> _sheetSurfaceRef = new();
    private readonly Ref<Element> _scrollerRef = new();

    private readonly State<int> _itemsRevision = new(0);
    private readonly Dictionary<object, RowMotionState> _rowMotions = new();
    private readonly List<object> _orderedKeys = new();
    private readonly List<object?> _orderedItems = new();
    private readonly HashSet<object> _knownKeys = new();

    private StretchRefreshTextSwap? _statusSwap;
    private StretchRefreshTextSwap? _subtitleSwap;

    private StretchRefreshSampleFeed? _builtinFeed;
    private IEnumerable? _observedSource;
    private INotifyCollectionChanged? _observedNotify;
    private IReadOnlyList<StretchRefreshActivity>? _lastLegacyItems;
    private string? _lastPropSubtitle;
    private string? _activeSubtitle;

    private IDisposable? _tickTimer;
    private CancellationTokenSource? _workCts;
    private int _cycle;
    private double _clockSeconds;
    private long _dragPointerId = -1;
    private bool _buttonHovered;
    private bool _buttonPressed;

    // Sheet & tension motion
    private ScalarSpring _y;
    private ScalarSpring _tension;
    private double _lastPeelRadius = -1;
    private double _lastInnerRadius = -1;

    // Meter motion
    private ScalarSpring _trackScale;
    private ScalarTween _trackScaleTween;
    private bool _trackScaleUsesTween;
    private ScalarTween _trackOpacity;
    private ScalarTween _fillOpacity;
    private ScalarTween _runOpacity;
    private ScalarTween _armedMix;
    private double _runTime;
    private double _runPulse;
    private double _runPosition;
    private double _runPulseOpacity = 1.0;
    private bool _runLoopActive;

    // Header icon motion
    private StretchRefreshHeaderIconKind _headerIconKind = StretchRefreshHeaderIconKind.Idle;
    private StretchRefreshHeaderIconKind? _headerIconLeavingKind;
    private ScalarTween _headerIconFade;
    private ScalarSpring _headerIconScale;
    private ScalarTween _headerIconLeavingFade;
    private double _spinAngle;
    private double _spinOpacity = 1.0;
    private bool _spinLoopActive;
    private bool _headerIconFull;

    // Status mark motion
    private bool _markVisible;
    private bool _markFailed;
    private bool _markFull;
    private ScalarTween _markFade;
    private ScalarSpring _markScale;
    private ScalarTween _markProgress;

    // Cycle & wheel timers (driven on Root.Clock for deterministic ManualUIClock testing)
    private double _wheelIdleRemaining = -1;
    private double _builtinRefreshRemaining = -1;
    private StretchRefreshTrigger _builtinRefreshTrigger;
    private int _builtinRefreshCycle;
    private double _sheetReturnRemaining = -1;
    private double _settleRemaining = -1;
    private int _settleCycle;

    // Cached visual state to avoid redundant work
    private bool _builtInitialized;
    private bool _suppressCollectionSync;
    private double _lastViewportWidth = double.NaN;

    public StretchRefresh()
    {
        _trackScale.Jump(1.0);
        _trackScaleTween.Jump(1.0);
        _trackOpacity.Jump(1.0);
        _fillOpacity.Jump(1.0);
        _runOpacity.Jump(0.0);
        _armedMix.Jump(0.0);
        _headerIconFade.Jump(1.0);
        _headerIconScale.Jump(1.0);
        _headerIconLeavingFade.Jump(0.0);
        _markFade.Jump(0.0);
        _markScale.Jump(1.0);
        _markProgress.Jump(1.0);
    }

    /// <summary>The heading above the feed; also names the feed region for screen readers.</summary>
    public string Title { get; set; } = StretchRefreshSamples.Title;

    /// <summary>A short status under the heading, such as "Updated 12 min ago". Changes rise in.</summary>
    public string? Subtitle { get; set; } = StretchRefreshSamples.InitialSubtitle;

    /// <summary>Backwards-compatible activity list; prefer <see cref="ItemsSource"/> for generic or observable collections.</summary>
    public IReadOnlyList<StretchRefreshActivity>? Items { get; set; }

    /// <summary>The rows, newest first. Supports any <see cref="IEnumerable"/> and animates <see cref="INotifyCollectionChanged"/> updates.</summary>
    public IEnumerable? ItemsSource { get; set; }

    /// <summary>Custom row builder. When null, <see cref="StretchRefreshActivity"/> renders as <see cref="StretchRefreshActivityRow"/> and other items as text.</summary>
    public Func<object, Node>? ItemTemplate { get; set; }

    /// <summary>Stable key for each item across refreshes. Null defaults to <see cref="StretchRefreshActivity.Id"/> or the item itself.</summary>
    public Func<object, object>? ItemKeySelector { get; set; }

    /// <summary>The pull, in px after resistance, that arms a refresh (72 by default).</summary>
    public float Threshold { get; set; } = (float)StretchRefreshMath.DefaultThreshold;

    /// <summary>
    /// Official async refresh handler. Update <see cref="ItemsSource"/> before returning a short result string
    /// (null/empty uses <see cref="StretchRefreshLabels.Done"/>). Throwing enters <see cref="StretchRefreshState.Failed"/>.
    /// </summary>
    public Func<CancellationToken, Task<string?>>? RefreshHandler { get; set; }

    /// <summary>Backwards-compatible synchronous refresh callback returning newly prepended activities.</summary>
    public Func<IReadOnlyList<StretchRefreshActivity>?>? OnRefresh { get; set; }

    /// <summary>Backwards-compatible completion callback receiving the number of prepended items.</summary>
    public Action<int>? OnRefreshCompleted { get; set; }

    /// <summary>Raised when a refresh starts, before the handler runs.</summary>
    public Action<StretchRefreshStartedEventArgs>? OnRefreshStarted { get; set; }

    /// <summary>Raised when a refresh completes (or fails), with the result text or exception.</summary>
    public Action<StretchRefreshCompletedEventArgs>? OnRefreshCompletedDetail { get; set; }

    /// <summary>Raised when a refresh starts (C# event form matching TKCode.Arc).</summary>
    public event EventHandler<StretchRefreshStartedEventArgs>? RefreshStarted;

    /// <summary>Raised when a refresh completes (C# event form matching TKCode.Arc).</summary>
    public event EventHandler<StretchRefreshCompletedEventArgs>? RefreshCompleted;

    /// <summary>Every word the control shows or announces (English by default).</summary>
    private StretchRefreshLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public StretchRefreshLabels Labels
    {
        get => _labelsOverride ?? StretchRefreshLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private StretchRefreshLabels EffectiveLabels =>
        _labelsOverride ?? StretchRefreshLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional motion level override (Full, Reduced, or Off).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Simulated latency used when neither <see cref="RefreshHandler"/> nor custom async timing is supplied (default 1150 ms).</summary>
    public TimeSpan SimulatedLatency { get; set; } = TimeSpan.FromMilliseconds(1150);

    /// <summary>Optional fixed width in logical pixels.</summary>
    public float? Width { get; set; }

    /// <summary>Optional max width in logical pixels (defaults to 376 px when <see cref="Width"/> is unset).</summary>
    public float? MaxWidth { get; set; }

    /// <summary>Optional height in logical pixels (defaults to 368 px).</summary>
    public float? Height { get; set; }

    /// <summary>Optional override forcing frameless narrow mode (auto-enabled when viewport width &lt;= 475 px).</summary>
    public bool? Narrow { get; set; }

    /// <summary>Callback invoked on mount with this instance for imperative control (<see cref="RefreshAsync"/>, <see cref="Reset"/>).</summary>
    public Action<StretchRefresh>? OnReady { get; set; }

    public string? Class { get; set; }

    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Where the control is in its pull and refresh cycle.</summary>
    public StretchRefreshState State => _machine.State;

    /// <summary>True while the refresh work runs (from start until result shows).</summary>
    public bool IsRefreshing => _machine.State == StretchRefreshState.Refreshing;

    /// <summary>True from start of refresh until the sheet has settled back to Idle.</summary>
    public bool IsBusy => _machine.IsBusy;

    /// <summary>How far the sheet is pushed down right now, in logical px (0 at rest, 60 while refreshing).</summary>
    public double PullOffset => _y.Value;

    /// <summary>Current row-spread tension.</summary>
    public double Tension => _tension.Value;

    /// <summary>Current meter track scale (1 normal, 1.12 armed, 0.4 shrunk).</summary>
    public double TrackScale => _trackScaleUsesTween ? _trackScaleTween.Value : _trackScale.Value;

    /// <summary>Current running segment position (0..1.5, or 0.75 under reduced motion).</summary>
    public double RunPosition => _runPosition;

    /// <summary>Current running segment reduced-motion breath opacity (1 at full motion or rest).</summary>
    public double RunPulse => _runPulseOpacity;

    /// <summary>Current header glyph rotation angle in degrees.</summary>
    public double SpinAngle => _spinAngle;

    /// <summary>Whether the built-in sample feed has been modified by a refresh.</summary>
    public bool HasBuiltinChanges => _builtinFeed?.IsChanged ?? false;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool IsMotionOff => EffectiveMotionLevel == ArcMotionLevel.Off;

    private double EffectiveThreshold => double.IsFinite(Threshold) && Threshold > 1 ? Threshold : StretchRefreshMath.DefaultThreshold;

    private bool AtTop => _scrollController.OffsetY <= 0.5;

    private double CatchFrom => _machine.State == StretchRefreshState.Idle && _y.Value > 0.5
        ? StretchRefreshMath.Unresist(_y.Value)
        : 0.0;

    /// <summary>
    /// Runs a refresh programmatically. Returns false immediately when a refresh is already running or settling;
    /// otherwise completes with true when the work ends and the result is showing.
    /// </summary>
    public Task<bool> RefreshAsync() => StartRefresh(StretchRefreshTrigger.Code);

    /// <summary>Resets the built-in sample feed back to the initial 7 entries and initial subtitle.</summary>
    public void Reset()
    {
        if (_builtinFeed is null) return;
        _builtinFeed.Reset();
        SetActiveSubtitle(_builtinFeed.Subtitle, animate: true);
        SyncItemsFromSource(animate: false);
    }

    protected override void OnMount()
    {
        _machine.Threshold = EffectiveThreshold;
        _activeSubtitle = Subtitle;
        _lastPropSubtitle = Subtitle;
        EnsureSourceWired(animate: false);
        OnReady?.Invoke(this);
        Root?.RequestAfterLayout(() =>
        {
            if (!IsMounted) return;
            CaptureRowTops();
            ApplyVisuals();
        });
    }

    protected override void OnUnmount()
    {
        StopTick();
        UnhookSource();
        _workCts?.Cancel();
        _workCts?.Dispose();
        _workCts = null;
        _gesture.Reset();
        _machine.Reset();
        _dragPointerId = -1;
        _wheelIdleRemaining = -1;
        _builtinRefreshRemaining = -1;
        _sheetReturnRemaining = -1;
        _settleRemaining = -1;
        _runLoopActive = false;
        _spinLoopActive = false;
    }

    private void EnsureSourceWired(bool animate, bool triggerRebuild = true)
    {
        IEnumerable targetSource;
        if (ItemsSource is not null)
        {
            targetSource = ItemsSource;
        }
        else if (Items is not null)
        {
            if (!ReferenceEquals(_lastLegacyItems, Items))
            {
                _lastLegacyItems = Items;
            }
            targetSource = Items;
        }
        else
        {
            _builtinFeed ??= new StretchRefreshSampleFeed();
            targetSource = _builtinFeed.Items;
        }

        if (!ReferenceEquals(_observedSource, targetSource))
        {
            UnhookSource();
            _observedSource = targetSource;
            _observedNotify = targetSource as INotifyCollectionChanged;
            if (_observedNotify is not null)
            {
                _observedNotify.CollectionChanged += OnObservedCollectionChanged;
            }
            SyncItemsFromSource(animate: animate && _builtInitialized, triggerRebuild: triggerRebuild);
        }
        else if (!_builtInitialized)
        {
            SyncItemsFromSource(animate: false, triggerRebuild: triggerRebuild);
        }
    }

    private void UnhookSource()
    {
        if (_observedNotify is not null)
        {
            _observedNotify.CollectionChanged -= OnObservedCollectionChanged;
            _observedNotify = null;
        }
        _observedSource = null;
    }

    private void OnObservedCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!IsMounted || _suppressCollectionSync) return;
        SyncItemsFromSource(animate: true);
    }

    private object KeyOf(object? item)
    {
        if (item is null) return NullKey.Instance;
        if (ItemKeySelector is { } selector)
        {
            return selector(item) ?? NullKey.Instance;
        }
        return item is StretchRefreshActivity { Id.Length: > 0 } a ? a.Id : item;
    }

    private void SyncItemsFromSource(bool animate, bool triggerRebuild = true)
    {
        bool shouldAnimate = animate && IsMounted && _builtInitialized && !IsMotionOff;
        bool full = IsFullMotion;

        Dictionary<object, double>? oldTops = null;
        if (shouldAnimate)
        {
            oldTops = new Dictionary<object, double>(_rowMotions.Count);
            foreach (var kv in _rowMotions)
            {
                oldTops[kv.Key] = kv.Value.DrawnTop(kv.Value.Ref.Current);
            }
        }

        var nextKeys = new List<object>();
        var nextItems = new List<object?>();
        var seen = new HashSet<object>();
        var entering = new List<RowMotionState>();

        if (_observedSource is not null)
        {
            foreach (var item in _observedSource)
            {
                var key = KeyOf(item);
                if (!seen.Add(key)) continue;

                if (!_rowMotions.TryGetValue(key, out var rowState))
                {
                    rowState = new RowMotionState();
                    _rowMotions[key] = rowState;
                    if (shouldAnimate && !_knownKeys.Contains(key))
                    {
                        entering.Add(rowState);
                    }
                }
                rowState.Index = nextKeys.Count;
                nextKeys.Add(key);
                nextItems.Add(item);
            }
        }

        // Prune removed keys
        if (_rowMotions.Count > seen.Count)
        {
            var toRemove = new List<object>();
            foreach (var k in _rowMotions.Keys)
            {
                if (!seen.Contains(k)) toRemove.Add(k);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                _rowMotions.Remove(toRemove[i]);
            }
        }

        _orderedKeys.Clear();
        _orderedKeys.AddRange(nextKeys);
        _orderedItems.Clear();
        _orderedItems.AddRange(nextItems);

        _knownKeys.Clear();
        foreach (var k in nextKeys) _knownKeys.Add(k);

        bool wasAtTop = AtTop;
        _builtInitialized = true;
        if (IsMounted)
        {
            if (triggerRebuild)
            {
                _itemsRevision.Update(v => v + 1);
            }
            if (shouldAnimate && (entering.Count > 0 || (oldTops is { Count: > 0 })))
            {
                for (int i = 0; i < entering.Count; i++)
                {
                    double delaySec = StretchRefreshMath.RowEnterDelay.TotalSeconds + StretchRefreshMath.RowEnterStagger.TotalSeconds * i;
                    var row = entering[i];
                    row.EnterFull = full;
                    row.EnterFade.Jump(0.0);
                    row.EnterFade.AnimateTo(1.0, 0.240, TweenEase.Enter, delaySec, instant: false);
                    if (full)
                    {
                        row.EnterY.Jump(-StretchRefreshMath.RowEnterDrop);
                        row.EnterScale.Jump(StretchRefreshMath.RowEnterScale);
                        row.EnterY.AnimateTo(0.0, StretchRefreshMath.EnterYSpring, delaySec, instant: false);
                        row.EnterScale.AnimateTo(1.0, StretchRefreshMath.EnterScaleSpring, delaySec, instant: false);
                    }
                    else
                    {
                        row.EnterY.Jump(0.0);
                        row.EnterScale.Jump(1.0);
                    }
                }

                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    if (wasAtTop && _scrollController.OffsetY > 0.5)
                    {
                        _scrollController.JumpTo(0, 0);
                    }
                    if (oldTops is not null)
                    {
                        for (int i = 0; i < _orderedKeys.Count; i++)
                        {
                            var key = _orderedKeys[i];
                            if (_rowMotions.TryGetValue(key, out var row) && oldTops.TryGetValue(key, out double oldTop))
                            {
                                double newTop = row.Ref.Current is { IsAttached: true } el ? el.BoundingRect.Top : oldTop;
                                double delta = oldTop - newTop;
                                if (Math.Abs(delta) >= 0.5)
                                {
                                    if (full)
                                    {
                                        row.Slide.Jump(delta);
                                        row.Slide.AnimateTo(0.0, StretchRefreshMath.SlideSpring);
                                    }
                                    else
                                    {
                                        row.Slide.Jump(0.0);
                                    }
                                }
                            }
                        }
                    }
                    CaptureRowTops();
                    ApplyRowTransforms();
                    EnsureTicking();
                });
            }
            else
            {
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    CaptureRowTops();
                    ApplyRowTransforms();
                });
            }
        }
    }

    private void CaptureRowTops()
    {
        for (int i = 0; i < _orderedKeys.Count; i++)
        {
            if (_rowMotions.TryGetValue(_orderedKeys[i], out var row) && row.Ref.Current is { IsAttached: true } el)
            {
                row.LastMeasuredTop = el.BoundingRect.Top;
            }
        }
    }

    // -------------------------------------------------------------------------
    // Input: Pointer Pull & Wheel Pull
    // -------------------------------------------------------------------------

    private void OnSheetPointerDown(PointerEvent e)
    {
        if (!_machine.CanPull || _gesture.IsPressed || _gesture.IsWheelPulling)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }

        _dragPointerId = e.PointerId;
        _gesture.Press(e.Position, e.PointerType == PointerType.Touch, AtTop, CatchFrom);
    }

    private void OnSheetPointerMove(PointerEvent e)
    {
        if (!_gesture.IsPressed || e.PointerId != _dragPointerId)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && (e.Buttons & PointerButtons.Left) == 0)
        {
            FinishPointer(e, cancelled: false);
            return;
        }

        switch (_gesture.Move(e.Position, () => AtTop))
        {
            case StretchRefreshPullStep.Started:
                _sheetRef.Current?.SetPointerCapture(e.PointerId);
                BeginPull();
                UpdatePull();
                e.PreventDefault();
                break;
            case StretchRefreshPullStep.Moved:
                UpdatePull();
                e.PreventDefault();
                break;
        }
    }

    private void OnSheetPointerUp(PointerEvent e)
    {
        if (!_gesture.IsPressed || e.PointerId != _dragPointerId)
        {
            return;
        }
        if (_gesture.IsPointerPulling)
        {
            e.PreventDefault();
        }
        FinishPointer(e, cancelled: false);
    }

    private void OnSheetPointerCancel(PointerEvent e)
    {
        if (!_gesture.IsPressed || e.PointerId != _dragPointerId)
        {
            return;
        }
        FinishPointer(e, cancelled: true);
    }

    private void FinishPointer(PointerEvent e, bool cancelled)
    {
        long pointerId = _dragPointerId;
        _dragPointerId = -1;
        bool wasPulling = _gesture.Release();
        if (_sheetRef.Current is { } sheet && sheet.HasPointerCapture(pointerId))
        {
            sheet.ReleasePointerCapture(pointerId);
        }
        if (!wasPulling) return;

        if (cancelled)
        {
            _machine.Cancel();
            SyncStateAttributes();
            SpringBack();
        }
        else
        {
            ReleasePull(StretchRefreshTrigger.Pull);
        }
    }

    private void OnWellWheel(WheelEvent e)
    {
        if (!_machine.CanPull || _gesture.IsPointerPulling)
        {
            return;
        }

        // AwAUI WheelEvent.DeltaY is positive downwards; upwards pull is -DeltaY.
        double upwardsPixels = -e.DeltaY;
        bool wasPulling = _gesture.IsWheelPulling;
        if (!_gesture.Wheel(upwardsPixels, AtTop, TimeSpan.FromSeconds(_clockSeconds), CatchFrom))
        {
            return;
        }

        e.PreventDefault();
        if (!wasPulling)
        {
            BeginPull();
        }
        UpdatePull();
        _wheelIdleRemaining = StretchRefreshMath.WheelIdle.TotalSeconds;
        EnsureTicking();
    }

    private void BeginPull()
    {
        _y.Active = false;
        _y.Velocity = 0;
        _tension.Active = false;
        _tension.Velocity = 0;
    }

    private void UpdatePull()
    {
        _machine.Threshold = EffectiveThreshold;
        double y = StretchRefreshMath.Resist(_gesture.Distance);
        _y.Jump(y);
        _tension.Jump(IsMotionOff ? 0.0 : y);

        var before = _machine.State;
        if (_machine.Pull(y))
        {
            SyncStateAttributes();
            if ((before == StretchRefreshState.Armed) != (_machine.State == StretchRefreshState.Armed))
            {
                ShowArmed(_machine.State == StretchRefreshState.Armed);
            }
        }

        ApplyVisuals();
    }

    private void ReleasePull(StretchRefreshTrigger trigger)
    {
        if (_machine.Release())
        {
            SyncStateAttributes();
            _ = RunCycleAsync(trigger);
            return;
        }
        SyncStateAttributes();
        SpringBack();
    }

    private void SpringBack()
    {
        bool full = IsFullMotion;
        _y.AnimateTo(0.0, StretchRefreshMath.ReturnSpring, instant: !full);
        _tension.AnimateTo(0.0, StretchRefreshMath.RestSpring, instant: !full);
        ShowArmed(false);
        ApplyVisuals();
        EnsureTicking();
    }

    // -------------------------------------------------------------------------
    // Refresh Cycle: Start -> Refreshing -> Done/Failed -> Sheet Return -> Idle
    // -------------------------------------------------------------------------

    private Task<bool> StartRefresh(StretchRefreshTrigger trigger)
    {
        _machine.Threshold = EffectiveThreshold;
        if (!_machine.Trigger())
        {
            return Task.FromResult(false);
        }
        _wheelIdleRemaining = -1;
        _gesture.EndWheel();
        SyncStateAttributes();
        return RunCycleAsync(trigger);
    }

    private async Task<bool> RunCycleAsync(StretchRefreshTrigger trigger)
    {
        int cycle = ++_cycle;
        _workCts?.Cancel();
        _workCts?.Dispose();
        _workCts = new CancellationTokenSource();
        var ct = _workCts.Token;

        ShowRefreshing();
        var startArgs = new StretchRefreshStartedEventArgs(trigger);
        OnRefreshStarted?.Invoke(startArgs);
        RefreshStarted?.Invoke(this, startArgs);

        if (RefreshHandler is { } asyncHandler)
        {
            string? result = null;
            Exception? error = null;
            try
            {
                result = await asyncHandler(ct);
            }
            catch (OperationCanceledException) when (cycle != _cycle || !IsMounted)
            {
                return true;
            }
            catch (Exception ex)
            {
                error = ex;
            }

            if (cycle != _cycle || !IsMounted)
            {
                return true;
            }

            FinishCycle(cycle, trigger, result, error, addedCount: 0);
            return true;
        }

        // Built-in or synchronous OnRefresh path: run simulated latency on Root.Clock for deterministic ManualUIClock stepping!
        double latencySec = SimulatedLatency.TotalSeconds;
        if (latencySec <= 0.0 || Root?.Clock is null)
        {
            CompleteBuiltinRefresh(cycle, trigger);
            return true;
        }

        _builtinRefreshCycle = cycle;
        _builtinRefreshTrigger = trigger;
        _builtinRefreshRemaining = latencySec;
        EnsureTicking();
        return true;
    }

    private void CompleteBuiltinRefresh(int cycle, StretchRefreshTrigger trigger)
    {
        if (cycle != _cycle || !IsMounted) return;

        string? resultText = null;
        Exception? error = null;
        int addedCount = 0;

        try
        {
            if (OnRefresh is not null)
            {
                var incoming = OnRefresh();
                addedCount = incoming?.Count ?? 0;
                if (addedCount > 0 && incoming is not null)
                {
                    var merged = new List<StretchRefreshActivity>(addedCount + _orderedItems.Count);
                    for (int i = 0; i < incoming.Count; i++) merged.Add(incoming[i]);
                    for (int i = 0; i < _orderedItems.Count; i++)
                    {
                        if (_orderedItems[i] is StretchRefreshActivity existing)
                        {
                            merged.Add(existing with { IsUnread = false });
                        }
                    }
                    _observedSource = merged;
                    SyncItemsFromSource(animate: true);
                }
                resultText = StretchRefreshSamples.FormatResult(addedCount);
                SetActiveSubtitle(StretchRefreshSamples.RefreshedSubtitle, animate: true);
            }
            else if (_builtinFeed is not null)
            {
                int before = _builtinFeed.Items.Count;
                _suppressCollectionSync = true;
                try
                {
                    resultText = _builtinFeed.ApplyNextBatch();
                }
                finally
                {
                    _suppressCollectionSync = false;
                }
                addedCount = Math.Max(0, _builtinFeed.Items.Count - before);
                SyncItemsFromSource(animate: true);
                SetActiveSubtitle(_builtinFeed.Subtitle, animate: true);
            }
            else
            {
                resultText = EffectiveLabels.Done;
            }
        }
        catch (Exception ex)
        {
            error = ex;
        }

        FinishCycle(cycle, trigger, resultText, error, addedCount);
    }

    private void FinishCycle(int cycle, StretchRefreshTrigger trigger, string? result, Exception? error, int addedCount)
    {
        if (cycle != _cycle || !IsMounted) return;

        bool failed = error is not null;
        string text = failed ? EffectiveLabels.Error : StretchRefreshMath.ResultText(result, EffectiveLabels);

        _machine.Complete(failed);
        SyncStateAttributes();
        ShowResult(text, failed);

        var args = new StretchRefreshCompletedEventArgs(trigger, text, error);
        OnRefreshCompletedDetail?.Invoke(args);
        RefreshCompleted?.Invoke(this, args);
        if (!failed)
        {
            OnRefreshCompleted?.Invoke(addedCount);
        }

        _settleCycle = cycle;
        if (IsFullMotion)
        {
            _sheetReturnRemaining = StretchRefreshMath.SheetReturnDelay.TotalSeconds;
            _settleRemaining = StretchRefreshMath.SettleDelay.TotalSeconds;
        }
        else
        {
            _sheetReturnRemaining = -1;
            _settleRemaining = StretchRefreshMath.ReducedSettleDelay.TotalSeconds;
        }
        EnsureTicking();
    }

    private void SetActiveSubtitle(string? nextSubtitle, bool animate)
    {
        _activeSubtitle = nextSubtitle;
        _subtitleSwap?.ShowText(nextSubtitle, animate);
    }

    private void ShowArmed(bool armed)
    {
        bool full = IsFullMotion;
        bool off = IsMotionOff;

        if (full)
        {
            _trackScaleUsesTween = false;
            _trackScale.AnimateTo(armed ? StretchRefreshMath.ArmedStretch : 1.0, StretchRefreshMath.QuickSpring);
        }
        else
        {
            _trackScaleUsesTween = false;
            _trackScale.Jump(1.0);
        }

        _armedMix.AnimateTo(armed ? 1.0 : 0.0, 0.160, TweenEase.Standard, instant: off);
        _statusSwap?.ShowText(armed ? EffectiveLabels.ReleaseHint : EffectiveLabels.PullHint, animate: !off);
        UpdateStatusInk();
        EnsureTicking();
    }

    private void ShowRefreshing()
    {
        bool full = IsFullMotion;
        bool off = IsMotionOff;

        _y.AnimateTo(StretchRefreshMath.RestOffset, StretchRefreshMath.RestSpring, instant: !full);
        _tension.AnimateTo(0.0, StretchRefreshMath.RestSpring, instant: !full);

        _trackScaleUsesTween = false;
        _trackScale.AnimateTo(1.0, StretchRefreshMath.QuickSpring, instant: !full);
        _trackOpacity.Jump(1.0);
        _fillOpacity.AnimateTo(0.0, 0.160, TweenEase.EaseOut, instant: off);
        _runOpacity.AnimateTo(1.0, 0.160, TweenEase.EaseOut, instant: off);

        _runTime = 0.0;
        _runPulse = 0.0;
        _runPosition = full ? 0.0 : StretchRefreshMath.RunTravel * 0.5;
        _runPulseOpacity = 1.0;
        _runLoopActive = !off;

        _spinAngle = 0.0;
        _spinOpacity = 1.0;
        _spinLoopActive = !off;

        _statusSwap?.ShowText(EffectiveLabels.Refreshing, animate: !off);
        UpdateStatusInk();
        ApplyVisuals();
        EnsureTicking();
    }

    private void ShowResult(string text, bool failed)
    {
        bool full = IsFullMotion;
        bool off = IsMotionOff;

        _runLoopActive = false;
        _spinLoopActive = false;
        _runPulseOpacity = 1.0;
        _spinOpacity = 1.0;

        _runOpacity.AnimateTo(0.0, 0.160, TweenEase.EaseOut, instant: off);

        _trackScaleUsesTween = true;
        _trackScaleTween.Jump(_trackScale.Value);
        _trackScaleTween.AnimateTo(StretchRefreshMath.ShrunkStretch, 0.180, TweenEase.Standard, instant: off);
        _trackOpacity.AnimateTo(0.0, 0.180, TweenEase.Standard, instant: off);

        ShowMark(failed);
        _statusSwap?.ShowText(text, animate: !off);
        UpdateStatusInk();

        SwapHeaderIcon(failed ? StretchRefreshHeaderIconKind.Failed : StretchRefreshHeaderIconKind.Done);
        ApplyVisuals();
        EnsureTicking();
    }

    private void ShowMark(bool failed)
    {
        bool full = IsFullMotion;
        bool off = IsMotionOff;

        _markVisible = true;
        _markFailed = failed;
        _markFull = full;

        _markFade.Jump(0.0);
        _markFade.AnimateTo(1.0, 0.160, TweenEase.Enter, delaySeconds: 0.060, instant: off);
        if (full)
        {
            _markScale.Jump(0.5);
            _markScale.AnimateTo(1.0, StretchRefreshMath.QuickSpring, delaySeconds: 0.075);
            _markProgress.Jump(0.0);
            _markProgress.AnimateTo(1.0, 0.320, TweenEase.Enter, delaySeconds: 0.160);
        }
        else
        {
            _markScale.Jump(1.0);
            _markProgress.Jump(1.0);
        }
    }

    private void ShowIdle()
    {
        bool full = IsFullMotion;
        bool off = IsMotionOff;

        _statusSwap?.ShowText(EffectiveLabels.PullHint, animate: !off);
        UpdateStatusInk();

        if (full)
        {
            _trackScaleUsesTween = false;
            _trackScale.Jump(_trackScaleTween.Value);
            _trackScale.AnimateTo(1.0, StretchRefreshMath.QuickSpring);
            _trackOpacity.AnimateTo(1.0, 0.260, TweenEase.Standard);
        }
        else
        {
            _trackScaleUsesTween = true;
            _trackScaleTween.AnimateTo(1.0, 0.180, TweenEase.Standard, instant: off);
            _trackOpacity.AnimateTo(1.0, 0.180, TweenEase.Standard, instant: off);
        }

        _armedMix.Jump(0.0);
        _runOpacity.Jump(0.0);
        _fillOpacity.AnimateTo(1.0, 0.160, TweenEase.EaseOut, instant: off);

        _markFull = false;
        _markFade.AnimateTo(0.0, 0.120, TweenEase.EaseOut, instant: off);
        if (off)
        {
            _markVisible = false;
        }

        _spinAngle = 0.0;
        _spinOpacity = 1.0;
        SwapHeaderIcon(StretchRefreshHeaderIconKind.Idle);
        ApplyVisuals();
        EnsureTicking();
    }

    private void SwapHeaderIcon(StretchRefreshHeaderIconKind nextKind)
    {
        if (_headerIconKind == nextKind) return;

        bool full = IsFullMotion;
        bool off = IsMotionOff;
        if (off)
        {
            _headerIconLeavingKind = null;
            _headerIconLeavingFade.Jump(0.0);
            _headerIconKind = nextKind;
            _headerIconFade.Jump(1.0);
            _headerIconScale.Jump(1.0);
            return;
        }

        _headerIconLeavingKind = _headerIconKind;
        _headerIconLeavingFade.Jump(_headerIconFade.Value);
        _headerIconLeavingFade.AnimateTo(0.0, 0.120, TweenEase.EaseOut);

        _headerIconKind = nextKind;
        _headerIconFull = full;
        _headerIconFade.Jump(0.0);
        _headerIconFade.AnimateTo(1.0, 0.160, TweenEase.Enter);
        if (full)
        {
            _headerIconScale.Jump(0.5);
            _headerIconScale.AnimateTo(1.0, StretchRefreshMath.QuickSpring);
        }
        else
        {
            _headerIconScale.Jump(1.0);
        }
    }

    // -------------------------------------------------------------------------
    // Unified 60fps Tick Loop (ZERO per-frame DOM rebuilds)
    // -------------------------------------------------------------------------

    private void EnsureTicking()
    {
        if (_tickTimer is not null || !IsMounted || Root?.Clock is null)
        {
            return;
        }
        _tickTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(16), OnTick);
    }

    private void StopTick()
    {
        _tickTimer?.Dispose();
        _tickTimer = null;
    }

    private void OnTick()
    {
        _tickTimer = null;
        if (!IsMounted) return;

        _clockSeconds += FrameDt;
        bool anyActive = false;

        // 1. Wheel idle release timer
        if (_wheelIdleRemaining >= 0)
        {
            _wheelIdleRemaining -= FrameDt;
            if (_wheelIdleRemaining <= 0)
            {
                _wheelIdleRemaining = -1;
                if (_gesture.IsWheelPulling)
                {
                    _gesture.EndWheel();
                    ReleasePull(StretchRefreshTrigger.Wheel);
                }
            }
            else
            {
                anyActive = true;
            }
        }

        // 2. Built-in simulated latency timer
        if (_builtinRefreshRemaining >= 0)
        {
            _builtinRefreshRemaining -= FrameDt;
            if (_builtinRefreshRemaining <= 0)
            {
                _builtinRefreshRemaining = -1;
                CompleteBuiltinRefresh(_builtinRefreshCycle, _builtinRefreshTrigger);
            }
            else
            {
                anyActive = true;
            }
        }

        // 3. Sheet return delay (+1210ms) & cycle settle delay (+1860ms / reduced +1200ms)
        if (_sheetReturnRemaining >= 0)
        {
            _sheetReturnRemaining -= FrameDt;
            if (_sheetReturnRemaining <= 0)
            {
                _sheetReturnRemaining = -1;
                if (_settleCycle == _cycle)
                {
                    _y.AnimateTo(0.0, StretchRefreshMath.ReturnSpring, instant: !IsFullMotion);
                }
            }
            else
            {
                anyActive = true;
            }
        }

        if (_settleRemaining >= 0)
        {
            _settleRemaining -= FrameDt;
            if (_settleRemaining <= 0)
            {
                _settleRemaining = -1;
                if (_settleCycle == _cycle && _machine.Settle())
                {
                    if (!IsFullMotion)
                    {
                        _y.Jump(0.0);
                    }
                    SyncStateAttributes();
                    ShowIdle();
                }
            }
            else
            {
                anyActive = true;
            }
        }

        // 4. Step physics & tweens
        anyActive |= _y.Step(FrameDt);
        anyActive |= _tension.Step(FrameDt);
        anyActive |= _trackScaleUsesTween ? _trackScaleTween.Step(FrameDt) : _trackScale.Step(FrameDt);
        anyActive |= _trackOpacity.Step(FrameDt);
        anyActive |= _fillOpacity.Step(FrameDt);
        anyActive |= _runOpacity.Step(FrameDt);
        anyActive |= _armedMix.Step(FrameDt);

        anyActive |= _headerIconFade.Step(FrameDt);
        anyActive |= _headerIconScale.Step(FrameDt);
        if (_headerIconLeavingFade.Step(FrameDt))
        {
            anyActive = true;
        }
        else if (_headerIconLeavingKind is not null && _headerIconLeavingFade.Value <= 0.001)
        {
            _headerIconLeavingKind = null;
        }

        anyActive |= _markFade.Step(FrameDt);
        anyActive |= _markScale.Step(FrameDt);
        anyActive |= _markProgress.Step(FrameDt);
        if (_markVisible && !_markFade.Active && _markFade.Value <= 0.001 && !_machine.IsBusy)
        {
            _markVisible = false;
        }

        // 5. Running segment & header glyph spin loops
        bool full = IsFullMotion;
        bool off = IsMotionOff;
        if (_runLoopActive && !off)
        {
            anyActive = true;
            if (full)
            {
                _runTime += FrameDt;
                _runPosition = StretchRefreshMath.RunPosition(_runTime);
                _runPulseOpacity = 1.0;
            }
            else
            {
                _runPulse = StretchRefreshMath.AdvanceBusyPulse(_runPulse, FrameDt);
                _runPosition = StretchRefreshMath.RunTravel * 0.5;
                _runPulseOpacity = StretchRefreshMath.BusyPulseOpacity(_runPulse);
            }
        }

        if (_spinLoopActive && !off)
        {
            anyActive = true;
            if (full)
            {
                _spinAngle = (_spinAngle + FrameDt * 360.0 / StretchRefreshMath.SpinPeriodSeconds) % 360.0;
                _spinOpacity = 1.0;
            }
            else
            {
                _spinAngle = 0.0;
                _spinOpacity = StretchRefreshMath.BusyPulseOpacity(_runPulse);
            }
        }

        // 6. Per-row FLIP slide & staggered entrance
        foreach (var row in _rowMotions.Values)
        {
            anyActive |= row.Slide.Step(FrameDt);
            anyActive |= row.EnterY.Step(FrameDt);
            anyActive |= row.EnterScale.Step(FrameDt);
            anyActive |= row.EnterFade.Step(FrameDt);
        }

        ApplyVisuals();

        if (anyActive)
        {
            EnsureTicking();
        }
    }

    // -------------------------------------------------------------------------
    // Imperative Style & Canvas Updates (Zero DOM Rebuilds)
    // -------------------------------------------------------------------------

    private void SyncStateAttributes()
    {
        var state = _machine.State;
        string stateStr = state switch
        {
            StretchRefreshState.Pulling => "pulling",
            StretchRefreshState.Armed => "armed",
            StretchRefreshState.Refreshing => "refreshing",
            StretchRefreshState.Done => "done",
            StretchRefreshState.Failed => "failed",
            _ => "idle",
        };

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-state", stateStr);
            rootEl.SetAttributeOverride("data-busy", _machine.IsBusy ? "true" : "false");
        }
        if (_buttonRef.Current is { } btnEl)
        {
            btnEl.SetAttributeOverride("data-busy", _machine.IsBusy ? "true" : "false");
            btnEl.SetStyleOverride("cursor", _machine.IsBusy ? "default" : "pointer");
            ApplyButtonStyle(btnEl);
        }
        UpdateStatusInk();
    }

    private void UpdateStatusInk()
    {
        if (_statusWrapRef.Current is not { } wrap) return;
        var tokens = ArcThemeManager.PeekTokens();
        bool isHint = _machine.State is StretchRefreshState.Idle or StretchRefreshState.Pulling;
        wrap.SetStyleOverride("color", ArcSpecialParts.CssColor(isHint ? tokens.TextMuted : tokens.Foreground));
    }

    private void ApplyButtonStyle(Element btnEl)
    {
        var tokens = ArcThemeManager.PeekTokens();
        bool busy = _machine.IsBusy;
        bool hover = _buttonHovered && !busy;
        bool pressed = _buttonPressed && !busy && IsFullMotion;

        btnEl.SetStyleOverride("background-color", ArcSpecialParts.CssColor(hover ? tokens.SurfaceMuted : tokens.Surface));
        btnEl.SetStyleOverride("border-color", ArcSpecialParts.CssColor(hover ? tokens.BorderStrong : tokens.Border));
        btnEl.SetStyleOverride("transform", pressed ? "scale(0.94)" : null);
        (_headerIconSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ApplyVisuals()
    {
        double y = _y.Value;
        var tokens = ArcThemeManager.PeekTokens();

        // Check viewport narrow frame drop (<= 475px)
        double viewportW = Root?.Pipeline is RenderPipeline rp ? rp.Viewport.Width : 1024.0;
        if (Math.Abs(viewportW - _lastViewportWidth) > 0.5)
        {
            _lastViewportWidth = viewportW;
            ApplyCardCorners(tokens);
        }

        // 1. Sheet vertical translation
        if (_sheetRef.Current is { } sheetEl)
        {
            // "none", not null: new items rebuild the sheet while it is still pulled down, which bakes that offset into the node.
            sheetEl.SetStyleOverride("transform", y > 0.01 ? FormattableString.Invariant($"translateY({y:0.##}px)") : "none");
        }

        // 2. Sheet peel corner radius & top shadow
        double innerR = IsNarrowActive(viewportW) ? 0.0 : Math.Max(0.0, tokens.RadiusSurface - 1.0);
        double peelR = StretchRefreshMath.PeelCornerRadius(y);
        if (peelR != _lastPeelRadius || innerR != _lastInnerRadius)
        {
            _lastPeelRadius = peelR;
            _lastInnerRadius = innerR;
            if (_sheetSurfaceRef.Current is { } surfEl)
            {
                surfEl.SetStyleOverride("border-radius",
                    FormattableString.Invariant($"{peelR:0.#}px {peelR:0.#}px {innerR:0.##}px {innerR:0.##}px"));
                surfEl.SetStyleOverride("box-shadow",
                    peelR > 0.01 ? "0 -10px 24px -6px rgba(0, 0, 0, 0.10)" : "none");
            }
        }

        // 3. Indicator anchor opacity & centering in the revealed gap
        if (_anchorRef.Current is { } anchorEl)
        {
            double op = StretchRefreshMath.AnchorOpacity(y);
            double dy = StretchRefreshMath.AnchorOffset(y);
            anchorEl.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
            anchorEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
        }

        // 4. Mark host visibility
        if (_markHostRef.Current is { } markHost)
        {
            markHost.SetStyleOverride("display", _markVisible ? "flex" : "none");
        }

        // 5. Repaint DrawingSurfaces
        (_meterSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_headerIconSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (_markVisible)
        {
            (_markSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        // 6. Row spread, FLIP slide, and entrance transforms
        ApplyRowTransforms();
    }

    private bool IsNarrowActive(double viewportWidth)
        => Narrow ?? (viewportWidth > 0 && viewportWidth <= StretchRefreshMath.NarrowWidth);

    private void ApplyCardCorners(ArcDesignTokens tokens)
    {
        bool narrow = IsNarrowActive(_lastViewportWidth);
        double outerR = narrow ? 0.0 : tokens.RadiusSurface;
        double innerR = narrow ? 0.0 : Math.Max(0.0, tokens.RadiusSurface - 1.0);

        if (_rootRef.Current is { } cardEl)
        {
            cardEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{outerR:0.##}px"));
            cardEl.SetStyleOverride("border-width", narrow ? "0px" : "1px");
            cardEl.SetStyleOverride("background-color", narrow ? "transparent" : ArcSpecialParts.CssColor(tokens.Surface));
        }
        if (_headerRef.Current is { } headerEl)
        {
            headerEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{innerR:0.##}px {innerR:0.##}px 0px 0px"));
        }
        if (_wellRef.Current is { } wellEl)
        {
            wellEl.SetStyleOverride("border-radius", FormattableString.Invariant($"0px 0px {innerR:0.##}px {innerR:0.##}px"));
        }
        _lastInnerRadius = -1; // force sheet corner refresh
    }

    private void ApplyRowTransforms()
    {
        double tension = _tension.Value;
        double scrollY = _scrollController.OffsetY;
        double viewportH = _scrollController.ViewportSize.Height;
        double visibleBottom = viewportH > 0.5 ? scrollY + viewportH : double.PositiveInfinity;

        for (int i = 0; i < _orderedKeys.Count; i++)
        {
            if (!_rowMotions.TryGetValue(_orderedKeys[i], out var row)) continue;
            if (row.Ref.Current is not { } el) continue;

            double rowTop = el.BoundingRect.Top;
            double spread = rowTop <= visibleBottom ? StretchRefreshMath.RowShift(i, tension) : 0.0;
            double dy = spread + row.Slide.Value + row.EnterY.Value;
            double sc = row.EnterScale.Value;
            double fade = Math.Clamp(row.EnterFade.Value, 0.0, 1.0);

            if (Math.Abs(dy) > 0.01 || Math.Abs(sc - 1.0) > 0.001)
            {
                string tf = Math.Abs(sc - 1.0) > 0.001
                    ? FormattableString.Invariant($"translateY({dy:0.##}px) scale({sc:0.####})")
                    : FormattableString.Invariant($"translateY({dy:0.##}px)");
                el.SetStyleOverride("transform", tf);
            }
            else
            {
                el.SetStyleOverride("transform", null);
            }

            el.SetStyleOverride("opacity", fade < 0.999 ? fade.ToString("0.###", CultureInfo.InvariantCulture) : null);
            if (row.EnterFull && fade < 0.999)
            {
                double blur = 4.0 * (1.0 - fade);
                el.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
            }
            else
            {
                el.SetStyleOverride("filter", null);
            }
        }
    }

    // -------------------------------------------------------------------------
    // DrawingSurface Paint Callbacks
    // -------------------------------------------------------------------------

    private void PaintMeter(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double fillScale = StretchRefreshMath.FillScale(_y.Value, EffectiveThreshold);
        double trackScale = _trackScaleUsesTween ? _trackScaleTween.Value : _trackScale.Value;
        StretchRefreshPainter.DrawMeter(
            ctx.DrawingContext,
            ctx.ContentBox,
            tokens,
            trackScale,
            _trackOpacity.Value,
            fillScale,
            _fillOpacity.Value,
            _armedMix.Value,
            _runPosition,
            _runOpacity.Value,
            _runPulseOpacity);
    }

    private void PaintHeaderIcon(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double inFade = Math.Clamp(_headerIconFade.Value, 0.0, 1.0);
        double inBlur = _headerIconFull && inFade < 0.999 ? 2.0 * (1.0 - inFade) : 0.0;

        double outFade = Math.Clamp(_headerIconLeavingFade.Value, 0.0, 1.0);
        double outQ = 1.0 - outFade;
        double outScale = _headerIconFull ? 1.0 - 0.5 * outQ : 1.0;
        double outBlur = _headerIconFull && _headerIconLeavingKind is not null ? 2.0 * outQ : 0.0;

        StretchRefreshPainter.DrawHeaderIcon(
            ctx.DrawingContext,
            ctx.ContentBox,
            tokens,
            _buttonHovered,
            _machine.IsBusy,
            _headerIconKind,
            _spinAngle,
            _spinOpacity,
            inFade,
            _headerIconScale.Value,
            inBlur,
            _headerIconLeavingKind,
            outFade,
            outScale,
            outBlur);
    }

    private void PaintStatusMark(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double fade = Math.Clamp(_markFade.Value, 0.0, 1.0);
        double blur = _markFull && fade < 0.999 ? 2.0 * (1.0 - fade) : 0.0;
        StretchRefreshPainter.DrawStatusMark(
            ctx.DrawingContext,
            ctx.ContentBox,
            tokens.IsDark,
            _markFailed,
            fade,
            _markScale.Value,
            blur,
            _markProgress.Value);
    }

    // -------------------------------------------------------------------------
    // Component Build (rebuilds ONLY on item list / prop changes)
    // -------------------------------------------------------------------------

    protected override Node Build()
    {
        _ = _itemsRevision.Value;
        var tokens = ArcThemeManager.Tokens;
        _ = _labelsOverride is null ? StretchRefreshLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _machine.Threshold = EffectiveThreshold;

        // Sync subtitle prop changes from parent (e.g. demo updating Feed.Subtitle)
        string? propSubtitle = Subtitle;
        if (!_builtInitialized)
        {
            _lastPropSubtitle = propSubtitle;
            _activeSubtitle = propSubtitle;
        }
        else if (!string.Equals(_lastPropSubtitle, propSubtitle, StringComparison.Ordinal))
        {
            _lastPropSubtitle = propSubtitle;
            _activeSubtitle = propSubtitle;
            string? captured = propSubtitle;
            Root?.RequestAfterLayout(() =>
            {
                if (IsMounted)
                {
                    _subtitleSwap?.ShowText(captured, animate: true);
                }
            });
        }

        EnsureSourceWired(animate: _builtInitialized, triggerRebuild: false);

        double viewportW = Root?.Pipeline is RenderPipeline rp ? rp.Viewport.Width : 1024.0;
        bool narrow = IsNarrowActive(viewportW);
        double outerR = narrow ? 0.0 : tokens.RadiusSurface;
        double innerR = narrow ? 0.0 : Math.Max(0.0, tokens.RadiusSurface - 1.0);
        double peelR = StretchRefreshMath.PeelCornerRadius(_y.Value);

        // 1. Header: Title + rise-swapping Subtitle + 36px round Refresh button
        var titleNode = new UIText(Title)
        {
            Class = "font-medium text-foreground truncate",
            Style = "font-size: 16px; line-height: 17.6px; letter-spacing: -0.48px;",
        };

        var subtitleNode = new StretchRefreshTextSwap
        {
            Key = "sr-subtitle-swap",
            Text = _activeSubtitle ?? string.Empty,
            TextClass = "text-muted",
            TextStyle = "font-size: 12px; line-height: 16.8px; font-variant-numeric: tabular-nums;",
            FontSizePx = 12.0,
            Centered = false,
            SlotName = "arc-stretch-refresh-subtitle",
            MotionLevelOverride = MotionLevelOverride,
            OnReady = swap => _subtitleSwap = swap,
        };

        var titleBlock = new Div
        {
            Class = "flex flex-col flex-1 min-w-0 justify-center",
            Style = "gap: 1px;",
            Children = [titleNode, subtitleNode],
        };

        var headerIconSurface = new DrawingSurface(PaintHeaderIcon)
        {
            Ref = _headerIconSurfaceRef,
            Width = 22f,
            Height = 22f,
            ClipToBounds = false,
            Style = "width: 22px; height: 22px; display: block; pointer-events: none;",
        };

        var refreshBtn = new UIButton
        {
            Ref = _buttonRef,
            AriaLabel = EffectiveLabels.RefreshButton,
            Class = "inline-flex items-center justify-center rounded-pill border border-border bg-surface shrink-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring select-none",
            Style = FormattableString.Invariant(
                $"width: 36px; height: 36px; padding: 0; cursor: {(_machine.IsBusy ? "default" : "pointer")}; transition: background-color 160ms ease, border-color 160ms ease, transform 120ms ease;"),
            OnClick = e => { _ = StartRefresh(StretchRefreshTrigger.Button); },
            OnPointerEnter = _ =>
            {
                _buttonHovered = true;
                if (_buttonRef.Current is { } el) ApplyButtonStyle(el);
            },
            OnPointerLeave = _ =>
            {
                _buttonHovered = false;
                _buttonPressed = false;
                if (_buttonRef.Current is { } el) ApplyButtonStyle(el);
            },
            OnPointerDown = _ =>
            {
                _buttonPressed = true;
                if (_buttonRef.Current is { } el) ApplyButtonStyle(el);
            },
            OnPointerUp = _ =>
            {
                _buttonPressed = false;
                if (_buttonRef.Current is { } el) ApplyButtonStyle(el);
            },
            Children = [headerIconSurface],
        };
        refreshBtn.Attributes["type"] = "button";
        refreshBtn.Attributes["data-slot"] = "arc-stretch-refresh-trigger";
        refreshBtn.Attributes["data-busy"] = _machine.IsBusy ? "true" : "false";

        var header = new Div
        {
            Ref = _headerRef,
            Class = "flex flex-row items-center bg-surface border-b border-border-subtle shrink-0",
            Style = FormattableString.Invariant(
                $"padding: 16px 16px 12px 20px; gap: 12px; border-radius: {innerR:0.##}px {innerR:0.##}px 0px 0px;"),
            Children = [titleBlock, refreshBtn],
        };

        // 2. Indicator Anchor (sits in the muted well behind the sheet)
        var meterSurface = new DrawingSurface(PaintMeter)
        {
            Ref = _meterSurfaceRef,
            Width = 72f,
            Height = 3f,
            ClipToBounds = false,
            Style = "width: 72px; height: 3px; display: block; pointer-events: none;",
        };
        meterSurface.Attributes["data-slot"] = "arc-stretch-refresh-meter";

        var markSurface = new DrawingSurface(PaintStatusMark)
        {
            Ref = _markSurfaceRef,
            Width = 14f,
            Height = 14f,
            ClipToBounds = false,
            Style = "width: 14px; height: 14px; display: block; pointer-events: none;",
        };

        var markHost = new Div
        {
            Ref = _markHostRef,
            Class = "items-center justify-center shrink-0",
            Style = FormattableString.Invariant($"width: 14px; height: 14px; display: {(_markVisible ? "flex" : "none")};"),
            Children = [markSurface],
        };
        markHost.Attributes["data-slot"] = "arc-stretch-refresh-mark";

        bool isHint = _machine.State is StretchRefreshState.Idle or StretchRefreshState.Pulling;
        string statusColorCss = ArcSpecialParts.CssColor(isHint ? tokens.TextMuted : tokens.Foreground);

        var statusSwap = new StretchRefreshTextSwap
        {
            Key = "sr-status-swap",
            Text = EffectiveLabels.PullHint,
            TextClass = "font-medium",
            TextStyle = "font-size: 12px; line-height: 16px; font-variant-numeric: tabular-nums;",
            FontSizePx = 12.0,
            Centered = true,
            SlotName = "arc-stretch-refresh-status",
            MotionLevelOverride = MotionLevelOverride,
            OnReady = swap => _statusSwap = swap,
        };

        var statusRow = new Div
        {
            Ref = _statusWrapRef,
            Class = "flex flex-row items-center justify-center",
            Style = FormattableString.Invariant($"height: 16px; gap: 6px; color: {statusColorCss}; transition: color 160ms ease;"),
            Children = [markHost, statusSwap],
        };

        double anchorOp = StretchRefreshMath.AnchorOpacity(_y.Value);
        double anchorDy = StretchRefreshMath.AnchorOffset(_y.Value);
        var anchor = new Div
        {
            Ref = _anchorRef,
            Class = "pointer-events-none select-none flex flex-col items-center justify-center",
            Style = FormattableString.Invariant(
                $"position: absolute; left: 0; right: 0; top: 0; height: 34px; gap: 9px; opacity: {anchorOp:0.###}; transform: translateY({anchorDy:0.##}px);"),
            Children = [meterSurface, statusRow],
        };
        anchor.Attributes["data-slot"] = "arc-stretch-refresh-anchor";

        // 3. Rows inside the sheet scroller
        var rowNodes = new NodeList(_orderedItems.Count);
        for (int i = 0; i < _orderedItems.Count; i++)
        {
            var key = _orderedKeys[i];
            var item = _orderedItems[i];
            var rowMotion = _rowMotions[key];
            rowMotion.Index = i;

            Node contentNode = BuildRowContent(item);
            var rowChildren = new NodeList(2);
            if (i > 0)
            {
                rowChildren.Add(new Div
                {
                    Class = "pointer-events-none bg-border-subtle",
                    Style = "position: absolute; top: 0; left: 20px; right: 20px; height: 1px;",
                });
            }
            rowChildren.Add(contentNode);

            var rowHost = new Div
            {
                Key = $"sr-row-{key}",
                Ref = rowMotion.Ref,
                Class = "relative w-full",
                Style = "padding: 12px 20px; box-sizing: border-box;",
                Children = rowChildren,
            };
            rowHost.Attributes["data-slot"] = "arc-stretch-refresh-row";
            rowNodes.Add(rowHost);
        }

        var listEl = new Div
        {
            Class = "flex flex-col w-full",
            Style = "padding: 4px 0 12px 0;",
            Children = rowNodes,
        };

        var scroller = new Div
        {
            Ref = _scrollerRef,
            ScrollController = _scrollController,
            Class = "w-full h-full",
            Style = "overflow-y: auto; overflow-x: hidden; overscroll-behavior: contain;",
            Children = [listEl],
        };
        scroller.Attributes["data-slot"] = "arc-stretch-refresh-scroller";

        var sheetSurface = new Div
        {
            Ref = _sheetSurfaceRef,
            Class = "w-full h-full bg-surface overflow-hidden",
            Style = FormattableString.Invariant(
                $"margin-top: -1px; padding-top: 1px; border-top: 1px solid var(--arc-border-subtle); border-radius: {peelR:0.#}px {peelR:0.#}px {innerR:0.##}px {innerR:0.##}px; box-shadow: {(peelR > 0.01 ? "0 -10px 24px -6px rgba(0, 0, 0, 0.10)" : "none")}; box-sizing: border-box;"),
            Children = [scroller],
        };

        var sheet = new Div
        {
            Ref = _sheetRef,
            Class = "select-none",
            Style = FormattableString.Invariant(
                $"position: absolute; inset: 0; cursor: grab; {(_y.Value > 0.01 ? $"transform: translateY({_y.Value:0.##}px);" : "")}"),
            OnPointerDown = OnSheetPointerDown,
            OnPointerMove = OnSheetPointerMove,
            OnPointerUp = OnSheetPointerUp,
            OnPointerCancel = OnSheetPointerCancel,
            Children = [sheetSurface],
        };
        sheet.Attributes["data-slot"] = "arc-stretch-refresh-sheet";

        // 4. Well (muted background, clips sheet cleanly to bottom inner corners)
        var well = new Div
        {
            Ref = _wellRef,
            Class = "relative flex-1 min-h-0 overflow-hidden bg-surface-muted",
            Style = FormattableString.Invariant($"border-radius: 0px 0px {innerR:0.##}px {innerR:0.##}px;"),
            OnWheel = OnWellWheel,
            Children = [anchor, sheet],
        };
        well.Attributes["data-slot"] = "arc-stretch-refresh-well";

        // 5. Card Frame
        string widthCss = Width.HasValue
            ? FormattableString.Invariant($"width: {Width.Value:0.##}px;")
            : FormattableString.Invariant($"width: 100%; max-width: {(MaxWidth ?? 376f):0.##}px;");
        string heightCss = FormattableString.Invariant($"height: {(Height ?? 368f):0.##}px;");
        string cardStyle = FormattableString.Invariant(
            $"{widthCss} {heightCss} border-radius: {outerR:0.##}px; border-width: {(narrow ? "0px" : "1px")}; border-style: solid; box-sizing: border-box;");

        var card = new Div
        {
            Class = "flex flex-col overflow-hidden bg-surface border-border text-foreground",
            Style = string.IsNullOrEmpty(Style) ? cardStyle : $"{cardStyle} {Style}",
            Children = [header, well],
        };

        var root = ArcSpecialParts.Style(
            card,
            "arc-stretch-refresh",
            "flex flex-col overflow-hidden",
            Class,
            Rest);
        root.Ref = _rootRef;
        root.Attributes["data-state"] = _machine.State.ToString().ToLowerInvariant();
        root.Attributes["data-busy"] = _machine.IsBusy ? "true" : "false";
        return root;
    }

    private Node BuildRowContent(object? item)
    {
        if (ItemTemplate is { } template && item is not null)
        {
            return template(item);
        }
        if (item is StretchRefreshActivity activity)
        {
            return new StretchRefreshActivityRow
            {
                Activity = activity,
                MotionLevelOverride = MotionLevelOverride,
            };
        }
        return new UIText(item?.ToString() ?? string.Empty)
        {
            Class = "text-sm text-foreground",
            Style = "font-size: 14px; line-height: 19.6px; overflow-wrap: break-word;",
        };
    }

    private sealed class NullKey
    {
        public static readonly NullKey Instance = new();
    }
}
