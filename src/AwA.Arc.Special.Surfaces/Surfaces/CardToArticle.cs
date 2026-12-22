using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>What opened, switched, or closed a <see cref="CardToArticle"/> article.</summary>
public enum CardToArticleChangeReason
{
    /// <summary>Code: <see cref="CardToArticle.OpenItemId"/> changed, or <see cref="CardToArticle.Open"/> / <see cref="CardToArticle.Close"/> was called.</summary>
    Programmatic,

    /// <summary>A pointer clicked or tapped a story card.</summary>
    Click,

    /// <summary>Enter or Space activated a focused story card.</summary>
    Keyboard,

    /// <summary>The article's circular close button.</summary>
    CloseButton,

    /// <summary>The Escape key.</summary>
    Escape,

    /// <summary>The article was pulled down and released past the threshold or flicked downward.</summary>
    Drag,

    /// <summary>The mouse wheel or trackpad scrolled up past the top of the article.</summary>
    Wheel,

    /// <summary>The frosted backdrop outside the article sheet was clicked.</summary>
    Backdrop,
}

/// <summary>Event data raised when the open article of a <see cref="CardToArticle"/> changes.</summary>
public sealed class CardToArticleOpenChangedEventArgs : EventArgs
{
    public CardToArticleOpenChangedEventArgs(string? oldId, string? newId, CardToArticleChangeReason reason)
    {
        OldId = oldId;
        NewId = newId;
        Reason = reason;
    }

    /// <summary>The id of the article that was open before; null when none was.</summary>
    public string? OldId { get; }

    /// <summary>The id of the article that is open now; null when closed.</summary>
    public string? NewId { get; }

    /// <summary>What caused the change.</summary>
    public CardToArticleChangeReason Reason { get; }
}

/// <summary>
/// Customizable labels and accessible names for <see cref="CardToArticle"/> (English by default).
/// </summary>
public sealed class CardToArticleLabels
{
    public static CardToArticleLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static CardToArticleLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static CardToArticleLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static CardToArticleLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new CardToArticleLabels
        {
            Close = ArcLocalization.Text(localization, "arc.CardToArticle.Close", d.Close),
            CardName = item => string.IsNullOrWhiteSpace(item.Meta)
                ? item.Title
                : ArcLocalization.Text(localization, "arc.CardToArticle.CardName", "{0}, {1}", item.Title, item.Meta),
            ArticleName = item => ArcLocalization.Text(localization, "arc.CardToArticle.ArticleName", "{0}", item.Title),
        };
    }

    /// <summary>The accessible name of the article's close button.</summary>
    public string Close { get; init; } = "Close article";

    /// <summary>The accessible name of a card (default: title + reading time meta when present).</summary>
    public Func<CardToArticleItem, string> CardName { get; init; } =
        static item => string.IsNullOrWhiteSpace(item.Meta) ? item.Title : $"{item.Title}, {item.Meta}";

    /// <summary>The accessible name of the open article dialog (default: the story's title).</summary>
    public Func<CardToArticleItem, string> ArticleName { get; init; } = static item => item.Title;
}

/// <summary>One editorial story card inside <see cref="CardToArticle"/>.</summary>
public sealed record CardToArticleItem(
    string Id,
    string Tag,
    string Title,
    string Meta,
    string Author,
    string Published,
    string Body,
    int SceneIndex = 0)
{
    /// <summary>Parameterless constructor enabling object-initializer syntax.</summary>
    public CardToArticleItem() : this("", "", "", "", "", "", "", 0) { }

    /// <summary>Accessible text alternative for the hero illustration/image.</summary>
    public string? ImageAlt { get; init; }

    /// <summary>Optional raster image cover-cropped over the card and article hero.</summary>
    public Bitmap? Image { get; init; }

    /// <summary>Optional custom vector painter drawn into the hero bounds.</summary>
    public Action<DrawingContext, Rect>? Artwork { get; init; }

    /// <summary>Optional author avatar bitmap; when null, renders author initials on a series color circle.</summary>
    public Bitmap? Avatar { get; init; }

    /// <summary>Optional custom AwAUI node rendered as the article body instead of prose text.</summary>
    public Node? BodyNode { get; init; }

    /// <summary>Optional arbitrary body data rendered via <see cref="CardToArticle.BodyTemplate"/>.</summary>
    public object? BodyData { get; init; }
}

/// <summary>
/// Editorial grid of story cards that morph smoothly via shared-element FLIP spring physics into a full
/// centered reading sheet (Arc Card to article, design reference).
/// <para>
/// Each card renders its cover-cropped illustration, bottom scrim, frosted tag pill, balanced headline, and
/// reading time at proportional fractions of its width W so the card and article hero are geometrically
/// identical at two scales. Opening grows the sheet out of the card on a critically damped 0.52s spring while
/// counter-scaling the body and close button, compensating corner radii for non-uniform scale, blurring the
/// page backdrop, staggering the body rise, and popping in the circular frosted close button. Closing flies
/// the sheet back onto the card on a 0.44s spring with momentum-preserving mid-flight reversal.
/// </para>
/// </summary>
public sealed partial class CardToArticle : Component
{
    private enum ArticlePhase
    {
        Closed,
        Opening,
        Open,
        Closing,
    }

    private enum TweenEase
    {
        Linear,
        Standard,
        Enter,
        EaseOut,
    }

    private static readonly IReadOnlyList<CardToArticleItem> s_defaultItems = CardToArticleSamples.Stories();

    // Only incremented when mounting/unmounting the overlay portal or switching stories from events/methods.
    // NEVER mutated inside Build() or inside the animation frame loop (zero per-frame DOM rebuilds, zero AW1005).
    private readonly State<int> _mountRev = new(0);
    private readonly State<bool> _isNarrow = new(false);
    private string? _mountedItemId;

    // Element refs for imperative zero-rebuild animation & geometry measurement.
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _gridRef = new();
    private readonly Ref<Element> _backdropRef = new();
    private readonly Ref<Element> _liftRef = new();
    private readonly Ref<Element> _frameRef = new();
    private readonly Ref<Element> _scrollerRef = new();
    private readonly Ref<Element> _heroWrapRef = new();
    private readonly Ref<Element> _heroCanvasRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _progressRef = new();
    private readonly Ref<Element> _closeWrapRef = new();
    private readonly Ref<Element> _closeBtnRef = new();
    private readonly Dictionary<string, Ref<Element>> _cardRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _cardSurfaceRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CardToArticleHeroPainter> _cardPainters = new(StringComparer.Ordinal);
    private readonly CardToArticleHeroPainter _articleHeroPainter = new();
    private readonly ScrollController _scrollController = new();
    private readonly CardToArticlePullGesture _pullGesture = new();

    private IReadOnlyList<CardToArticleItem> _currentItems = s_defaultItems;
    private bool _initialized;
    private string? _lastControlledOpenId;
    private string? _logicalOpenId;
    private string? _awayCardId;
    private string? _hoveredCardId;
    private string? _pressedCardId;
    private bool _lastCardActivationKeyboard;

    // Live animation state (plain fields -> mutated on timer ticks -> SetStyleOverride + InvalidatePaint only).
    private ArticlePhase _phase = ArticlePhase.Closed;
    private double _flightProgress;
    private double _flightVelocity;
    private double _flightTarget;
    private SpringSpec _flightSpring = CardToArticleLayout.OpenSpring;

    private double _scrimProgress;
    private double _scrimStart;
    private double _scrimTarget;
    private double _scrimElapsed;
    private double _scrimDuration;
    private TweenEase _scrimEase = TweenEase.Enter;

    private double _bodyReveal;
    private double _bodyStart;
    private double _bodyTarget;
    private double _bodyElapsed;
    private double _bodyDelay;
    private double _bodyDuration;
    private bool _bodyTravel;
    private TweenEase _bodyEase = TweenEase.Standard;

    private double _closeReveal;
    private double _closeVelocity;
    private double _closeStart;
    private double _closeTarget;
    private double _closeElapsed;
    private double _closeDelay;
    private double _closeDuration;
    private bool _closePop;
    private bool _closeUseSpring;
    private TweenEase _closeEase = TweenEase.EaseOut;

    private double _pullDistance;
    private double _pullVelocity;
    private bool _pullSettling;
    private SpringSpec _pullSpring = CardToArticleLayout.SnapBackSpring;

    private double _readingProgress;
    private Rect _sourceRect;
    private Size _viewportSize = new(960f, 720f);
    private bool _hasSourceRect;
    private bool _pendingFocusClose;
    private long _activePointerId = -1;
    private IDisposable? _animTimer;
    private IDisposable? _wheelIdleTimer;

    public CardToArticle()
    {
        _scrollController.Scrolled += OnArticleScrolled;
    }

    #region Public Properties & Methods

    /// <summary>The stories, in grid order. Falls back to the four curated sample stories when null or empty.</summary>
    public IReadOnlyList<CardToArticleItem>? Items { get; set; }

    /// <summary>Optional controlled open story id; null when closed.</summary>
    public string? OpenItemId { get; set; }

    /// <summary>Width-to-height aspect ratio of the cards and article hero (default 4:3).</summary>
    public double AspectRatio { get; set; } = 4.0 / 3.0;

    /// <summary>Optional template that builds a node for <see cref="CardToArticleItem.BodyData"/>.</summary>
    public Func<object?, Node?>? BodyTemplate { get; set; }

    /// <summary>Grid width at or below which the grid switches from 2 columns to 1 column (default 520).</summary>
    public double ColumnBreakpoint { get; set; } = CardToArticleLayout.ColumnBreakpoint;

    /// <summary>Customizable English/localized labels and accessible names.</summary>
    private CardToArticleLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public CardToArticleLabels Labels
    {
        get => _labelsOverride ?? CardToArticleLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private CardToArticleLabels EffectiveLabels =>
        _labelsOverride ?? CardToArticleLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional explicit width in logical pixels (defaults to responsive 100% up to 680px).</summary>
    public double? Width { get; set; }

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Convenience reduced-motion override.</summary>
    public bool? ReducedMotion { get; set; }

    /// <summary>Whether clicking the blurred backdrop outside the sheet closes the article (default true).</summary>
    public bool DismissOnBackdropClick { get; set; } = true;

    /// <summary>Backwards-compatible callback invoked with the newly opened item (or null when closed).</summary>
    public Action<CardToArticleItem?>? OnOpenItemChanged { get; set; }

    /// <summary>Detailed callback raised whenever the open article changes, including old/new id and cause.</summary>
    public Action<CardToArticleOpenChangedEventArgs>? OpenItemChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The currently open story item, or null when closed.</summary>
    public CardToArticleItem? OpenItem => FindItem(_currentItems, _logicalOpenId);

    /// <summary>Current logical open story id (either controlled or uncontrolled).</summary>
    public string? CurrentOpenItemId => _logicalOpenId;

    /// <summary>Opens the article for the story with <paramref name="id"/> (growing out of its card).</summary>
    public void Open(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }
        OpenCore(id, CardToArticleChangeReason.Programmatic, instant: false);
    }

    /// <summary>Closes the open article (flying it back onto its card).</summary>
    public void Close()
    {
        CloseCore(CardToArticleChangeReason.Programmatic);
    }

    #endregion

    #region Internal Diagnostics / Test Inspection Properties

    internal bool IsArticleMounted => _mountedItemId is not null;
    internal bool IsFlightActive => _phase is ArticlePhase.Opening or ArticlePhase.Closing && _flightProgress > 0.0001 && _flightProgress < 0.9999;
    internal double FlightProgress => _flightProgress;
    internal double FlightVelocity => _flightVelocity;
    internal double ScrimValue => _scrimProgress;
    internal double BodyRevealValue => _bodyReveal;
    internal double CloseRevealValue => _closeReveal;
    internal double PullDistance => _pullDistance;
    internal double ReadingProgress => _readingProgress;
    internal bool IsNarrowGrid => Width is { } w && double.IsFinite(w) && w > 0.0
        ? CardToArticleLayout.Columns(w, ColumnBreakpoint) == 1
        : _isNarrow.Peek();

    internal CardToArticleHeroPainter? GetCardHeroPainter(string id)
        => _cardPainters.TryGetValue(id, out var painter) ? painter : null;

    internal CardToArticleHeroPainter ArticleHeroPainter => _articleHeroPainter;

    internal void CheckWheelIdleForTest(TimeSpan now)
    {
        if (_pullGesture.WheelIdleElapsed(now))
        {
            _wheelIdleTimer?.Dispose();
            _wheelIdleTimer = null;
            FinishPull(CardToArticlePullResult.SnapBack, CardToArticleChangeReason.Wheel);
        }
    }

    #endregion

    protected override void OnUnmount()
    {
        _scrollController.Scrolled -= OnArticleScrolled;
        _animTimer?.Dispose();
        _animTimer = null;
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;
        _activePointerId = -1;
        _phase = ArticlePhase.Closed;
    }

    protected override Node Build()
    {
        _ = _mountRev.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = ResolveMotionLevel(subscribe: true);
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        _currentItems = items;
        _ = _labelsOverride is null ? CardToArticleLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        double safeRatio = CardToArticleLayout.SafeRatio(AspectRatio);

        SyncControlledOpenProp(items, motion);

        // If the currently mounted story was removed from Items, shut down immediately without mutating State in Build().
        string? mountedId = _mountedItemId;
        CardToArticleItem? mountedItem = FindItem(items, mountedId);
        if (mountedId is not null && mountedItem is null)
        {
            ShutDownRemovedStoryInBuild(mountedId);
            mountedId = null;
        }

        // Focus the close button synchronously on commit right after the overlay portal mounts.
        UseEffect(() =>
        {
            if (_pendingFocusClose && _closeBtnRef.Current is { } closeBtn)
            {
                _pendingFocusClose = false;
                closeBtn.Focus();
            }
            return null;
        }, mountedId);

        // Refresh viewport size if available.
        CaptureViewportSize();

        bool narrow = Width is { } explicitW && double.IsFinite(explicitW) && explicitW > 0.0
            ? CardToArticleLayout.Columns(explicitW, ColumnBreakpoint) == 1
            : _isNarrow.Value;

        double radiusPanel = tokens.RadiusPanel;
        double radiusFocus = radiusPanel > 0.0 ? radiusPanel + CardToArticleLayout.CardFocusRingOutset : 0.0;
        double gap = CardToArticleLayout.Gap(narrow ? 1 : 2);
        string gridColumnsCss = narrow ? "minmax(0, 1fr)" : "repeat(2, minmax(0, 1fr))";
        bool fullMotion = motion == ArcMotionLevel.Full;

        var cards = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var cardRef = GetOrCreateRef(_cardRefs, item.Id);
            var surfaceRef = GetOrCreateRef(_cardSurfaceRefs, item.Id);
            var painter = GetOrCreatePainter(item.Id);
            bool isAway = string.Equals(_awayCardId, item.Id, StringComparison.Ordinal);

            var heroSurface = new DrawingSurface(ctx => painter.PaintHero(ctx, item))
            {
                Measure = ctx =>
                {
                    float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
                        ? ctx.AvailableWidth
                        : 320f;
                    return new Size(w, (float)(w / safeRatio));
                },
                AlwaysRepaint = false,
                Class = "pointer-events-none block h-full w-full",
            };
            heroSurface.Attributes["aria-hidden"] = "true";

            string surfaceShadow = string.Equals(_hoveredCardId, item.Id, StringComparison.Ordinal) && !isAway
                ? tokens.ShadowRaised
                : "none";
            string surfaceStyle = string.Create(
                CultureInfo.InvariantCulture,
                $"position: relative; width: 100%; height: 100%; overflow: hidden; border-radius: {radiusPanel:0.##}px; background: {ArcSpecialParts.CssColor(tokens.SurfaceMuted)}; opacity: {(isAway ? 0 : 1)}; box-shadow: {surfaceShadow};{(fullMotion ? " transition: box-shadow 240ms cubic-bezier(0.22, 1, 0.36, 1);" : "")}");

            var surfaceDiv = new Div
            {
                Ref = surfaceRef,
                Style = surfaceStyle,
                Children = [heroSurface],
            };
            surfaceDiv.Attributes["data-slot"] = "arc-card-to-article-surface";

            var focusRing = new Div
            {
                Class = isAway
                    ? "pointer-events-none absolute opacity-0"
                    : "pointer-events-none absolute border-2 border-focus-ring opacity-0 group-focus-visible:opacity-100",
                Style = FormattableString.Invariant(
                    $"inset: -{CardToArticleLayout.CardFocusRingOutset:0.##}px; border-radius: {radiusFocus:0.##}px;"),
            };
            focusRing.Attributes["aria-hidden"] = "true";

            string cardScale = !fullMotion || isAway
                ? "scale(1)"
                : string.Equals(_pressedCardId, item.Id, StringComparison.Ordinal)
                    ? FormattableString.Invariant($"scale({CardToArticleLayout.CardPressScale:0.###})")
                    : string.Equals(_hoveredCardId, item.Id, StringComparison.Ordinal)
                        ? FormattableString.Invariant($"scale({CardToArticleLayout.CardHoverScale:0.###})")
                        : "scale(1)";

            string cardStyle = string.Create(
                CultureInfo.InvariantCulture,
                $"position: relative; display: block; width: 100%; aspect-ratio: {safeRatio:0.######}; padding: 0; border: none; background: transparent; transform-origin: 50% 50%; transform: {cardScale};{(fullMotion ? " transition: transform 240ms cubic-bezier(0.22, 1, 0.36, 1);" : "")}");

            var capturedItem = item;
            var cardBtn = new UIButton
            {
                Key = item.Id,
                Ref = cardRef,
                Class = "group relative block w-full cursor-pointer text-left outline-none select-none",
                Style = cardStyle,
                OnPointerEnter = e => OnCardPointerEnter(capturedItem.Id, e),
                OnPointerLeave = _ => OnCardPointerLeave(capturedItem.Id),
                OnPointerDown = e => OnCardPointerDown(capturedItem.Id, e),
                OnPointerUp = e => OnCardPointerUp(capturedItem.Id, e),
                OnPointerCancel = _ => OnCardPointerLeave(capturedItem.Id),
                OnKeyDown = e => OnCardKeyDown(e),
                OnClick = e => OnCardClicked(capturedItem, e),
                Children = [surfaceDiv, focusRing],
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["aria-label"] = labels.CardName(item);
            cardBtn.Attributes["aria-expanded"] = isAway ? "true" : "false";
            cardBtn.Attributes["data-slot"] = "arc-card-to-article-card";
            cardBtn.Attributes["data-item-id"] = item.Id;
            cardBtn.Attributes["data-away"] = isAway ? "true" : "false";
            cards.Add(cardBtn);
        }

        // Hidden width observer to track container width against ColumnBreakpoint without layout thrashing.
        var widthObserver = new DrawingSurface
        {
            AlwaysRepaint = false,
            Style = "position: absolute; left: 0; right: 0; top: 0; height: 1px; pointer-events: none;",
            OnContentBoxChanged = (box, _) => HandleGridWidthChanged(box.Width),
        };
        widthObserver.Attributes["aria-hidden"] = "true";

        var gridDiv = new Div
        {
            Ref = _gridRef,
            Style = FormattableString.Invariant(
                $"display: grid; grid-template-columns: {gridColumnsCss}; gap: {gap:0.##}px; width: 100%;"),
            Children = cards,
        };
        gridDiv.Attributes["data-slot"] = "arc-card-to-article-grid";
        gridDiv.Attributes["data-columns"] = narrow ? "1" : "2";

        string rootWidthStyle = Width is { } wVal && double.IsFinite(wVal) && wVal > 0.0
            ? FormattableString.Invariant($"width: {wVal:0.##}px; max-width: 100%; margin-left: auto; margin-right: auto;")
            : FormattableString.Invariant($"width: 100%; max-width: {CardToArticleLayout.GridMaxWidth:0.##}px; margin-left: auto; margin-right: auto;");

        var rootChildren = new NodeList(3) { widthObserver, gridDiv };
        if (mountedItem is not null)
        {
            rootChildren.Add(BuildArticlePortal(mountedItem, tokens, labels, safeRatio));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootWidthStyle,
            Children = rootChildren,
        };
        root.Attributes["data-open"] = _logicalOpenId is not null ? "true" : "false";
        root.Attributes["data-narrow"] = narrow ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-card-to-article",
            "relative flex flex-col text-foreground",
            Class,
            Rest);
    }

    private Node BuildArticlePortal(
        CardToArticleItem item,
        ArcDesignTokens tokens,
        CardToArticleLabels labels,
        double safeRatio)
    {
        Size viewport = _viewportSize;
        Rect sheet = CardToArticleLayout.Sheet(viewport);
        double heroNaturalHeight = sheet.Width / safeRatio;
        double bodyPadX = CardToArticleLayout.BodyPaddingX(viewport.Width);

        ComputeFrameTransforms(
            sheet,
            heroNaturalHeight,
            tokens,
            out string liftTransform,
            out string frameTransform,
            out string frameRadius,
            out string heroTransform,
            out string bodyTransform,
            out double bodyOpacity,
            out string closeTransform,
            out double closeOpacity);

        // 1. Full-viewport frosted backdrop (10px blur + saturate(1.1) + Background α.55).
        var backdropCanvas = new DrawingSurface(ctx => CardToArticleHeroPainter.PaintBackdrop(ctx, _scrimProgress, ArcThemeManager.PeekTokens()))
        {
            Ref = _backdropRef,
            AlwaysRepaint = false,
            Style = "position: fixed; inset: 0; width: 100%; height: 100%; pointer-events: auto;",
            OnContentBoxChanged = (box, _) => HandleViewportResized(box.Size),
            OnClick = _ =>
            {
                if (DismissOnBackdropClick && _phase is ArticlePhase.Open or ArticlePhase.Opening)
                {
                    RequestClose(CardToArticleChangeReason.Backdrop);
                }
            },
        };
        backdropCanvas.Attributes["data-slot"] = "arc-card-to-article-backdrop";
        backdropCanvas.Attributes["aria-hidden"] = "true";

        // 2. Hero picture (same DrawingSurface painter as card, at full sheet width).
        var heroCanvas = new DrawingSurface(ctx => _articleHeroPainter.PaintHero(ctx, item))
        {
            Ref = _heroCanvasRef,
            Measure = ctx =>
            {
                float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
                    ? ctx.AvailableWidth
                    : sheet.Width;
                return new Size(w, (float)(w / safeRatio));
            },
            AlwaysRepaint = false,
            Class = "block w-full select-none",
            Style = FormattableString.Invariant($"width: 100%; height: {heroNaturalHeight:0.##}px;"),
        };
        if (!string.IsNullOrWhiteSpace(item.ImageAlt))
        {
            heroCanvas.Attributes["role"] = "img";
            heroCanvas.Attributes["aria-label"] = item.ImageAlt;
        }

        var heroWrap = new Div
        {
            Ref = _heroWrapRef,
            Class = "relative w-full shrink-0 cursor-grab select-none",
            Style = FormattableString.Invariant(
                $"width: 100%; height: {heroNaturalHeight:0.##}px; transform-origin: 0 0; transform: {heroTransform};"),
            Children = [heroCanvas],
        };
        heroWrap.Attributes["data-slot"] = "arc-card-to-article-hero";

        // 3. Article prose / custom body.
        var bodyContent = BuildArticleBody(item, tokens);
        var bodyWrap = new Div
        {
            Ref = _bodyRef,
            Style = FormattableString.Invariant(
                $"width: 100%; padding: {CardToArticleLayout.BodyPaddingTop:0.##}px {bodyPadX:0.##}px {CardToArticleLayout.BodyPaddingBottom:0.##}px {bodyPadX:0.##}px; transform-origin: 0 0; transform: {bodyTransform}; opacity: {bodyOpacity:0.####};"),
            Children = [bodyContent],
        };
        bodyWrap.Attributes["data-slot"] = "arc-card-to-article-body";

        // 4. Vertical scroller holding hero + body (floating/thin scrollbar, no gutter pushing hero).
        var scroller = new Div
        {
            Ref = _scrollerRef,
            ScrollController = _scrollController,
            Class = "h-full w-full",
            Style = "overflow-y: auto; overflow-x: hidden; scrollbar-width: thin; overscroll-behavior: contain;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col",
                    Children = [heroWrap, bodyWrap],
                },
            ],
        };
        scroller.Attributes["data-slot"] = "arc-card-to-article-scroller";

        // 5. Top 3px linear Accent reading-progress bar (clipped by sheet's rounded corners).
        var progressBar = new Div
        {
            Ref = _progressRef,
            Class = "pointer-events-none absolute left-0 right-0 top-0",
            Style = FormattableString.Invariant(
                $"height: {CardToArticleLayout.ProgressThickness:0.##}px; background: {ArcSpecialParts.CssColor(tokens.Accent)}; transform-origin: 0% 50%; transform: scaleX({_readingProgress:0.#####});"),
        };
        progressBar.Attributes["data-slot"] = "arc-card-to-article-progress";
        progressBar.Attributes["aria-hidden"] = "true";

        // 6. 36px circular frosted close button 14px inside top-right corner (outside scroller).
        var closeCanvas = new DrawingSurface(static ctx => CardToArticleHeroPainter.PaintCloseButton(ctx))
        {
            Width = (float)CardToArticleLayout.CloseDiameter,
            Height = (float)CardToArticleLayout.CloseDiameter,
            AlwaysRepaint = false,
            Class = "pointer-events-none block h-full w-full",
        };
        closeCanvas.Attributes["aria-hidden"] = "true";

        var closeFocusRing = new Div
        {
            Class = "pointer-events-none absolute rounded-full border-2 border-focus-ring opacity-0 group-focus-visible:opacity-100",
            Style = "inset: -4px;",
        };
        closeFocusRing.Attributes["aria-hidden"] = "true";

        var closeBtn = new UIButton
        {
            Ref = _closeBtnRef,
            Class = "group relative block cursor-pointer rounded-full border-0 bg-transparent p-0 outline-none select-none",
            Style = FormattableString.Invariant(
                $"width: {CardToArticleLayout.CloseDiameter:0.##}px; height: {CardToArticleLayout.CloseDiameter:0.##}px;"),
            OnClick = e =>
            {
                e.StopPropagation();
                RequestClose(CardToArticleChangeReason.CloseButton);
            },
            Children = [closeCanvas, closeFocusRing],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = labels.Close;
        closeBtn.Attributes["data-slot"] = "arc-card-to-article-close";

        var closeWrap = new Div
        {
            Ref = _closeWrapRef,
            Style = FormattableString.Invariant(
                $"position: absolute; right: {CardToArticleLayout.CloseInset:0.##}px; top: {CardToArticleLayout.CloseInset:0.##}px; width: {CardToArticleLayout.CloseDiameter:0.##}px; height: {CardToArticleLayout.CloseDiameter:0.##}px; transform-origin: 0 0; transform: {closeTransform}; opacity: {closeOpacity:0.####}; pointer-events: {(closeOpacity > 0.01 ? "auto" : "none")};"),
            Children = [closeBtn],
        };

        // 7. Sheet frame (SurfaceRaised, ShadowFloating, scale-compensated corner radius, overflow hidden).
        var frame = new Div
        {
            Ref = _frameRef,
            TabIndex = -1,
            Style = FormattableString.Invariant(
                $"position: absolute; left: {sheet.X:0.##}px; top: {sheet.Y:0.##}px; width: {sheet.Width:0.##}px; height: {sheet.Height:0.##}px; overflow: hidden; background: {ArcSpecialParts.CssColor(tokens.SurfaceRaised)}; box-shadow: {tokens.ShadowFloating}; border-radius: {frameRadius}; transform-origin: 0 0; transform: {frameTransform}; outline: none;"),
            OnPointerDownCapture = OnFramePointerDown,
            OnPointerMoveCapture = OnFramePointerMove,
            OnPointerUpCapture = OnFramePointerUp,
            OnPointerCancel = OnFramePointerCancel,
            OnWheel = OnFrameWheel,
            Children = [scroller, progressBar, closeWrap],
        };
        frame.Attributes["role"] = "dialog";
        frame.Attributes["aria-modal"] = "true";
        frame.Attributes["aria-label"] = labels.ArticleName(item);
        frame.Attributes["data-slot"] = "arc-card-to-article-sheet";

        // 8. Pull-to-dismiss lift layer (viewport-sized, transform-origin 50% 30%).
        var lift = new Div
        {
            Ref = _liftRef,
            Style = FormattableString.Invariant(
                $"position: fixed; inset: 0; pointer-events: none; transform-origin: {CardToArticlePullGesture.OriginX * 100.0:0.##}% {CardToArticlePullGesture.OriginY * 100.0:0.##}%; transform: {liftTransform};"),
            Children =
            [
                new Div
                {
                    Style = "position: relative; width: 100%; height: 100%; pointer-events: auto;",
                    OnClick = e =>
                    {
                        if (DismissOnBackdropClick
                            && ReferenceEquals(e.Target, e.CurrentTarget)
                            && _phase is ArticlePhase.Open or ArticlePhase.Opening)
                        {
                            RequestClose(CardToArticleChangeReason.Backdrop);
                        }
                    },
                    Children = [frame],
                },
            ],
        };
        lift.Attributes["data-slot"] = "arc-card-to-article-lift";

        // 9. Top-level overlay container trapping Escape, Tab, and keyboard reading scroll keys.
        var overlay = new Div
        {
            Class = "fixed inset-0 z-50 outline-none",
            OnKeyDown = OnOverlayKeyDown,
            Children = [backdropCanvas, lift],
        };
        overlay.Attributes["data-slot"] = "arc-card-to-article-overlay";

        return new UIPortal
        {
            ZOrder = OverlayZOrder.Default,
            Children = [overlay],
        };
    }

    private Node BuildArticleBody(CardToArticleItem item, ArcDesignTokens tokens)
    {
        var blocks = new NodeList(8);

        if (!string.IsNullOrWhiteSpace(item.Author))
        {
            blocks.Add(BuildByline(item, tokens));
        }

        if (item.BodyNode is { } bodyNode)
        {
            blocks.Add(bodyNode);
        }
        else if (item.BodyData is not null && BodyTemplate is { } template && template(item.BodyData) is { } rendered)
        {
            blocks.Add(rendered);
        }
        else if (!string.IsNullOrWhiteSpace(item.Body))
        {
            var prose = CardToArticleLayout.SplitProse(item.Body);
            for (int i = 0; i < prose.Count; i++)
            {
                var block = prose[i];
                if (block.IsQuote)
                {
                    blocks.Add(new Div
                    {
                        Style = FormattableString.Invariant(
                            $"border-left: {CardToArticleLayout.QuoteRuleThickness:0.##}px solid {ArcSpecialParts.CssColor(tokens.Accent)}; padding-left: {CardToArticleLayout.QuotePaddingLeft:0.##}px; margin: {CardToArticleLayout.QuoteMarginY:0.##}px 0;"),
                        Children =
                        [
                            new UIText(block.Text)
                            {
                                Class = "text-foreground",
                                Style = FormattableString.Invariant(
                                    $"font-size: {tokens.TypeXL:0.##}px; line-height: {CardToArticleLayout.QuoteLineHeight:0.##}px;"),
                            },
                        ],
                    });
                }
                else
                {
                    blocks.Add(new UIText(block.Text)
                    {
                        Class = "text-secondary",
                        Style = FormattableString.Invariant(
                            $"font-size: {tokens.TypeBase:0.##}px; line-height: {CardToArticleLayout.ParagraphLineHeight:0.##}px;"),
                    });
                }
            }
        }

        return new Div
        {
            Class = "flex flex-col",
            Style = FormattableString.Invariant($"gap: {CardToArticleLayout.ArticleGap:0.##}px;"),
            Children = blocks,
        };
    }

    private static Node BuildByline(CardToArticleItem item, ArcDesignTokens tokens)
    {
        var rowChildren = new NodeList(3);
        double avatarSize = CardToArticleLayout.AvatarDiameter;

        if (item.Avatar is { } avatarBitmap)
        {
            var avatarCanvas = new DrawingSurface(ctx =>
            {
                var bounds = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
                var src = CardToArticleLayout.CoverSource(new Size(avatarBitmap.Width, avatarBitmap.Height), bounds.Size);
                ctx.DrawingContext.Save();
                ctx.DrawingContext.ClipRoundRect(new RoundRect(bounds, bounds.Width * 0.5f));
                ctx.DrawingContext.DrawImage(avatarBitmap, src, bounds);
                ctx.DrawingContext.Restore();
            })
            {
                Width = (float)avatarSize,
                Height = (float)avatarSize,
                Style = FormattableString.Invariant($"width: {avatarSize:0.##}px; height: {avatarSize:0.##}px; border-radius: 9999px; flex-shrink: 0;"),
            };
            rowChildren.Add(avatarCanvas);
        }
        else
        {
            int seriesIdx = CardToArticleLayout.SeriesIndexFor(item.Author);
            Color circleFill = ArcSpecialParts.SeriesColor(tokens, seriesIdx);
            double initialsFont = Math.Round(avatarSize * 0.4);
            var avatarCircle = new Div
            {
                Class = "flex shrink-0 items-center justify-center rounded-full font-semibold select-none",
                Style = FormattableString.Invariant(
                    $"width: {avatarSize:0.##}px; height: {avatarSize:0.##}px; background: {ArcSpecialParts.CssColor(circleFill)}; color: {ArcSpecialParts.CssColor(tokens.Background)}; font-size: {initialsFont:0.##}px; line-height: 1;"),
                Children = [new UIText(CardToArticleLayout.Initials(item.Author))],
            };
            rowChildren.Add(avatarCircle);
        }

        rowChildren.Add(new UIText(item.Author)
        {
            Class = "font-medium text-foreground",
            Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px; line-height: 1.3;"),
        });

        if (!string.IsNullOrWhiteSpace(item.Published))
        {
            rowChildren.Add(new UIText(item.Published)
            {
                Class = "text-muted",
                Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px; line-height: 1.3;"),
            });
        }

        return new Div
        {
            Class = "flex flex-wrap items-center",
            Style = FormattableString.Invariant($"gap: {CardToArticleLayout.BylineGap:0.##}px;"),
            Children = rowChildren,
        };
    }

    #region State Transitions & Motion Engine (Zero Per-Frame DOM Rebuilds)

    private void SyncControlledOpenProp(IReadOnlyList<CardToArticleItem> items, ArcMotionLevel motion)
    {
        if (!_initialized)
        {
            _initialized = true;
            _lastControlledOpenId = OpenItemId;
            if (!string.IsNullOrEmpty(OpenItemId) && FindItem(items, OpenItemId) is { } initialItem)
            {
                // Opened before the control was shown: appear in place immediately without morphing from an unseen card.
                _logicalOpenId = initialItem.Id;
                _awayCardId = initialItem.Id;
                _phase = ArticlePhase.Open;
                _flightProgress = 1.0;
                _flightTarget = 1.0;
                _flightVelocity = 0.0;
                _scrimProgress = 1.0;
                _scrimTarget = 1.0;
                _scrimElapsed = _scrimDuration = 0.0;
                _bodyReveal = 1.0;
                _bodyTarget = 1.0;
                _bodyTravel = false;
                _closeReveal = 1.0;
                _closeTarget = 1.0;
                _closePop = false;
                _pullDistance = 0.0;
                _pullVelocity = 0.0;
                _pullSettling = false;
                _mountedItemId = initialItem.Id;
                _pendingFocusClose = true;
            }
            return;
        }

        if (!string.Equals(OpenItemId, _lastControlledOpenId, StringComparison.Ordinal))
        {
            string? nextId = OpenItemId;
            _lastControlledOpenId = nextId;
            if (nextId is null)
            {
                CloseCore(CardToArticleChangeReason.Programmatic, notifyEvents: false, bumpState: false);
            }
            else if (FindItem(items, nextId) is not null)
            {
                OpenCore(nextId, CardToArticleChangeReason.Programmatic, instant: false, notifyEvents: false, bumpState: false);
            }
        }
        _ = motion;
    }

    private void OpenCore(string id, CardToArticleChangeReason reason, bool instant, bool notifyEvents = true, bool bumpState = true)
    {
        var item = FindItem(_currentItems, id);
        if (item is null)
        {
            return;
        }

        string? oldId = _logicalOpenId;
        if (string.Equals(oldId, id, StringComparison.Ordinal) && _phase is ArticlePhase.Open or ArticlePhase.Opening)
        {
            return;
        }

        CaptureViewportSize();
        var motion = ResolveMotionLevel(subscribe: false);
        bool full = !instant && motion == ArcMotionLevel.Full;
        bool reduced = !instant && motion == ArcMotionLevel.Reduced;

        // Case 1: Re-opening the exact same card while it is still flying home -> reverse spring preserving velocity!
        if (_phase == ArticlePhase.Closing && string.Equals(_mountedItemId, id, StringComparison.Ordinal))
        {
            _logicalOpenId = id;
            SetAwayCard(id);
            _phase = ArticlePhase.Opening;
            _flightTarget = 1.0;
            _flightSpring = CardToArticleLayout.OpenSpring;
            StartScrimTween(1.0, CardToArticleLayout.BackdropInSeconds, TweenEase.Enter);
            StartBodyTween(1.0, CardToArticleLayout.BodyDelaySeconds, CardToArticleLayout.BodyDurationSeconds, travel: true, TweenEase.Standard);
            StartClosePopSpring(1.0, CardToArticleLayout.CloseDelaySeconds);
            _pendingFocusClose = false;
            _closeBtnRef.Current?.Focus();
            EnsureAnim();
            if (notifyEvents) RaiseOpenChanged(oldId, id, reason, item);
            return;
        }

        // Case 2: Switching directly to a different story while another article is already open -> swap in place.
        if (_phase is ArticlePhase.Open or ArticlePhase.Opening && _mountedItemId is not null)
        {
            _logicalOpenId = id;
            SetAwayCard(id);
            ResetScrollAndPull();
            _phase = ArticlePhase.Open;
            _flightProgress = 1.0;
            _flightTarget = 1.0;
            _flightVelocity = 0.0;
            _scrimProgress = 1.0;
            _scrimTarget = 1.0;
            _bodyReveal = 1.0;
            _bodyTarget = 1.0;
            _bodyTravel = false;
            _closeReveal = 1.0;
            _closeTarget = 1.0;
            _closePop = false;
            _mountedItemId = id;
            if (bumpState) _mountRev.Value = _mountRev.Peek() + 1;
            if (notifyEvents) RaiseOpenChanged(oldId, id, reason, item);
            return;
        }

        // Case 3: Opening from closed state (or replacing a closing flight of another card).
        CaptureSourceRect(id);
        _logicalOpenId = id;
        SetAwayCard(id);
        ResetScrollAndPull();
        _pendingFocusClose = true;

        if (full)
        {
            _phase = ArticlePhase.Opening;
            _flightProgress = 0.0;
            _flightVelocity = 0.0;
            _flightTarget = 1.0;
            _flightSpring = CardToArticleLayout.OpenSpring;

            _scrimProgress = 0.0;
            StartScrimTween(1.0, CardToArticleLayout.BackdropInSeconds, TweenEase.Enter);

            _bodyReveal = 0.0;
            StartBodyTween(1.0, CardToArticleLayout.BodyDelaySeconds, CardToArticleLayout.BodyDurationSeconds, travel: true, TweenEase.Standard);

            _closeReveal = 0.0;
            _closeVelocity = 0.0;
            StartClosePopSpring(1.0, CardToArticleLayout.CloseDelaySeconds);

            _mountedItemId = id;
            if (bumpState) _mountRev.Value = _mountRev.Peek() + 1;
            EnsureAnim();
        }
        else if (reduced)
        {
            _phase = ArticlePhase.Opening;
            _flightProgress = 1.0;
            _flightVelocity = 0.0;
            _flightTarget = 1.0;

            _scrimProgress = 0.0;
            StartScrimTween(1.0, CardToArticleLayout.ReducedBackdropSeconds, TweenEase.EaseOut);

            _bodyReveal = 0.0;
            StartBodyTween(1.0, 0.0, CardToArticleLayout.ReducedBodySeconds, travel: false, TweenEase.Standard);

            _closeReveal = 0.0;
            _closeVelocity = 0.0;
            StartCloseTween(1.0, CardToArticleLayout.ReducedCloseSeconds, TweenEase.Standard);

            _mountedItemId = id;
            if (bumpState) _mountRev.Value = _mountRev.Peek() + 1;
            EnsureAnim();
        }
        else
        {
            // Motion Off or instant open.
            _phase = ArticlePhase.Open;
            _flightProgress = 1.0;
            _flightVelocity = 0.0;
            _flightTarget = 1.0;
            _scrimProgress = 1.0;
            _scrimTarget = 1.0;
            _bodyReveal = 1.0;
            _bodyTarget = 1.0;
            _bodyTravel = false;
            _closeReveal = 1.0;
            _closeTarget = 1.0;
            _closePop = false;
            _mountedItemId = id;
            if (bumpState) _mountRev.Value = _mountRev.Peek() + 1;
        }

        if (notifyEvents)
        {
            RaiseOpenChanged(oldId, id, reason, item);
        }
    }

    private void RequestClose(CardToArticleChangeReason reason) => CloseCore(reason, notifyEvents: true);

    private void CloseCore(CardToArticleChangeReason reason, bool notifyEvents = true, bool bumpState = true)
    {
        if (_logicalOpenId is null && _phase == ArticlePhase.Closed)
        {
            return;
        }

        string? oldId = _logicalOpenId;
        _logicalOpenId = null;
        _pendingFocusClose = false;
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;

        var motion = ResolveMotionLevel(subscribe: false);
        bool full = motion == ArcMotionLevel.Full && _mountedItemId is not null;

        if (!full)
        {
            _pullGesture.Settle();
            _pullDistance = 0.0;
            _pullVelocity = 0.0;
            _pullSettling = false;
            _scrimProgress = 0.0;
            _bodyReveal = 0.0;
            _closeReveal = 0.0;
            _flightProgress = 0.0;
            _flightVelocity = 0.0;
            HandBackAndUnmount(restoreFocus: true, bumpState: bumpState);
            if (notifyEvents && oldId is not null)
            {
                RaiseOpenChanged(oldId, null, reason, null);
            }
            return;
        }

        // Re-measure the card's live box so the sheet lands accurately even if the page scrolled/resized.
        if (_awayCardId is { } awayId)
        {
            CaptureSourceRect(awayId);
        }

        _phase = ArticlePhase.Closing;
        _flightTarget = 0.0;
        _flightSpring = CardToArticleLayout.CloseSpring;

        StartScrimTween(0.0, CardToArticleLayout.BackdropOutSeconds, TweenEase.Enter);
        StartBodyTween(0.0, 0.0, CardToArticleLayout.FadeOutSeconds, travel: false, TweenEase.EaseOut);
        StartCloseTween(0.0, CardToArticleLayout.FadeOutSeconds, TweenEase.EaseOut);

        // Settle any active pull simultaneously on CloseSpring so there is no jump.
        if (_pullDistance > 0.001)
        {
            _pullGesture.Settle();
            _pullSettling = true;
            _pullSpring = CardToArticleLayout.CloseSpring;
        }
        else
        {
            _pullGesture.Reset();
            _pullDistance = 0.0;
            _pullVelocity = 0.0;
            _pullSettling = false;
        }

        EnsureAnim();

        if (notifyEvents && oldId is not null)
        {
            RaiseOpenChanged(oldId, null, reason, null);
        }
    }

    private void ShutDownRemovedStoryInBuild(string removedId)
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;
        _logicalOpenId = null;
        _awayCardId = null;
        _phase = ArticlePhase.Closed;
        _flightProgress = 0.0;
        _flightVelocity = 0.0;
        _scrimProgress = 0.0;
        _bodyReveal = 0.0;
        _closeReveal = 0.0;
        _pullDistance = 0.0;
        _pullVelocity = 0.0;
        _pullSettling = false;
        _pullGesture.Reset();
        _mountedItemId = null;
        RaiseOpenChanged(removedId, null, CardToArticleChangeReason.Programmatic, null);
    }

    private void HandBackAndUnmount(bool restoreFocus, bool bumpState = true)
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;
        _phase = ArticlePhase.Closed;

        string? returnCardId = _awayCardId;
        SetAwayCard(null);
        _mountedItemId = null;
        if (bumpState)
        {
            _mountRev.Value = _mountRev.Peek() + 1;
        }

        if (restoreFocus && returnCardId is not null && _cardRefs.TryGetValue(returnCardId, out var cardRef))
        {
            cardRef.Current?.Focus();
        }
    }

    private void RaiseOpenChanged(string? oldId, string? newId, CardToArticleChangeReason reason, CardToArticleItem? item)
    {
        OnOpenItemChanged?.Invoke(item);
        OpenItemChanged?.Invoke(new CardToArticleOpenChangedEventArgs(oldId, newId, reason));
    }

    private void StartScrimTween(double target, double duration, TweenEase ease)
    {
        _scrimStart = _scrimProgress;
        _scrimTarget = target;
        _scrimElapsed = 0.0;
        _scrimDuration = duration;
        _scrimEase = ease;
    }

    private void StartBodyTween(double target, double delay, double duration, bool travel, TweenEase ease)
    {
        _bodyStart = _bodyReveal;
        _bodyTarget = target;
        _bodyElapsed = 0.0;
        _bodyDelay = delay;
        _bodyDuration = duration;
        _bodyTravel = travel;
        _bodyEase = ease;
    }

    private void StartClosePopSpring(double target, double delay)
    {
        _closeTarget = target;
        _closeElapsed = 0.0;
        _closeDelay = delay;
        _closePop = true;
        _closeUseSpring = true;
    }

    private void StartCloseTween(double target, double duration, TweenEase ease)
    {
        _closeStart = _closeReveal;
        _closeTarget = target;
        _closeElapsed = 0.0;
        _closeDelay = 0.0;
        _closeDuration = duration;
        _closePop = false;
        _closeUseSpring = false;
        _closeEase = ease;
    }

    private void EnsureAnim()
    {
        var motion = ResolveMotionLevel(subscribe: false);
        if (motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            SnapAnimationsToTargets();
            return;
        }

        ApplyImperativeOverlayStyles();
        if (_animTimer is not null)
        {
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted)
            {
                return;
            }

            const double dt = 1.0 / 60.0;
            bool active = false;

            // 1. Shared-element flight spring (OpenSpring 0.52s or CloseSpring 0.44s).
            if (_phase is ArticlePhase.Opening or ArticlePhase.Closing)
            {
                if (ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full)
                {
                    bool flying = StepSpring(ref _flightProgress, ref _flightVelocity, _flightTarget, dt, in _flightSpring, 0.001, 0.005);
                    active |= flying;
                }
                else
                {
                    _flightProgress = _flightTarget;
                    _flightVelocity = 0.0;
                }
            }

            // 2. Scrim backdrop tween.
            active |= StepTween(ref _scrimProgress, _scrimStart, _scrimTarget, ref _scrimElapsed, 0.0, _scrimDuration, _scrimEase, dt);

            // 3. Staggered body reveal tween (135ms delay, 360ms Standard, 16px rise).
            active |= StepTween(ref _bodyReveal, _bodyStart, _bodyTarget, ref _bodyElapsed, _bodyDelay, _bodyDuration, _bodyEase, dt);

            // 4. Close button reveal (delayed 175ms PopSpring 0.30s on open, 120ms ease-out on close).
            if (_closeUseSpring)
            {
                if (_closeElapsed < _closeDelay)
                {
                    _closeElapsed += dt;
                    active = true;
                }
                else
                {
                    bool popping = StepSpring(ref _closeReveal, ref _closeVelocity, _closeTarget, dt, in CardToArticleLayout.PopSpring, 0.001, 0.005);
                    active |= popping;
                }
            }
            else
            {
                active |= StepTween(ref _closeReveal, _closeStart, _closeTarget, ref _closeElapsed, _closeDelay, _closeDuration, _closeEase, dt);
            }

            // 5. Pull-to-dismiss lift settle spring (SnapBackSpring 0.38s or CloseSpring 0.44s).
            if (_pullSettling)
            {
                bool pulling = StepSpring(ref _pullDistance, ref _pullVelocity, 0.0, dt, in _pullSpring, 0.25, 0.5);
                if (!pulling)
                {
                    _pullDistance = 0.0;
                    _pullVelocity = 0.0;
                    _pullSettling = false;
                }
                else
                {
                    active = true;
                }
            }

            // Live re-measure card rect during active flight so moving/scrolling cards stay anchored.
            if (_phase is ArticlePhase.Opening or ArticlePhase.Closing && _awayCardId is { } awayId)
            {
                CaptureSourceRect(awayId);
            }

            if (_phase == ArticlePhase.Opening && !active)
            {
                _phase = ArticlePhase.Open;
                _flightProgress = 1.0;
                _flightVelocity = 0.0;
                _scrimProgress = 1.0;
                _bodyReveal = 1.0;
                _bodyTravel = false;
                _closeReveal = 1.0;
                _closeVelocity = 0.0;
                ApplyImperativeOverlayStyles();
                return;
            }

            if (_phase == ArticlePhase.Closing && !active)
            {
                _flightProgress = 0.0;
                _flightVelocity = 0.0;
                _scrimProgress = 0.0;
                _bodyReveal = 0.0;
                _closeReveal = 0.0;
                _pullDistance = 0.0;
                _pullVelocity = 0.0;
                _pullSettling = false;
                HandBackAndUnmount(restoreFocus: true);
                return;
            }

            ApplyImperativeOverlayStyles();

            if (active)
            {
                ScheduleTick();
            }
        });
    }

    private void SnapAnimationsToTargets()
    {
        _animTimer?.Dispose();
        _animTimer = null;

        _flightProgress = _flightTarget;
        _flightVelocity = 0.0;
        _scrimProgress = _scrimTarget;
        _bodyReveal = _bodyTarget;
        _bodyTravel = false;
        _closeReveal = _closeTarget;
        _closeVelocity = 0.0;
        if (_pullSettling)
        {
            _pullDistance = 0.0;
            _pullVelocity = 0.0;
            _pullSettling = false;
        }

        if (_phase == ArticlePhase.Closing)
        {
            HandBackAndUnmount(restoreFocus: true);
            return;
        }

        if (_phase == ArticlePhase.Opening)
        {
            _phase = ArticlePhase.Open;
        }

        ApplyImperativeOverlayStyles();
    }

    private static bool StepSpring(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        in SpringSpec spec,
        double restDelta,
        double restSpeed)
    {
        double dx = value - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(velocity) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < restDelta && Math.Abs(nextV) < restSpeed)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    private static bool StepTween(
        ref double value,
        double start,
        double target,
        ref double elapsed,
        double delay,
        double duration,
        TweenEase ease,
        double dt)
    {
        if (Math.Abs(value - target) < 1e-4 && elapsed >= delay + duration)
        {
            value = target;
            return false;
        }
        elapsed += dt;
        if (elapsed <= delay)
        {
            value = start;
            return true;
        }
        if (duration <= 0.0)
        {
            value = target;
            return false;
        }
        double raw = Math.Clamp((elapsed - delay) / duration, 0.0, 1.0);
        double curved = ease switch
        {
            TweenEase.Standard => CardToArticleLayout.EaseStandard(raw),
            TweenEase.Enter => CardToArticleLayout.EaseEnter(raw),
            TweenEase.EaseOut => CardToArticleLayout.EaseOut(raw),
            _ => raw,
        };
        value = start + (target - start) * curved;
        if (raw >= 1.0)
        {
            value = target;
            return false;
        }
        return true;
    }

    private void ApplyImperativeOverlayStyles()
    {
        var tokens = ArcThemeManager.PeekTokens();
        double safeRatio = CardToArticleLayout.SafeRatio(AspectRatio);
        Rect sheet = CardToArticleLayout.Sheet(_viewportSize);
        double heroNaturalHeight = sheet.Width / safeRatio;

        ComputeFrameTransforms(
            sheet,
            heroNaturalHeight,
            tokens,
            out string liftTransform,
            out string frameTransform,
            out string frameRadius,
            out string heroTransform,
            out string bodyTransform,
            out double bodyOpacity,
            out string closeTransform,
            out double closeOpacity);

        _liftRef.Current?.SetStyleOverride("transform", liftTransform);

        if (_frameRef.Current is { } frameEl)
        {
            frameEl.SetStyleOverrides(
            [
                new("transform", frameTransform),
                new("border-radius", frameRadius),
            ]);
        }

        _heroWrapRef.Current?.SetStyleOverride("transform", heroTransform);

        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverrides(
            [
                new("transform", bodyTransform),
                new("opacity", bodyOpacity.ToString("0.####", CultureInfo.InvariantCulture)),
            ]);
        }

        if (_closeWrapRef.Current is { } closeEl)
        {
            closeEl.SetStyleOverrides(
            [
                new("transform", closeTransform),
                new("opacity", closeOpacity.ToString("0.####", CultureInfo.InvariantCulture)),
                new("pointer-events", closeOpacity > 0.01 ? "auto" : "none"),
            ]);
        }

        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ApplyLiftStyle()
    {
        var (dy, scale) = CardToArticlePullGesture.Lift(_pullDistance);
        string liftTransform = Math.Abs(dy) < 1e-4 && Math.Abs(scale - 1.0) < 1e-5
            ? "none"
            : FormattableString.Invariant($"translateY({dy:0.###}px) scale({scale:0.#####})");
        _liftRef.Current?.SetStyleOverride("transform", liftTransform);
    }

    private void ComputeFrameTransforms(
        Rect sheet,
        double heroNaturalHeight,
        ArcDesignTokens tokens,
        out string liftTransform,
        out string frameTransform,
        out string frameRadius,
        out string heroTransform,
        out string bodyTransform,
        out double bodyOpacity,
        out string closeTransform,
        out double closeOpacity)
    {
        var (liftDy, liftScale) = CardToArticlePullGesture.Lift(_pullDistance);
        liftTransform = Math.Abs(liftDy) < 1e-4 && Math.Abs(liftScale - 1.0) < 1e-5
            ? "none"
            : FormattableString.Invariant($"translateY({liftDy:0.###}px) scale({liftScale:0.#####})");

        double p = Math.Clamp(_flightProgress, 0.0, 1.0);
        double sx = 1.0;
        double sy = 1.0;
        double tx = 0.0;
        double ty = 0.0;
        bool flying = _hasSourceRect && p < 0.9999 && sheet.Width > 1f && sheet.Height > 1f;

        if (flying)
        {
            Rect flight = CardToArticleLayout.LerpRect(_sourceRect, sheet, p);
            sx = Math.Max(flight.Width / sheet.Width, 1e-4);
            sy = Math.Max(flight.Height / sheet.Height, 1e-4);
            tx = flight.X - sheet.X;
            ty = flight.Y - sheet.Y;
            frameTransform = FormattableString.Invariant($"translate({tx:0.###}px, {ty:0.###}px) scale({sx:0.#####}, {sy:0.#####})");

            double radius = tokens.RadiusPanel + (tokens.RadiusSurface - tokens.RadiusPanel) * p;
            var (rx, ry) = CardToArticleLayout.CompensateRadius(radius, sx, sy);
            frameRadius = FormattableString.Invariant($"{rx:0.###}px / {ry:0.###}px");

            // Hero scales uniformly at sx in both axes: local scaleY = sx / sy cancels sheet's non-uniform sy.
            double heroScaleY = sx / sy;
            heroTransform = FormattableString.Invariant($"scale(1, {heroScaleY:0.#####})");
        }
        else
        {
            frameTransform = "none";
            frameRadius = FormattableString.Invariant($"{tokens.RadiusSurface:0.##}px");
            heroTransform = "none";
        }

        // Body counter-scale: keeps 1:1 typography size and rides on the hero's visual bottom edge + 16px rise travel.
        double clampedBody = Math.Clamp(_bodyReveal, 0.0, 1.0);
        bodyOpacity = clampedBody;
        double bodyTravel = _bodyTravel ? CardToArticleLayout.BodyTravelPixels * (1.0 - clampedBody) : 0.0;
        if (flying)
        {
            double heroBottomLocal = heroNaturalHeight * (sx / sy);
            double shiftLocal = (heroBottomLocal - heroNaturalHeight) + bodyTravel / sy;
            bodyTransform = FormattableString.Invariant(
                $"translate(0px, {shiftLocal:0.###}px) scale({1.0 / sx:0.#####}, {1.0 / sy:0.#####})");
        }
        else if (Math.Abs(bodyTravel) > 0.01)
        {
            bodyTransform = FormattableString.Invariant($"translateY({bodyTravel:0.###}px)");
        }
        else
        {
            bodyTransform = "none";
        }

        // Close button counter-scale + pop from 0.8 -> 1.0, pinned 14px inside the visible top-right corner.
        double clampedClose = Math.Clamp(_closeReveal, 0.0, 1.0);
        closeOpacity = clampedClose;
        double closeScale = _closePop
            ? CardToArticleLayout.ClosePopInitialScale + (1.0 - CardToArticleLayout.ClosePopInitialScale) * _closeReveal
            : 1.0;

        if (flying)
        {
            double diameter = CardToArticleLayout.CloseDiameter;
            double inset = CardToArticleLayout.CloseInset;
            double c = diameter * 0.5;
            double naturalX = sheet.Width - inset - diameter;
            double naturalY = inset;
            double desiredX = sheet.Width - (inset + diameter) / sx;
            double desiredY = inset / sy;
            double dx = desiredX - naturalX;
            double dy = desiredY - naturalY;

            closeTransform = FormattableString.Invariant(
                $"translate({dx:0.###}px, {dy:0.###}px) scale({1.0 / sx:0.#####}, {1.0 / sy:0.#####}) translate({c:0.##}px, {c:0.##}px) scale({closeScale:0.#####}) translate({-c:0.##}px, {-c:0.##}px)");
        }
        else if (Math.Abs(closeScale - 1.0) > 1e-4)
        {
            double c = CardToArticleLayout.CloseDiameter * 0.5;
            closeTransform = FormattableString.Invariant(
                $"translate({c:0.##}px, {c:0.##}px) scale({closeScale:0.#####}) translate({-c:0.##}px, {-c:0.##}px)");
        }
        else
        {
            closeTransform = "none";
        }
    }

    #endregion

    #region Card Interactions, Scrolling, Pull-to-Dismiss & Keyboard

    private void OnCardPointerEnter(string id, PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch || string.Equals(_awayCardId, id, StringComparison.Ordinal))
        {
            return;
        }
        _hoveredCardId = id;
        ApplyCardMicroInteraction(id);
    }

    private void OnCardPointerLeave(string id)
    {
        bool changed = false;
        if (string.Equals(_hoveredCardId, id, StringComparison.Ordinal))
        {
            _hoveredCardId = null;
            changed = true;
        }
        if (string.Equals(_pressedCardId, id, StringComparison.Ordinal))
        {
            _pressedCardId = null;
            changed = true;
        }
        if (changed)
        {
            ApplyCardMicroInteraction(id);
        }
    }

    private void OnCardPointerDown(string id, PointerEvent e)
    {
        _lastCardActivationKeyboard = false;
        if (string.Equals(_awayCardId, id, StringComparison.Ordinal))
        {
            return;
        }
        if (e.PointerType != PointerType.Touch && e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }
        _pressedCardId = id;
        ApplyCardMicroInteraction(id);
    }

    private void OnCardPointerUp(string id, PointerEvent e)
    {
        if (string.Equals(_pressedCardId, id, StringComparison.Ordinal))
        {
            _pressedCardId = null;
            ApplyCardMicroInteraction(id);
        }
        _ = e;
    }

    private void OnCardKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal)
            || string.Equals(e.Key, " ", StringComparison.Ordinal)
            || e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            _lastCardActivationKeyboard = true;
        }
    }

    private void OnCardClicked(CardToArticleItem item, PointerEvent e)
    {
        bool keyboard = _lastCardActivationKeyboard || e.IsSynthetic;
        _lastCardActivationKeyboard = false;
        _pressedCardId = null;
        _hoveredCardId = null;
        ApplyCardMicroInteraction(item.Id);
        OpenCore(item.Id, keyboard ? CardToArticleChangeReason.Keyboard : CardToArticleChangeReason.Click, instant: false);
    }

    private void ApplyCardMicroInteraction(string id)
    {
        bool isAway = string.Equals(_awayCardId, id, StringComparison.Ordinal);
        bool full = ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Full;
        var tokens = ArcThemeManager.PeekTokens();

        if (_cardRefs.TryGetValue(id, out var cardRef) && cardRef.Current is { } cardEl)
        {
            string scale = !full || isAway
                ? "scale(1)"
                : string.Equals(_pressedCardId, id, StringComparison.Ordinal)
                    ? FormattableString.Invariant($"scale({CardToArticleLayout.CardPressScale:0.###})")
                    : string.Equals(_hoveredCardId, id, StringComparison.Ordinal)
                        ? FormattableString.Invariant($"scale({CardToArticleLayout.CardHoverScale:0.###})")
                        : "scale(1)";
            cardEl.SetStyleOverride("transform", scale);
        }

        if (_cardSurfaceRefs.TryGetValue(id, out var surfaceRef) && surfaceRef.Current is { } surfEl)
        {
            string shadow = !isAway && string.Equals(_hoveredCardId, id, StringComparison.Ordinal)
                ? tokens.ShadowRaised
                : "none";
            surfEl.SetStyleOverride("box-shadow", shadow);
        }
    }

    private void SetAwayCard(string? id)
    {
        string? prev = _awayCardId;
        if (string.Equals(prev, id, StringComparison.Ordinal))
        {
            return;
        }
        _awayCardId = id;

        if (prev is not null)
        {
            if (_cardSurfaceRefs.TryGetValue(prev, out var prevSurf) && prevSurf.Current is { } ps)
            {
                ps.SetStyleOverride("opacity", "1");
            }
            ApplyCardMicroInteraction(prev);
        }

        if (id is not null)
        {
            if (string.Equals(_hoveredCardId, id, StringComparison.Ordinal)) _hoveredCardId = null;
            if (string.Equals(_pressedCardId, id, StringComparison.Ordinal)) _pressedCardId = null;

            if (_cardSurfaceRefs.TryGetValue(id, out var nextSurf) && nextSurf.Current is { } ns)
            {
                ns.SetStyleOverride("opacity", "0");
            }
            ApplyCardMicroInteraction(id);
        }
    }

    private bool IsAtTop => _scrollController.OffsetY <= 0.5;

    private void OnArticleScrolled(ScrollEvent e)
    {
        UpdateReadingProgress();
        _ = e;
    }

    private void UpdateReadingProgress()
    {
        double max = Math.Max(0.0, _scrollController.ContentSize.Height - _scrollController.ViewportSize.Height);
        _readingProgress = max > 0.5 ? Math.Clamp(_scrollController.OffsetY / max, 0.0, 1.0) : 0.0;
        _progressRef.Current?.SetStyleOverride("transform", FormattableString.Invariant($"scaleX({_readingProgress:0.#####})"));
    }

    private void ResetScrollAndPull()
    {
        _pullGesture.Reset();
        _pullDistance = 0.0;
        _pullVelocity = 0.0;
        _pullSettling = false;
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;
        _activePointerId = -1;
        _scrollController.JumpTo(0.0, 0.0);
        _readingProgress = 0.0;
        _progressRef.Current?.SetStyleOverride("transform", "scaleX(0)");
        ApplyLiftStyle();
    }

    private bool IsPointOnVisibleHero(Point pt, Element? target)
    {
        if (_closeBtnRef.Current is { } closeEl && target is not null && closeEl.IsInclusiveAncestorOf(target))
        {
            return false;
        }
        if (_heroWrapRef.Current is not { } heroEl || _scrollerRef.Current is not { } scrollerEl)
        {
            return false;
        }
        var heroRect = heroEl.GetBoundingClientRect();
        var scrollerRect = scrollerEl.GetBoundingClientRect();
        return Contains(heroRect, pt) && Contains(scrollerRect, pt);
    }

    private void OnFramePointerDown(PointerEvent e)
    {
        if (_activePointerId >= 0 || _phase is ArticlePhase.Closed or ArticlePhase.Closing)
        {
            return;
        }

        TimeSpan now = ResolveEventTime(e);
        if (e.PointerType == PointerType.Touch)
        {
            if (_closeBtnRef.Current is { } closeEl && e.Target is not null && closeEl.IsInclusiveAncestorOf(e.Target))
            {
                return;
            }
            _activePointerId = e.PointerId;
            _pullGesture.PressTouch(e.Position.Y, IsAtTop, now);
            return;
        }

        if (e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }
        if (!IsPointOnVisibleHero(e.Position, e.Target))
        {
            return;
        }

        _activePointerId = e.PointerId;
        _pullSettling = false;
        _pullVelocity = 0.0;
        _pullGesture.PressMouse(e.Position.Y, now, _pullDistance);
        _frameRef.Current?.SetPointerCapture(e.PointerId);
        _heroWrapRef.Current?.SetStyleOverride("cursor", "grabbing");
        e.PreventDefault();
    }

    private void OnFramePointerMove(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        var result = _pullGesture.Move(e.Position.Y, IsAtTop, ResolveEventTime(e));
        if (result != CardToArticlePullResult.Follow)
        {
            return;
        }
        if (e.PointerType == PointerType.Touch)
        {
            _frameRef.Current?.SetPointerCapture(e.PointerId);
        }
        _pullDistance = _pullGesture.Distance;
        _pullVelocity = 0.0;
        _pullSettling = false;
        ApplyLiftStyle();
        e.PreventDefault();
    }

    private void OnFramePointerUp(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _frameRef.Current?.ReleasePointerCapture(e.PointerId);
        _heroWrapRef.Current?.SetStyleOverride("cursor", "grab");
        var result = _pullGesture.Release(ResolveEventTime(e));
        FinishPull(result, CardToArticleChangeReason.Drag);
        if (result != CardToArticlePullResult.None)
        {
            e.PreventDefault();
        }
    }

    private void OnFramePointerCancel(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _frameRef.Current?.ReleasePointerCapture(e.PointerId);
        _heroWrapRef.Current?.SetStyleOverride("cursor", "grab");
        FinishPull(_pullGesture.Cancel(), CardToArticleChangeReason.Drag);
    }

    private void OnFrameWheel(WheelEvent e)
    {
        if (_phase is ArticlePhase.Closed or ArticlePhase.Closing)
        {
            return;
        }
        // DOM wheel convention: DeltaY < 0 scrolls UP (pulls down at top).
        double upPixels = -e.DeltaY;
        TimeSpan now = ResolveEventTime(e);
        var result = _pullGesture.Wheel(upPixels, IsAtTop, now);
        if (result == CardToArticlePullResult.None)
        {
            return;
        }
        e.PreventDefault();
        if (result == CardToArticlePullResult.Follow && !_pullGesture.IsPulling)
        {
            return;
        }
        if (result == CardToArticlePullResult.Follow)
        {
            _pullDistance = _pullGesture.Distance;
            _pullVelocity = 0.0;
            _pullSettling = false;
            ApplyLiftStyle();
            ScheduleWheelIdle();
            return;
        }
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = null;
        FinishPull(result, CardToArticleChangeReason.Wheel);
    }

    private void ScheduleWheelIdle()
    {
        _wheelIdleTimer?.Dispose();
        _wheelIdleTimer = Root?.Clock?.Schedule(CardToArticlePullGesture.WheelIdle + TimeSpan.FromMilliseconds(2), () =>
        {
            _wheelIdleTimer = null;
            if (!IsMounted)
            {
                return;
            }
            if (_pullGesture.WheelIdleElapsed(Now() + TimeSpan.FromMilliseconds(1)))
            {
                FinishPull(CardToArticlePullResult.SnapBack, CardToArticleChangeReason.Wheel);
            }
        });
    }

    private void FinishPull(CardToArticlePullResult result, CardToArticleChangeReason reason)
    {
        switch (result)
        {
            case CardToArticlePullResult.Dismiss:
                RequestClose(reason);
                break;
            case CardToArticlePullResult.SnapBack:
                _pullGesture.Settle();
                if (ResolveMotionLevel(subscribe: false) == ArcMotionLevel.Off)
                {
                    _pullDistance = 0.0;
                    _pullVelocity = 0.0;
                    _pullSettling = false;
                    ApplyLiftStyle();
                }
                else
                {
                    _pullSettling = true;
                    _pullSpring = CardToArticleLayout.SnapBackSpring;
                    EnsureAnim();
                }
                break;
        }
    }

    private void OnOverlayKeyDown(KeyEvent e)
    {
        if (_phase is ArticlePhase.Closed)
        {
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.Escape)
        {
            e.PreventDefault();
            RequestClose(CardToArticleChangeReason.Escape);
            return;
        }

        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.Tab)
        {
            // Focus stays trapped on the article's close button.
            e.PreventDefault();
            _closeBtnRef.Current?.Focus();
            return;
        }

        if (e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        double viewportH = _scrollController.ViewportSize.Height;
        double contentH = _scrollController.ContentSize.Height;
        double max = Math.Max(0.0, contentH - viewportH);
        double page = Math.Max(40.0, viewportH * 0.9);

        double? delta = e.Key switch
        {
            "ArrowDown" => 40.0,
            "ArrowUp" => -40.0,
            "PageDown" => page,
            "PageUp" => -page,
            "End" => double.PositiveInfinity,
            "Home" => double.NegativeInfinity,
            _ => e.PhysicalKey switch
            {
                PhysicalKey.ArrowDown => 40.0,
                PhysicalKey.ArrowUp => -40.0,
                PhysicalKey.PageDown => page,
                PhysicalKey.PageUp => -page,
                PhysicalKey.End => double.PositiveInfinity,
                PhysicalKey.Home => double.NegativeInfinity,
                _ => null,
            },
        };

        if (delta is not { } d)
        {
            return;
        }

        double nextY = Math.Clamp(
            double.IsInfinity(d) ? (d > 0 ? max : 0.0) : _scrollController.OffsetY + d,
            0.0,
            max);
        _scrollController.JumpTo(_scrollController.OffsetX, nextY);
        UpdateReadingProgress();
        e.PreventDefault();
    }

    #endregion

    #region Layout Measurement & Utilities

    private void HandleGridWidthChanged(float width)
    {
        if (width <= 0.5f || (Width is { } wVal && double.IsFinite(wVal) && wVal > 0.0))
        {
            return;
        }
        bool narrow = CardToArticleLayout.Columns(width, ColumnBreakpoint) == 1;
        if (narrow != _isNarrow.Peek())
        {
            _isNarrow.Value = narrow;
        }
    }

    private void HandleViewportResized(Size size)
    {
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        if (MathF.Abs(size.Width - _viewportSize.Width) < 0.5f && MathF.Abs(size.Height - _viewportSize.Height) < 0.5f)
        {
            return;
        }

        _viewportSize = size;
        Rect sheet = CardToArticleLayout.Sheet(size);
        double safeRatio = CardToArticleLayout.SafeRatio(AspectRatio);
        double heroH = sheet.Width / safeRatio;
        double padX = CardToArticleLayout.BodyPaddingX(size.Width);

        if (_frameRef.Current is { } frameEl)
        {
            frameEl.SetStyleOverrides(
            [
                new("left", FormattableString.Invariant($"{sheet.X:0.##}px")),
                new("top", FormattableString.Invariant($"{sheet.Y:0.##}px")),
                new("width", FormattableString.Invariant($"{sheet.Width:0.##}px")),
                new("height", FormattableString.Invariant($"{sheet.Height:0.##}px")),
            ]);
        }
        _heroWrapRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{heroH:0.##}px"));
        _heroCanvasRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{heroH:0.##}px"));
        _bodyRef.Current?.SetStyleOverride(
            "padding",
            FormattableString.Invariant(
                $"{CardToArticleLayout.BodyPaddingTop:0.##}px {padX:0.##}px {CardToArticleLayout.BodyPaddingBottom:0.##}px {padX:0.##}px"));
        ApplyImperativeOverlayStyles();
    }

    private void CaptureViewportSize()
    {
        if (_backdropRef.Current is { } backdrop)
        {
            var r = backdrop.GetBoundingClientRect();
            if (r.Width > 1f && r.Height > 1f)
            {
                _viewportSize = r.Size;
                return;
            }
        }
        if (Root?.RootElement is { } rootEl)
        {
            var r = rootEl.GetBoundingClientRect();
            if (r.Width > 1f && r.Height > 1f)
            {
                _viewportSize = r.Size;
            }
        }
    }

    private void CaptureSourceRect(string id)
    {
        if (_cardRefs.TryGetValue(id, out var cardRef) && cardRef.Current is { } cardEl)
        {
            var r = cardEl.GetBoundingClientRect();
            if (r.Width > 1f && r.Height > 1f)
            {
                _sourceRect = r;
                _hasSourceRect = true;
                return;
            }
        }
        _hasSourceRect = false;
    }

    private ArcMotionLevel ResolveMotionLevel(bool subscribe)
    {
        if (MotionLevel.HasValue)
        {
            return MotionLevel.Value;
        }
        if (ReducedMotion == true)
        {
            return ArcMotionLevel.Reduced;
        }
        return subscribe ? ArcThemeManager.MotionLevel : ArcThemeManager.Peek().MotionLevel;
    }

    private TimeSpan Now() => Root?.Clock?.Now ?? TimeSpan.Zero;

    private TimeSpan ResolveEventTime(Event e) => e.Timestamp > TimeSpan.Zero ? e.Timestamp : Now();

    private static CardToArticleItem? FindItem(IReadOnlyList<CardToArticleItem> items, string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, id, StringComparison.Ordinal))
            {
                return items[i];
            }
        }
        return null;
    }

    private static Ref<Element> GetOrCreateRef(Dictionary<string, Ref<Element>> map, string id)
    {
        if (!map.TryGetValue(id, out var r))
        {
            r = new Ref<Element>();
            map[id] = r;
        }
        return r;
    }

    private CardToArticleHeroPainter GetOrCreatePainter(string id)
    {
        if (!_cardPainters.TryGetValue(id, out var painter))
        {
            painter = new CardToArticleHeroPainter();
            _cardPainters[id] = painter;
        }
        return painter;
    }

    private static bool Contains(Rect rect, Point p)
        => p.X >= rect.Left && p.X <= rect.Right && p.Y >= rect.Top && p.Y <= rect.Bottom;

    #endregion
}
