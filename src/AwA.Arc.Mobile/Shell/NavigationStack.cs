using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI.UI;

namespace AwA.Arc.Mobile;

/// <summary>Kind of navigation transition performed by a <see cref="NavigationStack"/>.</summary>
public enum NavigationKind
{
    Push,
    Pop,
}

/// <summary>Event data raised when a <see cref="NavigationStack"/> pushes or pops a page.</summary>
public sealed class NavigationEventArgs(NavigationKind kind, Node page) : EventArgs
{
    public NavigationKind Kind { get; } = kind;
    public Node Page { get; } = page;
}

/// <summary>
/// Mobile page navigation stack supporting <see cref="Push"/>, <see cref="Pop"/>, <see cref="PopToRoot"/>,
/// left-edge swipe-back gesture with parallax preview, and <see cref="MobileBackNavigation"/> integration.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class NavigationStack : Component
{
    /// <summary>Fraction of container width the underlying page shifts during a push/pop parallax transition.</summary>
    public const double ParallaxFraction = 0.3;

    /// <summary>Left-edge hit width in pixels where an interactive swipe-back gesture may begin.</summary>
    public const double EdgeWidth = 24;

    private readonly List<Node> _stack = new();
    private readonly State<int> _revision = new(0);
    private readonly State<bool> _swipeActive = new(false);
    private readonly MotionValue _swipeMotion = new(0.0);
    private readonly Ref<Element> _hostRef = new();
    private readonly Ref<Element> _topLayerRef = new();
    private readonly Ref<Element> _underLayerRef = new();
    private readonly Ref<Element> _dimRef = new();
    private IDisposable? _backRegistration;
    private Node? _lastRoot;
    private long? _pointerId;
    private double _startX;
    private double _liveSwipeX;
    private double _lastMoveX;
    private TimeSpan _lastMoveTime;
    private double _velocityX;
    private double _swipeHostWidth = 375.0;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _swipeMotion.IsAnimating;

    public new Node? Root { get; set; }
    public bool IsSwipeBackEnabled { get; set; } = true;
    public Action<NavigationEventArgs>? OnNavigated { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Raised whenever a page is pushed onto or popped from the stack.</summary>
    public event EventHandler<NavigationEventArgs>? Navigated;

    /// <summary>Whether there is at least one page beneath the top page to navigate back to.</summary>
    public bool CanGoBack => EffectiveDepth > 1;

    /// <summary>Current number of pages in the navigation stack.</summary>
    public int Depth => EffectiveDepth;

    /// <summary>The currently visible top page, or null if the stack is empty.</summary>
    public Node? Top
    {
        get
        {
            EnsureInitialized();
            return _stack.Count == 0 ? null : _stack[^1];
        }
    }

    private int EffectiveDepth
    {
        get
        {
            EnsureInitialized();
            return _stack.Count;
        }
    }

    /// <summary>Pushes <paramref name="page"/> onto the top of the stack.</summary>
    public void Push(Node page)
    {
        ArgumentNullException.ThrowIfNull(page);
        EnsureInitialized();
        ResetSwipeImmediate();
        _stack.Add(page);
        _revision.Value = _revision.Peek() + 1;
        RaiseNavigated(NavigationKind.Push, page);
    }

    /// <summary>Pops the top page from the stack. Returns false if only the root page remains.</summary>
    public bool Pop()
    {
        EnsureInitialized();
        if (_stack.Count < 2)
        {
            return false;
        }
        ResetSwipeImmediate();
        _stack.RemoveAt(_stack.Count - 1);
        _revision.Value = _revision.Peek() + 1;
        RaiseNavigated(NavigationKind.Pop, _stack[^1]);
        return true;
    }

    /// <summary>Pops every page above the root page. Returns false if already at the root.</summary>
    public bool PopToRoot()
    {
        EnsureInitialized();
        if (_stack.Count < 2)
        {
            return false;
        }
        ResetSwipeImmediate();
        _stack.RemoveRange(1, _stack.Count - 1);
        _revision.Value = _revision.Peek() + 1;
        RaiseNavigated(NavigationKind.Pop, _stack[0]);
        return true;
    }

    protected override void OnUnmount()
    {
        _swipeMotion.Dispose();
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    private void ResetSwipeImmediate()
    {
        _swipeMotion.Stop();
        _swipeMotion.Jump(0.0);
        _liveSwipeX = 0.0;
        _velocityX = 0.0;
        ClearSwipeOverrides();
        if (_swipeActive.Peek())
        {
            _swipeActive.Value = false;
        }
    }

    private void ApplySwipeVisual(double swipeX)
    {
        double clamped = Math.Clamp(swipeX, 0.0, Math.Max(1.0, _swipeHostWidth));
        _liveSwipeX = clamped;
        double progress = Math.Clamp(clamped / Math.Max(1.0, _swipeHostWidth), 0.0, 1.0);

        if (_topLayerRef.Current is { IsAttached: true } topEl)
        {
            topEl.SetStyleOverride(
                "transform",
                clamped > 0.05 ? FormattableString.Invariant($"translate3d({clamped:0.##}px, 0, 0)") : null);
        }
        if (_underLayerRef.Current is { IsAttached: true } underEl)
        {
            double parallaxX = -ParallaxFraction * (_swipeHostWidth - clamped);
            underEl.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({parallaxX:0.##}px, 0, 0)"));
        }
        if (_dimRef.Current is { IsAttached: true } dimEl)
        {
            double dimOpacity = Math.Clamp((1.0 - progress) * 0.25, 0.0, 0.25);
            dimEl.SetStyleOverride("opacity", dimOpacity.ToString("0.###", CultureInfo.InvariantCulture));
        }

        if (_pointerId is null && !_swipeMotion.IsAnimating && clamped <= 0.1)
        {
            ClearSwipeOverrides();
            if (_swipeActive.Peek())
            {
                _swipeActive.Value = false;
            }
        }
    }

    private void ClearSwipeOverrides()
    {
        _topLayerRef.Current?.SetStyleOverride("transform", null);
        _underLayerRef.Current?.SetStyleOverride("transform", null);
        _dimRef.Current?.SetStyleOverride("opacity", null);
    }

    protected override Node Build()
    {
        _buildCount++;
        _swipeMotion.OnUpdate ??= ApplySwipeVisual;
        // Touch revision so Push/Pop trigger rebuilds
        _ = _revision.Value;

        if (!ReferenceEquals(Root, _lastRoot))
        {
            _lastRoot = Root;
            _stack.Clear();
            if (Root is not null)
            {
                _stack.Add(Root);
            }
        }

        bool canGoBack = _stack.Count > 1;
        bool swipeEnabled = IsSwipeBackEnabled;

        UseEffect(() =>
        {
            _backRegistration?.Dispose();
            _backRegistration = MobileBackNavigation.Register(MobileBackPriority.Navigation, () => CanGoBack && Pop());
            return () =>
            {
                _backRegistration?.Dispose();
                _backRegistration = null;
            };
        });

        bool swipeActive = _swipeActive.Value;
        double swipeX = swipeActive ? Math.Max(0, _liveSwipeX) : 0;
        double hostWidth = _hostRef.Current is { BoundingRect.Width: > 1 } el ? el.BoundingRect.Width : 375.0;
        _swipeHostWidth = hostWidth;
        double progress = Math.Clamp(swipeX / hostWidth, 0, 1);

        var layers = new NodeList();

        if (swipeActive && _stack.Count >= 2)
        {
            double parallaxX = -ParallaxFraction * (hostWidth - swipeX);
            var underLayer = new Div
            {
                Key = "under-" + (_stack.Count - 2).ToString(CultureInfo.InvariantCulture),
                Ref = _underLayerRef,
                Class = "absolute inset-0 z-0 overflow-hidden",
                Style = "transform: translate3d(" + parallaxX.ToString("0.##", CultureInfo.InvariantCulture) + "px, 0, 0)",
                Children = [_stack[^2]],
            };
            underLayer.Attributes["data-slot"] = "arc-mobile-nav-under";
            layers.Add(underLayer);

            double dimOpacity = Math.Clamp((1.0 - progress) * 0.25, 0, 0.25);
            var dim = new Div
            {
                Ref = _dimRef,
                Class = "pointer-events-none absolute inset-0 z-10 bg-foreground",
                Style = "opacity: " + dimOpacity.ToString("0.###", CultureInfo.InvariantCulture),
            };
            dim.Attributes["aria-hidden"] = "true";
            layers.Add(dim);
        }

        if (_stack.Count > 0)
        {
            var topLayer = new Div
            {
                Key = "top-" + (_stack.Count - 1).ToString(CultureInfo.InvariantCulture),
                Ref = _topLayerRef,
                Class = "relative z-20 flex h-full w-full flex-col bg-background shadow-floating",
                Style = swipeX > 0.05
                    ? "transform: translate3d(" + swipeX.ToString("0.##", CultureInfo.InvariantCulture) + "px, 0, 0)"
                    : "",
                Children = [_stack[^1]],
            };
            topLayer.Attributes["data-slot"] = "arc-mobile-nav-top";
            layers.Add(topLayer);
        }

        var host = new Div
        {
            Ref = _hostRef,
            Children = layers,
            OnPointerDown = e =>
            {
                if (!swipeEnabled || !canGoBack) return;
                double localX = e.Position.X;
                if (_hostRef.Current is { BoundingRect.IsFinite: true } elRect)
                {
                    localX -= elRect.BoundingRect.Left;
                    if (elRect.BoundingRect.Width > 1f) _swipeHostWidth = elRect.BoundingRect.Width;
                }
                if (localX <= EdgeWidth)
                {
                    _swipeMotion.Stop();
                    _pointerId = e.PointerId;
                    _startX = e.Position.X;
                    _lastMoveX = e.Position.X;
                    _lastMoveTime = e.Timestamp;
                    _velocityX = 0;
                    _liveSwipeX = 0;
                    if (!_swipeActive.Peek())
                    {
                        _swipeActive.Value = true;
                    }
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId) return;
                double dt = (e.Timestamp - _lastMoveTime).TotalSeconds;
                if (dt > 0.001)
                {
                    double instV = (e.Position.X - _lastMoveX) / dt;
                    _velocityX = _velocityX * 0.4 + instV * 0.6;
                }
                _lastMoveX = e.Position.X;
                _lastMoveTime = e.Timestamp;
                double nextX = Math.Clamp(e.Position.X - _startX, 0.0, _swipeHostWidth);
                ApplySwipeVisual(nextX);
            },
            OnPointerUp = e => EndSwipe(e, _swipeHostWidth, cancelled: false),
            OnPointerCancel = e => EndSwipe(e, _swipeHostWidth, cancelled: true),
        };
        host.Attributes["data-depth"] = _stack.Count.ToString(CultureInfo.InvariantCulture);
        host.Attributes["data-can-go-back"] = canGoBack ? "true" : "false";

        return MobileParts.Style(
            host,
            "arc-mobile-navigation-stack",
            "relative flex h-full w-full flex-col overflow-hidden bg-background",
            Class,
            Rest);
    }

    private void EndSwipe(PointerEvent e, double hostWidth, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double offset = _liveSwipeX;
        double vel = _velocityX;
        _velocityX = 0;

        if (!cancelled)
        {
            Span<double> snapPoints = [0, hostWidth];
            int chosen = MomentumProjector.SelectSnapPoint(
                snapPoints,
                offset,
                vel,
                SnapProjection.Linear(TimeSpan.FromMilliseconds(180)));

            if (chosen == 1 && CanGoBack)
            {
                Haptics.Trigger(HapticKind.Light);
                Pop();
                return;
            }
        }

        if (offset > 0.5 && !MobileParts.IsReducedMotion && base.Root?.Clock is { } clock)
        {
            _swipeMotion.Jump(offset);
            _swipeMotion.AnimateTo(clock, 0.0, ArcSpring.Smooth, initialVelocity: vel);
            return;
        }

        ResetSwipeImmediate();
    }

    private void EnsureInitialized()
    {
        if (!ReferenceEquals(Root, _lastRoot) && _stack.Count == 0 && Root is not null)
        {
            _lastRoot = Root;
            _stack.Add(Root);
        }
    }

    private void RaiseNavigated(NavigationKind kind, Node page)
    {
        var args = new NavigationEventArgs(kind, page);
        OnNavigated?.Invoke(args);
        Navigated?.Invoke(this, args);
    }
}
