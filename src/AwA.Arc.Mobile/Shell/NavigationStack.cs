using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gestures;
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
public sealed partial class NavigationStack : Component
{
    /// <summary>Fraction of container width the underlying page shifts during a push/pop parallax transition.</summary>
    public const double ParallaxFraction = 0.3;

    /// <summary>Left-edge hit width in pixels where an interactive swipe-back gesture may begin.</summary>
    public const double EdgeWidth = 24;

    private readonly List<Node> _stack = new();
    private readonly State<int> _revision = new(0);
    private readonly State<double> _swipeOffset = new(0);
    private readonly Ref<Element> _hostRef = new();
    private IDisposable? _backRegistration;
    private Node? _lastRoot;
    private long? _pointerId;
    private double _startX;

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
        _stack.Add(page);
        _swipeOffset.Value = 0;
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
        _stack.RemoveAt(_stack.Count - 1);
        _swipeOffset.Value = 0;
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
        _stack.RemoveRange(1, _stack.Count - 1);
        _swipeOffset.Value = 0;
        _revision.Value = _revision.Peek() + 1;
        RaiseNavigated(NavigationKind.Pop, _stack[0]);
        return true;
    }

    protected override void OnUnmount()
    {
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    protected override Node Build()
    {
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

        double swipeX = Math.Max(0, _swipeOffset.Value);
        double hostWidth = _hostRef.Current is { BoundingRect.Width: > 1 } el ? el.BoundingRect.Width : 375.0;
        double progress = Math.Clamp(swipeX / hostWidth, 0, 1);

        var layers = new NodeList();

        if (swipeX > 0.5 && _stack.Count >= 2)
        {
            double parallaxX = -ParallaxFraction * (hostWidth - swipeX);
            var underLayer = new Div
            {
                Key = "under-" + (_stack.Count - 2).ToString(CultureInfo.InvariantCulture),
                Class = "absolute inset-0 z-0 overflow-hidden",
                Style = "transform: translateX(" + parallaxX.ToString("0.##", CultureInfo.InvariantCulture) + "px)",
                Children = [_stack[^2]],
            };
            underLayer.Attributes["data-slot"] = "arc-mobile-nav-under";
            layers.Add(underLayer);

            double dimOpacity = Math.Clamp((1.0 - progress) * 0.25, 0, 0.25);
            var dim = new Div
            {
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
                Class = "relative z-20 flex h-full w-full flex-col bg-background shadow-floating",
                Style = swipeX > 0
                    ? "transform: translateX(" + swipeX.ToString("0.##", CultureInfo.InvariantCulture) + "px)"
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
                if (_hostRef.Current is { BoundingRect.IsFinite: true } el)
                {
                    localX -= el.BoundingRect.Left;
                }
                if (localX <= EdgeWidth)
                {
                    _pointerId = e.PointerId;
                    _startX = e.Position.X;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId) return;
                _swipeOffset.Value = Math.Max(0, e.Position.X - _startX);
            },
            OnPointerUp = e => EndSwipe(e, hostWidth, cancelled: false),
            OnPointerCancel = e => EndSwipe(e, hostWidth, cancelled: true),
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
        double offset = _swipeOffset.Peek();
        _swipeOffset.Value = 0;

        if (cancelled) return;

        Span<double> snapPoints = [0, hostWidth];
        int chosen = MomentumProjector.SelectSnapPoint(
            snapPoints,
            offset,
            0,
            SnapProjection.Linear(TimeSpan.FromMilliseconds(180)));

        if (chosen == 1 && CanGoBack)
        {
            Haptics.Trigger(HapticKind.Light);
            Pop();
        }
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
