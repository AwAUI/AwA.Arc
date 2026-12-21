using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Context root and viewport overlay portal for the Arc UI <c>CartFly</c> component family
/// (<see cref="CartFly"/>, <see cref="CartFlyCart"/>, <see cref="CartFlyButton"/>).
/// Holds the cart count and drives all concurrent airborne product copies on a single
/// pointer-transparent viewport <see cref="DrawingSurface"/> with zero layout thrash.
/// Real count and <see cref="CountChanged"/> update immediately on press, while the visible
/// <see cref="CartFlyCart"/> counter increments as each copy lands (at 93% flight progress),
/// or immediately under Reduced/Off motion or when either source or cart is off-screen.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Flight bitmaps and frame timers are disposed in Component.OnUnmount.")]
public sealed partial class CartFly : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<int> _uncontrolledCount = new(0);
    private readonly State<int> _inFlightQty = new(0);
    private readonly State<bool> _hasActiveFlights = new(false);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _overlaySurfaceRef = new();

    private readonly List<CartFlyFlight> _flights = new();
    private readonly List<CartFlySourceRecoil> _recoils = new();

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action? _tickDelegate;
    private IDisposable? _frameTimer;
    private UIClock? _clock;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    private bool _hasSetUncontrolled;
    private int _flightFloor;
    private int _nextFlightId;
    private int _overlayPaintVersion;
    private int _buildCount;
    private int _overlayPaintCount;
    private CartFlyCart? _registeredCart;

    /// <summary>Controlled item count in the cart. Pair with <see cref="CountChanged"/> or derive from external cart state.</summary>
    public int? Count { get; set; }

    /// <summary>Initial item count when uncontrolled (default 0).</summary>
    public int DefaultCount { get; set; }

    /// <summary>Called immediately with the new total the moment an item is added, before its flying copy lands.</summary>
    public Action<int>? CountChanged { get; set; }

    /// <summary>Called once per add with product name, image, source element, and quantity as the copy launches.</summary>
    public Action<CartFlyAddOptions>? OnAdd { get; set; }

    /// <summary>Custom polite live-region announcement formatter. Defaults to <c>"{name} added to cart. {countLabel} in cart."</c>.</summary>
    public Func<string?, int, string>? Announce { get; set; }

    /// <summary>Custom spoken count formatter (default: <c>"empty"</c>, <c>"1 item"</c>, <c>"{n} items"</c>).</summary>
    public Func<int, string>? CountLabel { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Layout children containing one <see cref="CartFlyCart"/> and any number of <see cref="CartFlyButton"/> parts.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional Tailwind classes merged onto the wrapper element.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS styles applied to the wrapper element.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for tests
    internal int ActiveFlightCount => _flights.Count;
    internal int BuildCount => _buildCount;
    internal int OverlayPaintCount => _overlayPaintCount;
    internal int DisplayedCount => ComputeDisplayedCount(GetRealCount(), _inFlightQty.Peek());
    internal int RealCount => GetRealCount();

    protected override void OnUnmount()
    {
        StopLoop();
        DisposeAllFlights();
        ClearAllRecoils();
        _registeredCart = null;
        _paintDelegate = null;
        _tickDelegate = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        int realCount = GetRealCountReactive();
        int inFlight = _inFlightQty.Value;
        int displayedCount = ComputeDisplayedCount(realCount, inFlight);
        bool showOverlay = _hasActiveFlights.Value;

        var nodes = new NodeList();
        if (Children is not null)
        {
            nodes.AddRange(Children);
        }

        // Polite live region announcing every add immediately without waiting for the copy to land
        var live = new Span(_announcement.Value)
        {
            Key = "__arc-cart-fly-live",
            Class = "sr-only",
        };
        live.Attributes["aria-live"] = "polite";
        live.Attributes["aria-atomic"] = "true";
        live.Attributes["data-slot"] = "arc-cart-fly-live";
        nodes.Add(live);

        // Top-level pointer-transparent viewport overlay portal mounted only while copies are airborne
        if (showOverlay)
        {
            _paintDelegate ??= PaintOverlay;
            var surface = new DrawingSurface(_paintDelegate)
            {
                Key = "__arc-cart-fly-surface",
                Ref = _overlaySurfaceRef,
                PaintVersion = _overlayPaintVersion,
                AlwaysRepaint = false,
                ClipToBounds = false,
                Class = "block w-full h-full pointer-events-none",
            };

            var overlay = new Div
            {
                Class = "fixed inset-0 z-[9990] pointer-events-none",
                Children = [surface],
            };
            overlay.Attributes["aria-hidden"] = "true";
            overlay.Attributes["data-slot"] = "arc-cart-fly-overlay";

            nodes.Add(new Portal
            {
                Key = "__arc-cart-fly-portal",
                ZOrder = OverlayZOrder.Tooltip + 500,
                Children = [overlay],
            });
        }

        var scope = new Scope(this, displayedCount, motion);

        bool hasWrapperProps = !string.IsNullOrEmpty(Class)
            || !string.IsNullOrEmpty(Style)
            || (Rest is { Count: > 0 });

        if (!hasWrapperProps)
        {
            return Provide(scope, new Fragment { Children = nodes });
        }

        var wrapper = ArcParts.Style(
            new Div { Children = nodes },
            "arc-cart-fly",
            null,
            Class,
            Rest);
        if (!string.IsNullOrEmpty(Style))
        {
            wrapper.Style = Style;
        }
        return Provide(scope, wrapper);
    }

    internal static string DefaultCountLabel(int count) => count switch
    {
        <= 0 => "empty",
        1 => "1 item",
        _ => FormattableString.Invariant($"{count} items"),
    };

    internal string FormatCountLabel(int count)
        => CountLabel?.Invoke(count) ?? DefaultCountLabel(count);

    internal void RegisterCart(CartFlyCart cart)
    {
        _registeredCart = cart;
    }

    internal void UnregisterCart(CartFlyCart cart)
    {
        if (ReferenceEquals(_registeredCart, cart))
        {
            _registeredCart = null;
        }
    }

    internal void HandleButtonAdd(
        string? name,
        string? image,
        int quantity,
        Element? buttonElement,
        Ref<Element>? sourceRef,
        string? sourceKey,
        Action? buttonOnAdd)
    {
        int qty = Math.Max(1, quantity);
        int currentReal = GetRealCount();
        int currentDisplayed = ComputeDisplayedCount(currentReal, _inFlightQty.Peek());
        int nextReal = currentReal + qty;

        Element? sourceEl = ResolveSourceElement(buttonElement, sourceRef, sourceKey);
        string? resolvedImage = !string.IsNullOrWhiteSpace(image) ? image : ExtractImageSrc(sourceEl);

        // 1. Announce immediately via polite live region
        _announcement.Value = FormatAnnouncement(name, nextReal);

        // 2. Decide whether to fly a copy (Full motion + clock + both source & cart on screen)
        var motion = MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
        var clock = Root?.Clock;
        Rect srcRect = Rect.Empty;
        Rect cartRect = Rect.Empty;
        bool shouldFly = motion == ArcMotionLevel.Full
            && clock is not null
            && TryResolveFlightRects(sourceEl, out srcRect, out cartRect);

        if (shouldFly && clock is not null)
        {
            if (_inFlightQty.Peek() == 0)
            {
                _flightFloor = currentDisplayed;
            }
            _inFlightQty.Value = _inFlightQty.Peek() + qty;

            LaunchFlight(clock, name, resolvedImage, qty, sourceEl, buttonElement, srcRect, cartRect);
        }

        // 3. Commit real count & callbacks immediately on press
        if (Count is null)
        {
            _hasSetUncontrolled = true;
            _uncontrolledCount.Value = nextReal;
        }
        CountChanged?.Invoke(nextReal);
        OnAdd?.Invoke(new CartFlyAddOptions(name, resolvedImage, sourceEl, qty));
        buttonOnAdd?.Invoke();
    }

    private void LaunchFlight(
        UIClock clock,
        string? name,
        string? image,
        int quantity,
        Element? sourceEl,
        Element? buttonEl,
        Rect srcRect,
        Rect cartRect)
    {
        float sourceRadius = sourceEl is not null ? ExtractCornerRadius(sourceEl, srcRect) : 12f;
        Bitmap? snapshot = null;
        if (sourceEl is { IsAttached: true })
        {
            snapshot = sourceEl.CaptureSubtreeSnapshot(scale: 2f, clear: Color.Transparent);
        }

        Point p0 = srcRect.Center;
        Point p3 = cartRect.Center;
        var (p1, p2) = CartFlyTrajectory.ComputeControlPoints(p0, p3);
        double durationMs = CartFlyTrajectory.ComputeDurationMs(p0, p3);

        var flight = new CartFlyFlight
        {
            Id = ++_nextFlightId,
            Name = name,
            Image = image,
            Quantity = quantity,
            SourceRect = srcRect,
            SourceRadius = sourceRadius,
            P0 = p0,
            P1 = p1,
            P2 = p2,
            P3 = p3,
            StartTime = clock.Now,
            DurationMs = durationMs,
            Snapshot = snapshot,
            Progress = 0.0,
            Caught = false,
        };

        _flights.Add(flight);

        // Subtle tactile recoil on the underlying source photo (without touching button press scale)
        if (sourceEl is { IsAttached: true } && !ReferenceEquals(sourceEl, buttonEl))
        {
            TriggerSourceRecoil(sourceEl);
        }

        if (!_hasActiveFlights.Peek())
        {
            _hasActiveFlights.Value = true;
        }

        InvalidateOverlay();
        EnsureLoop(clock);
    }

    private void TriggerSourceRecoil(Element target)
    {
        for (int i = 0; i < _recoils.Count; i++)
        {
            if (ReferenceEquals(_recoils[i].Target, target))
            {
                _recoils[i].AddImpulse();
                return;
            }
        }
        _recoils.Add(new CartFlySourceRecoil(target));
    }

    private void EnsureLoop(UIClock clock)
    {
        _clock = clock;
        if (_frameTimer is not null)
        {
            return;
        }
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _tickDelegate ??= StepFrame;
        _frameTimer = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _clock = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopLoop();
            return;
        }

        TimeSpan now = _clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        // 1. Advance active source photo recoils
        for (int i = _recoils.Count - 1; i >= 0; i--)
        {
            if (!_recoils[i].Step(dt))
            {
                _recoils.RemoveAt(i);
            }
        }

        // 2. Advance all concurrent flights
        int landedQtyThisFrame = 0;
        int catchesThisFrame = 0;

        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            var flight = _flights[i];
            double elapsedMs = Math.Max(0.0, (now - flight.StartTime).TotalMilliseconds);
            double progress = flight.DurationMs > 0.0 ? elapsedMs / flight.DurationMs : 1.0;
            flight.Progress = Math.Clamp(progress, 0.0, 1.0);

            if (!flight.Caught && progress >= CartFlyTrajectory.CatchProgress)
            {
                flight.Caught = true;
                landedQtyThisFrame += flight.Quantity;
                catchesThisFrame++;
            }

            if (progress >= 1.0)
            {
                _flights.RemoveAt(i);
                flight.Dispose();
            }
        }

        if (landedQtyThisFrame > 0)
        {
            _flightFloor += landedQtyThisFrame;
            int remaining = Math.Max(0, _inFlightQty.Peek() - landedQtyThisFrame);
            _inFlightQty.Value = remaining;
        }

        for (int c = 0; c < catchesThisFrame; c++)
        {
            _registeredCart?.TriggerCatch();
        }

        if (_flights.Count > 0)
        {
            InvalidateOverlay();
        }
        else if (_hasActiveFlights.Peek())
        {
            _hasActiveFlights.Value = false;
        }

        if (_flights.Count > 0 || _recoils.Count > 0)
        {
            _tickDelegate ??= StepFrame;
            _frameTimer = _clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void InvalidateOverlay()
    {
        _overlayPaintVersion++;
        if (_overlaySurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintOverlay(DrawingSurfacePaintContext ctx)
    {
        _overlayPaintCount++;
        if (_flights.Count == 0)
        {
            return;
        }
        bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
        CartFlyFlightRenderer.PaintFlights(ctx.DrawingContext, _flights, isDark);
    }

    private bool TryResolveFlightRects(Element? sourceEl, out Rect sourceRect, out Rect cartRect)
    {
        sourceRect = Rect.Empty;
        cartRect = Rect.Empty;

        if (sourceEl is not { IsAttached: true })
        {
            return false;
        }

        Element? cartTarget = _registeredCart?.GetCatchTargetElement();
        if (cartTarget is not { IsAttached: true })
        {
            return false;
        }

        sourceRect = ReadViewportRect(sourceEl);
        cartRect = ReadViewportRect(cartTarget);

        Size viewport = Root?.ViewportSize ?? default;
        if (viewport.Width <= 1f || viewport.Height <= 1f)
        {
            viewport = new Size(1920f, 1080f);
        }

        return IsRectOnScreen(sourceRect, viewport) && IsRectOnScreen(cartRect, viewport);
    }

    private static Rect ReadViewportRect(Element el)
    {
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            rect = el.BoundingRect;
        }
        return rect;
    }

    private static bool IsRectOnScreen(Rect rect, Size viewport)
        => rect.IsFinite
            && rect.Width > 0.5f
            && rect.Height > 0.5f
            && rect.Right > 0f
            && rect.Left < viewport.Width
            && rect.Bottom > 0f
            && rect.Top < viewport.Height;

    private Element? ResolveSourceElement(Element? buttonEl, Ref<Element>? sourceRef, string? sourceKey)
    {
        if (sourceRef?.Current is { IsAttached: true } explicitEl)
        {
            return explicitEl;
        }

        // Closest [data-cart-fly-item] ancestor -> first [data-cart-fly-source] inside it
        if (buttonEl is not null)
        {
            Element? itemAncestor = FindClosestWithAttribute(buttonEl, "data-cart-fly-item");
            if (itemAncestor is not null)
            {
                Element? inCard = FindDescendantWithAttribute(itemAncestor, "data-cart-fly-source", null);
                if (inCard is not null)
                {
                    return inCard;
                }
            }
        }

        // Optional explicit SourceKey lookup across the root tree
        if (!string.IsNullOrWhiteSpace(sourceKey) && Root?.RootElement is { } rootEl)
        {
            Element? keyed = FindDescendantWithAttribute(rootEl, "data-cart-fly-source", sourceKey);
            if (keyed is not null)
            {
                return keyed;
            }
        }

        return buttonEl;
    }

    private static Element? FindClosestWithAttribute(Element start, string attr)
    {
        Element? cur = start;
        while (cur is not null)
        {
            if (cur.GetAttribute(attr) is not null)
            {
                return cur;
            }
            cur = cur.Parent;
        }
        return null;
    }

    private static Element? FindDescendantWithAttribute(Element root, string attr, string? expectedValue)
    {
        var queue = new Queue<Element>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            string? val = cur.GetAttribute(attr);
            if (val is not null && (expectedValue is null || string.Equals(val, expectedValue, StringComparison.Ordinal)))
            {
                return cur;
            }
            for (int i = 0; i < cur.Children.Count; i++)
            {
                queue.Enqueue(cur.Children[i]);
            }
        }
        return null;
    }

    private static string? ExtractImageSrc(Element? sourceEl)
    {
        if (sourceEl is null) return null;
        if (sourceEl.GetAttribute("src") is { Length: > 0 } direct) return direct;
        var queue = new Queue<Element>();
        queue.Enqueue(sourceEl);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (cur.GetAttribute("src") is { Length: > 0 } found) return found;
            for (int i = 0; i < cur.Children.Count; i++)
            {
                queue.Enqueue(cur.Children[i]);
            }
        }
        return null;
    }

    private static float ExtractCornerRadius(Element el, Rect rect)
    {
        var cs = el.ComputedStyle;
        if (cs is null) return 12f;
        var tl = cs.BorderTopLeftRadius;
        if (tl.IsZero) return 0f;
        return MathF.Max(0f, tl.Horizontal.Resolve(rect.Width));
    }

    private int GetRealCount()
    {
        if (Count is int controlled)
        {
            return Math.Max(0, controlled);
        }
        return _hasSetUncontrolled ? Math.Max(0, _uncontrolledCount.Peek()) : Math.Max(0, DefaultCount);
    }

    private int GetRealCountReactive()
    {
        if (Count is int controlled)
        {
            return Math.Max(0, controlled);
        }
        int val = _uncontrolledCount.Value;
        return _hasSetUncontrolled ? Math.Max(0, val) : Math.Max(0, DefaultCount);
    }

    private int ComputeDisplayedCount(int realCount, int inFlight)
    {
        if (inFlight <= 0)
        {
            return realCount;
        }
        return Math.Min(realCount, Math.Max(_flightFloor, realCount - inFlight));
    }

    private string FormatAnnouncement(string? name, int newCount)
    {
        if (Announce is not null)
        {
            return Announce(name, newCount);
        }

        string spokenCount = FormatCountLabel(newCount);
        string prefix = !string.IsNullOrWhiteSpace(name)
            ? $"{name} added to cart."
            : "Added to cart.";
        string suffix = newCount <= 0
            ? "Cart is empty."
            : $"{spokenCount} in cart.";
        return $"{prefix} {suffix}";
    }

    private void DisposeAllFlights()
    {
        for (int i = 0; i < _flights.Count; i++)
        {
            _flights[i].Dispose();
        }
        _flights.Clear();
    }

    private void ClearAllRecoils()
    {
        for (int i = 0; i < _recoils.Count; i++)
        {
            _recoils[i].Clear();
        }
        _recoils.Clear();
    }

    internal sealed class Scope(CartFly owner, int displayedCount, ArcMotionLevel motionLevel)
    {
        internal CartFly Owner { get; } = owner;
        internal int DisplayedCount { get; } = displayedCount;
        internal ArcMotionLevel MotionLevel { get; } = motionLevel;

        internal string FormatCountLabel(int count) => Owner.FormatCountLabel(count);
        internal void RegisterCart(CartFlyCart cart) => Owner.RegisterCart(cart);
        internal void UnregisterCart(CartFlyCart cart) => Owner.UnregisterCart(cart);

        internal void Add(
            string? name,
            string? image,
            int quantity,
            Element? buttonElement,
            Ref<Element>? sourceRef,
            string? sourceKey,
            Action? buttonOnAdd)
            => Owner.HandleButtonAdd(name, image, quantity, buttonElement, sourceRef, sourceKey, buttonOnAdd);
    }
}

/// <summary>
/// Destination shopping bag/basket inside a <see cref="CartFly"/> that catches flying copies with
/// additive-impulse spring physics (vertical dip, base-anchored squash/stretch, alternating subtle
/// side rock, and badge pop) and displays the landed count on an odometer-rolling morph-width badge.
/// Renders as a button when <see cref="OnClick"/> is set, or <c>role="img"</c> otherwise.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timer is disposed in Component.OnUnmount.")]
public sealed partial class CartFlyCart : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _cartRef = new();
    private readonly Ref<Element> _bagWrapRef = new();
    private readonly Ref<Element> _badgeWrapRef = new();
    private readonly CartFlyBagCatchState _catch = new();

    private Action? _tickDelegate;
    private IDisposable? _animTimer;
    private UIClock? _clock;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    /// <summary>Optional visible label node beside the bag icon (e.g. <c>new Text("Bag")</c>).</summary>
    public Node? Label { get; set; }

    /// <summary>Optional visible label string beside the bag icon (convenience alternative to <see cref="Label"/>).</summary>
    public string? LabelText { get; set; }

    /// <summary>Accessible name override. Defaults to <c>"Cart, {countLabel}"</c> reflecting the landed count.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Icon displayed at 20px. Defaults to <see cref="ArcIcons.ShoppingBag"/>.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Makes the cart an interactive button (for example to open a cart drawer). Omit for <c>role="img"</c>.</summary>
    public Action<PointerEvent>? OnClick { get; set; }

    /// <summary>Ref to the rendered button or container element (for returning focus after closing a drawer).</summary>
    public Ref<Element>? Ref { get; set; }

    /// <summary>Additional Tailwind classes merged onto the cart element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles merged onto the cart element.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for physics tests
    internal int CatchCount => _catch.CatchCount;
    internal double BagDipY => _catch.DipY;
    internal double BagDipVelocity => _catch.DipVelocity;
    internal double BagSquash => _catch.Squash;
    internal double BagRockDeg => _catch.RockDeg;
    internal double BadgePop => _catch.BadgePop;
    internal bool IsCatchAnimating => _animTimer is not null;

    protected override void OnUnmount()
    {
        StopAnimLoop();
        _catch.Reset();
    }

    internal Element? GetCatchTargetElement()
        => _bagWrapRef.Current is { IsAttached: true } bag ? bag : (Ref ?? _cartRef).Current;

    internal void TriggerCatch()
    {
        if (_lastMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        // Accumulate impulses directly into current velocities so rapid catches stack cleanly
        _catch.AddCatchImpulse();
        ApplyTransforms();

        if (Root?.Clock is { } clock)
        {
            EnsureAnimLoop(clock);
        }
    }

    protected override Node Build()
    {
        bool hasScope = TryUse<CartFly.Scope>(out var scope);
        int count = hasScope ? scope.DisplayedCount : 0;
        var motion = hasScope ? scope.MotionLevel : ArcThemeManager.MotionLevel;
        _lastMotionLevel = motion;

        UseEffect(() =>
        {
            if (!hasScope || scope is null) return null;
            scope.RegisterCart(this);
            return () => scope.UnregisterCart(this);
        }, scope?.Owner);

        string countSpoken = scope is not null
            ? scope.FormatCountLabel(count)
            : CartFly.DefaultCountLabel(count);
        string accessibleName = !string.IsNullOrWhiteSpace(AriaLabel)
            ? AriaLabel!
            : $"Cart, {countSpoken}";

        var iconDoc = Icon ?? ArcIcons.ShoppingBag;
        var iconEl = ArcParts.Glyph(iconDoc, "size-5 shrink-0 pointer-events-none");

        var bagChildren = new NodeList { iconEl };

        if (count > 0)
        {
            string digits = count.ToString(CultureInfo.InvariantCulture);
            Node digitContent = motion == ArcMotionLevel.Full
                ? new ArcSpringWidth
                {
                    Key = "__arc-cart-fly-badge-width",
                    ContentKey = digits.Length.ToString(CultureInfo.InvariantCulture),
                    Spring = ArcSpring.Morph,
                    Children =
                    [
                        new ArcRollingDigits
                        {
                            Text = digits,
                            Class = "text-[11px] font-semibold leading-none text-background",
                        },
                    ],
                }
                : new Span(digits)
                {
                    Class = "text-[11px] font-semibold leading-none tabular-nums text-background",
                };

            string? badgeEnterAnim = motion switch
            {
                ArcMotionLevel.Full => "animate-arc-dot-pop",
                ArcMotionLevel.Reduced => "animate-arc-fade-in",
                _ => null,
            };

            var badgePill = new Span
            {
                Key = "__arc-cart-fly-badge-pill",
                Class = ArcParts.Cn(
                    "pointer-events-none inline-flex h-[18px] min-w-[18px] items-center justify-center rounded-pill bg-foreground px-1 text-[11px] font-semibold leading-none text-background ring-2 ring-[var(--cart-fly-ring,var(--arc-surface))] select-none",
                    badgeEnterAnim),
                Children = [digitContent],
            };

            var badgeWrap = new Span
            {
                Key = "__arc-cart-fly-badge",
                Ref = _badgeWrapRef,
                Class = "pointer-events-none absolute -top-1.5 -right-2 inline-flex items-center justify-center",
                Style = _catch.IsActive ? FormattableString.Invariant($"transform: {_catch.FormatBadgeTransform()};") : null,
                Children = [badgePill],
            };
            badgeWrap.Attributes["data-slot"] = "arc-cart-fly-badge";
            badgeWrap.Attributes["aria-hidden"] = "true";
            bagChildren.Add(badgeWrap);
        }

        // Base-anchored transform-origin (50% 88%) so the bag squashes cleanly on its base
        var bagWrap = new Span
        {
            Key = "__arc-cart-fly-bag",
            Ref = _bagWrapRef,
            Class = "relative inline-flex size-5 items-center justify-center shrink-0",
            Style = _catch.IsActive
                ? FormattableString.Invariant($"transform-origin: 50% 88%; transform: {_catch.FormatBagTransform()};")
                : "transform-origin: 50% 88%;",
            Children = bagChildren,
        };
        bagWrap.Attributes["data-slot"] = "arc-cart-fly-bag";
        bagWrap.Attributes["aria-hidden"] = "true";

        var innerChildren = new NodeList { bagWrap };
        Node? labelNode = Label ?? (!string.IsNullOrEmpty(LabelText) ? new UIText(LabelText) : null);
        if (labelNode is not null)
        {
            var labelSpan = new Span
            {
                Class = "text-sm font-medium leading-none select-none",
                Children = [labelNode],
            };
            labelSpan.Attributes["aria-hidden"] = "true";
            innerChildren.Add(labelSpan);
        }

        var effectiveRef = Ref ?? _cartRef;
        bool interactive = OnClick is not null;
        string baseClasses = interactive
            ? "inline-flex min-h-[38px] items-center justify-center gap-2 rounded-control border border-border bg-surface px-3 py-1.5 text-foreground shadow-resting transition-colors hover:bg-surface-muted hover:border-border-strong cursor-pointer outline-none select-none arc-press-97 focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background"
            : "inline-flex min-h-[38px] items-center justify-center gap-2 rounded-control px-2.5 py-1.5 text-foreground select-none";

        ElementNode root;
        if (interactive)
        {
            var btn = new UIButton
            {
                Ref = effectiveRef,
                OnClick = OnClick,
                Children = innerChildren,
            };
            btn.Attributes["type"] = "button";
            root = ArcParts.Style(btn, "arc-cart-fly-cart", baseClasses, Class, Rest);
        }
        else
        {
            var div = new Div
            {
                Ref = effectiveRef,
                Children = innerChildren,
            };
            div.Attributes["role"] = "img";
            root = ArcParts.Style(div, "arc-cart-fly-cart", baseClasses, Class, Rest);
        }

        root.Attributes["aria-label"] = accessibleName;
        root.Attributes["data-count"] = count.ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrEmpty(Style))
        {
            root.Style = Style;
        }
        return root;
    }

    private void EnsureAnimLoop(UIClock clock)
    {
        _clock = clock;
        if (_animTimer is not null)
        {
            return;
        }
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _tickDelegate ??= StepCatchPhysics;
        _animTimer = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopAnimLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _clock = null;
        _hasLastFrameTime = false;
    }

    private void StepCatchPhysics()
    {
        _animTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopAnimLoop();
            return;
        }

        TimeSpan now = _clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        bool stillMoving = _catch.Step(dt);
        if (stillMoving)
        {
            ApplyTransforms();
            _tickDelegate ??= StepCatchPhysics;
            _animTimer = _clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            ClearTransforms();
            _hasLastFrameTime = false;
        }
    }

    private void ApplyTransforms()
    {
        _bagWrapRef.Current?.SetStyleOverride("transform", _catch.FormatBagTransform());
        _badgeWrapRef.Current?.SetStyleOverride("transform", _catch.FormatBadgeTransform());
    }

    private void ClearTransforms()
    {
        _bagWrapRef.Current?.SetStyleOverride("transform", null);
        _badgeWrapRef.Current?.SetStyleOverride("transform", null);
    }
}

/// <summary>
/// Trigger button inside a <see cref="CartFly"/> that launches a flying product copy on press and
/// confirms in place with a self-drawing checkmark without shifting button width. Pressing again
/// during confirmation redraws the tick and resets <see cref="ConfirmForMs"/>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Confirmation timer is disposed in Component.OnUnmount.")]
public sealed partial class CartFlyButton : Component
{
    private const string CheckPathData = "M4 12l5 5L20 6";

    private readonly State<int> _confirmGen = new(0);
    private readonly Ref<Element> _btnRef = new();
    private IDisposable? _confirmTimer;
    private int _activeGen;

    /// <summary>Product name used in the accessible button label (<c>"Add to cart, {Name}"</c>) and live announcement.</summary>
    public string? Name { get; set; }

    /// <summary>Optional image URL for the flying copy. Defaults to the source element's <c>src</c> or rendered snapshot.</summary>
    public string? Image { get; set; }

    /// <summary>Explicit source element the flying copy launches from. Defaults to <c>[data-cart-fly-source]</c> inside closest <c>[data-cart-fly-item]</c>, then the button.</summary>
    public Ref<Element>? SourceRef { get; set; }

    /// <summary>Optional key matching a <c>data-cart-fly-source="{SourceKey}"</c> element when outside an item wrapper.</summary>
    public string? SourceKey { get; set; }

    /// <summary>Number of items added per press (default 1).</summary>
    public int Quantity { get; set; } = 1;

    /// <summary>Resting label (default <c>"Add to cart"</c>).</summary>
    public string Label { get; set; } = "Add to cart";

    /// <summary>Confirmation label shown after press (default <c>"Added"</c>).</summary>
    public string AddedLabel { get; set; } = "Added";

    /// <summary>Duration in milliseconds that <see cref="AddedLabel"/> stays visible before returning to <see cref="Label"/> (default 1600).</summary>
    public int ConfirmForMs { get; set; } = 1600;

    /// <summary>Button visual variant: filled <see cref="CartFlyButtonVariant.Primary"/> or quiet bordered <see cref="CartFlyButtonVariant.Secondary"/>.</summary>
    public CartFlyButtonVariant Variant { get; set; } = CartFlyButtonVariant.Primary;

    /// <summary>Callback invoked immediately on press (for updating external cart lines).</summary>
    public Action? OnAdd { get; set; }

    /// <summary>Disables the button (for example when sold out).</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional ref to the underlying button element.</summary>
    public Ref<Element>? Ref { get; set; }

    /// <summary>Additional Tailwind classes merged onto the button.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles merged onto the button.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for tests
    internal bool IsConfirming => _confirmGen.Peek() > 0;
    internal int ConfirmGeneration => _confirmGen.Peek();

    protected override void OnUnmount()
    {
        _confirmTimer?.Dispose();
        _confirmTimer = null;
    }

    protected override Node Build()
    {
        bool hasScope = TryUse<CartFly.Scope>(out var scope);
        var motion = hasScope ? scope.MotionLevel : ArcThemeManager.MotionLevel;
        var tokens = ArcThemeManager.Tokens;

        int gen = _confirmGen.Value;
        bool confirming = gen > 0;
        string idleText = string.IsNullOrEmpty(Label) ? "Add to cart" : Label;
        string addedText = string.IsNullOrEmpty(AddedLabel) ? "Added" : AddedLabel;

        Color checkColor = Variant == CartFlyButtonVariant.Primary
            ? tokens.Background
            : tokens.Foreground;

        // Build active face (idle text OR self-drawing checkmark + added text)
        Node activeFace;
        if (confirming)
        {
            Node checkGlyph = motion == ArcMotionLevel.Full
                ? new ArcStrokeDraw
                {
                    Key = FormattableString.Invariant($"cart-fly-check-{gen}"),
                    PathData = CheckPathData,
                    Size = 14f,
                    StrokeWidth = 2.2f,
                    StrokeColor = checkColor,
                    Spring = ArcSpring.Snappy,
                }
                : ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 pointer-events-none");

            activeFace = new Span
            {
                Class = "inline-flex items-center justify-center gap-1.5 whitespace-nowrap",
                Children = [checkGlyph, new UIText(addedText)],
            };
        }
        else
        {
            activeFace = new Span(idleText) { Class = "whitespace-nowrap" };
        }

        // Crossfade face: Full = rise + blur swap, Reduced = plain fade, Off = immediate swap
        Node facePresenter;
        if (motion == ArcMotionLevel.Off)
        {
            facePresenter = activeFace;
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            facePresenter = new Span
            {
                Key = confirming ? FormattableString.Invariant($"cf-red-{gen}") : "cf-red-idle",
                Class = "inline-flex items-center justify-center whitespace-nowrap animate-arc-fade-in",
                Children = [activeFace],
            };
        }
        else
        {
            facePresenter = new ArcBlurSwap
            {
                Key = "__arc-cart-fly-swap",
                ContentKey = confirming ? FormattableString.Invariant($"added-{gen}") : "idle",
                Mode = ArcSwapMode.BlurSwap,
                Content = activeFace,
            };
        }

        // Both Label and AddedLabel (+ check icon) share one CSS grid cell so width NEVER shifts
        var idleSizer = new Span(idleText)
        {
            Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
        };
        idleSizer.Attributes["aria-hidden"] = "true";

        var addedSizer = new Span
        {
            Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap inline-flex items-center justify-center gap-1.5",
            Children =
            [
                new Span { Class = "inline-block size-3.5 shrink-0" },
                new UIText(addedText),
            ],
        };
        addedSizer.Attributes["aria-hidden"] = "true";

        var liveFaceSlot = new Span
        {
            Class = "col-start-1 row-start-1 inline-flex items-center justify-center whitespace-nowrap",
            Children = [facePresenter],
        };

        // Visible face is hidden from AT so swapping to Added never renames the button mid-press
        var faceGrid = new Span
        {
            Class = "grid place-items-center",
            Children = [idleSizer, addedSizer, liveFaceSlot],
        };
        faceGrid.Attributes["aria-hidden"] = "true";

        string variantClass = Variant == CartFlyButtonVariant.Secondary
            ? "bg-surface text-foreground border-border hover:bg-surface-muted hover:border-border-strong hover:shadow-resting disabled:bg-surface-muted disabled:text-muted disabled:border-border"
            : "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting active:opacity-[0.84] disabled:opacity-[0.52]";

        string baseClasses = ArcParts.Cn(
            "relative inline-flex min-h-[var(--arc-control-md)] items-center justify-center rounded-control border px-4 text-sm font-medium whitespace-nowrap outline-none select-none cursor-pointer " +
            "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
            "disabled:pointer-events-none disabled:cursor-not-allowed",
            motion == ArcMotionLevel.Full ? "arc-press-965" : "transition-colors",
            variantClass);

        var effectiveRef = Ref ?? _btnRef;
        var btn = new UIButton
        {
            Ref = effectiveRef,
            Disabled = Disabled,
            OnClick = e => HandleClick(e, scope, effectiveRef),
            Children = [faceGrid],
        };
        btn.Attributes["type"] = "button";

        var styled = ArcParts.Style(btn, "arc-cart-fly-button", baseClasses, Class, Rest);
        styled.Attributes["data-variant"] = Variant == CartFlyButtonVariant.Secondary ? "secondary" : "primary";
        styled.Attributes["data-state"] = confirming ? "added" : "idle";
        styled.Attributes["data-confirm-gen"] = gen.ToString(CultureInfo.InvariantCulture);

        // Accessible name carries product context and stays stable across the confirmation swap
        if (styled.Attributes["aria-label"] is null)
        {
            styled.Attributes["aria-label"] = !string.IsNullOrWhiteSpace(Name)
                ? $"{idleText}, {Name}"
                : idleText;
        }

        if (!string.IsNullOrEmpty(Style))
        {
            styled.Style = Style;
        }
        return styled;
    }

    private void HandleClick(PointerEvent e, CartFly.Scope? scope, Ref<Element> effectiveRef)
    {
        if (Disabled || e.DefaultPrevented)
        {
            return;
        }

        // Increment generation on EVERY press so re-pressing during confirmation redraws the tick & resets the timer
        int nextGen = ++_activeGen;
        _confirmGen.Value = nextGen;

        _confirmTimer?.Dispose();
        _confirmTimer = null;

        int holdMs = Math.Max(0, ConfirmForMs);
        if (holdMs > 0 && Root?.Clock is { } clock)
        {
            _confirmTimer = clock.Schedule(TimeSpan.FromMilliseconds(holdMs), () =>
            {
                _confirmTimer = null;
                if (IsMounted && _activeGen == nextGen)
                {
                    _confirmGen.Value = 0;
                }
            });
        }

        Element? btnEl = effectiveRef.Current ?? e.CurrentTarget as Element;
        if (scope is not null)
        {
            scope.Add(Name, Image, Quantity, btnEl, SourceRef, SourceKey, OnAdd);
        }
        else
        {
            OnAdd?.Invoke();
        }
    }
}
