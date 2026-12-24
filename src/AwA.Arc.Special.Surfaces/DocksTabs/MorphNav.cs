using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One destination link inside a <see cref="MorphNavItem"/> panel, or a panel footer link.</summary>
public sealed class MorphNavLink
{
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Href { get; set; }

    public override string ToString() => Label;
}

/// <summary>
/// Featured story card displayed alongside links in a <see cref="MorphNavItem"/> panel: a 16:10 picture,
/// a title, and a description line under it.
/// </summary>
public sealed class MorphNavStory
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Href { get; set; }
    public Color? AccentColor { get; set; }

    /// <summary>Optional bitmap cropped to 16:10 (<c>UniformToFill</c>) at the top of the card.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>Optional procedural <c>PhotosDemoArt</c> landscape scene index (0..11) when <see cref="Image"/> is null.</summary>
    public int? SceneIndex { get; set; }

    public override string ToString() => Title;
}

/// <summary>
/// Top-level destination of <see cref="MorphNav"/>. With <see cref="Links"/>, <see cref="Feature"/>, or
/// <see cref="FeatureNode"/> it opens a panel; without them it is a plain link raising <see cref="MorphNav.OnNavigate"/>.
/// </summary>
public sealed class MorphNavItem
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Href { get; set; }
    public IReadOnlyList<MorphNavLink> Links { get; set; } = Array.Empty<MorphNavLink>();

    /// <summary>Link columns in the panel: 1 or 2. 0 (default) uses 2 columns for more than 3 links and 1 otherwise.</summary>
    public int Columns { get; set; }

    public MorphNavStory? Feature { get; set; }

    /// <summary>Optional custom feature node beside the links (used when <see cref="Feature"/> is null).</summary>
    public Node? FeatureNode { get; set; }

    /// <summary>Optional secondary footer text under the links behind a hairline.</summary>
    public string? FooterText { get; set; }

    /// <summary>Optional footer link with right arrow under the links behind a hairline.</summary>
    public MorphNavLink? FooterLink { get; set; }

    /// <summary>Optional custom footer node under the links behind a hairline.</summary>
    public Node? FooterNode { get; set; }

    public bool HasPanel => Links.Count > 0 || Feature is not null || FeatureNode is not null;

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Value;
}

/// <summary>Searchable entry surfaced inside the <see cref="MorphNav"/> inline search face.</summary>
public sealed class MorphNavSearchEntry
{
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public string? Group { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Href { get; set; }
    public string? Keywords { get; set; }

    public override string ToString() => Label;
}

/// <summary>Navigation payload raised when a <see cref="MorphNav"/> destination is chosen.</summary>
public sealed record MorphNavNavigateEvent(string Label, string? Href, string? Section)
{
    /// <summary>
    /// The chosen object (<see cref="MorphNavItem"/>, <see cref="MorphNavLink"/>, <see cref="MorphNavStory"/>,
    /// or <see cref="MorphNavSearchEntry"/>), or null for the brand.
    /// </summary>
    public object? Destination { get; init; }
}

/// <summary>
/// Single-surface morphing site navigation bar matching official Arc <c>MorphNav</c> 1:1:
/// a centered pill bar (56 px, or 46 px in <see cref="IsCompact"/> mode with the brand name smoothly folding away)
/// featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close),
/// a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional
/// slide + blur crossfades, responsive folding into a grouped menu below <see cref="CollapseBelow"/> (720 px),
/// and an inline 4-tier ranked search view inside the same surface.
/// All continuous motion runs via <see cref="DrawingSurface"/> + <see cref="Element.SetStyleOverride"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class MorphNav : Component
{
    internal const string MenuFaceKey = "__menu__";
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly IReadOnlyList<MorphNavItem> s_defaultItems =
    [
        new MorphNavItem
        {
            Value = "product",
            Label = "Product",
            Links =
            [
                new MorphNavLink { Label = "Design Tokens", Description = "OKLCH palettes, elevation & motion curves", Icon = ArcIcons.Palette, Href = "/tokens" },
                new MorphNavLink { Label = "Components", Description = "Accessible primitives and special controls", Icon = ArcIcons.LayoutGrid, Href = "/components" },
                new MorphNavLink { Label = "Motion Engine", Description = "Closed-form physical springs and gestures", Icon = ArcIcons.Sparkles, Href = "/motion" },
                new MorphNavLink { Label = "Architecture", Description = "AOT-ready rendering and zero-alloc paths", Icon = ArcIcons.Layers, Href = "/architecture" },
            ],
            Feature = new MorphNavStory
            {
                Title = "Arc Special v2",
                Description = "Fluid metaballs, glass optics, and interactive galleries built natively.",
                Href = "/release-notes",
                SceneIndex = 1,
            },
            FooterLink = new MorphNavLink { Label = "Explore all 50+ Arc controls and live sandboxes", Href = "/components" },
        },
        new MorphNavItem
        {
            Value = "resources",
            Label = "Resources",
            Links =
            [
                new MorphNavLink { Label = "Guides", Description = "Step-by-step theming and layout tutorials", Icon = ArcIcons.BookOpen, Href = "/guides" },
                new MorphNavLink { Label = "Templates", Description = "Starter workspaces and dashboard shells", Icon = ArcIcons.FileCode, Href = "/templates" },
                new MorphNavLink { Label = "Changelog", Description = "Weekly improvements and release highlights", Icon = ArcIcons.Clock, Href = "/changelog" },
            ],
            Feature = new MorphNavStory
            {
                Title = "A beginner's field kit",
                Description = "Guide · 9 min read",
                Href = "/guides/field-kit",
                SceneIndex = 2,
            },
        },
        new MorphNavItem
        {
            Value = "pricing",
            Label = "Pricing",
            Href = "/pricing",
        },
    ];

    private static readonly IReadOnlyList<MorphNavSearchEntry> s_defaultSearch =
    [
        new MorphNavSearchEntry { Label = "GlassCard", Description = "Frosted glass panel with specular edge sheen", Group = "Glass", Icon = ArcIcons.Layers, Href = "/glass-card", Keywords = "frosted tilt sheen" },
        new MorphNavSearchEntry { Label = "GooeyMenu", Description = "Metaball liquid action bubbles", Group = "Docks", Icon = ArcIcons.Sparkles, Href = "/gooey-menu", Keywords = "liquid fab menu" },
        new MorphNavSearchEntry { Label = "CoverFlow", Description = "Perspective album carousel with reflections", Group = "Galleries", Icon = ArcIcons.Image, Href = "/cover-flow", Keywords = "carousel 3d covers" },
        new MorphNavSearchEntry { Label = "Theme Tokens", Description = "Configure light/dark OKLCH accent seeds", Group = "Docs", Icon = ArcIcons.Palette, Href = "/tokens", Keywords = "colors dark light" },
    ];

    // Discrete state (mutated ONLY on user interaction / layout breakpoint, NEVER inside animation frames)
    private readonly State<string?> _openKey = new((string?)null);
    private readonly State<string?> _current = new((string?)null);
    private readonly State<bool> _searchOpen = new(false);
    private readonly State<string> _query = new("");
    private readonly State<bool> _collapsed = new(false);
    private readonly State<bool> _tiny = new(false);

    // Ranked search results & active row index (updated without full rebuild when navigating rows)
    private readonly List<MorphNavSearchEntry> _rankedResults = new();
    private int _activeResultIndex = -1;

    // Pure-math motion engine & timers
    private readonly MorphNavAnimator _anim = new();
    private IDisposable? _animTimer;
    private IDisposable? _openIntentTimer;
    private IDisposable? _closeIntentTimer;
    private TimeSpan? _lastAnimClock;
    private string? _pendingOpenKey;
    private string? _hoveredKey;
    private string? _focusedKey;
    private bool _pointerInsideSurface;
    private bool _hasMounted;
    private bool _unmounted;
    private bool _lastCompact;
    private bool _lastCollapsed;
    private bool _lastSearchOpen;
    private double _lastBarWidth;
    private double _lastBarHeight;
    private double _measuredContainerWidth = double.PositiveInfinity;
    private double _naturalBrandNameWidth;
    private bool _pendingFocusSearch;
    private bool _pendingFocusFirstInPanel;
    private bool _pendingFocusReturnTrigger;
    private string? _returnFocusTriggerKey;
    private bool _pendingFocusSearchBtn;
    private UIRoot? _subscribedRoot;

    // Persistent element refs for zero-DOM-rebuild imperative animation & measurement
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _surfacePaintRef = new();
    private readonly Ref<Element> _clipRef = new();
    private readonly Ref<Element> _barLayerRef = new();
    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _brandBtnRef = new();
    private readonly Ref<Element> _brandMarkRef = new();
    private readonly Ref<Element> _brandNameWrapRef = new();
    private readonly Ref<Element> _brandNameTextRef = new();
    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _highlightPaintRef = new();
    private readonly Ref<Element> _menuTriggerRef = new();
    private readonly Ref<Element> _menuChevronRef = new();
    private readonly Ref<Element> _searchBtnRef = new();
    private readonly Ref<Element> _actionBtnRef = new();
    private readonly Ref<Element> _searchBarLayerRef = new();
    private readonly Ref<Element> _searchBarRef = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _closeSearchBtnRef = new();
    private readonly Ref<Element> _searchFaceRef = new();
    private readonly Ref<Element> _menuFaceRef = new();

    private readonly List<Ref<Element>> _triggerRefs = new();
    private readonly List<Ref<Element>> _chevronRefs = new();
    private readonly Dictionary<string, Ref<Element>> _panelFaceRefs = new(StringComparer.Ordinal);
    private readonly List<Ref<Element>> _resultRowRefs = new();
    private readonly List<Ref<Element>> _resultEnterRefs = new();

    // Public properties (all existing properties preserved 100% backwards-compatibly)
    public IReadOnlyList<MorphNavItem>? Items { get; set; }
    public IReadOnlyList<MorphNavSearchEntry>? SearchEntries { get; set; }
    public string? BrandName { get; set; } = "Arc Studio";
    public Node? BrandMark { get; set; }
    public string? BrandHref { get; set; } = "/";
    public string? ActionLabel { get; set; } = "Get started";
    public SvgDocument? ActionIcon { get; set; }
    public string? Current { get; set; }
    public bool IsCompact { get; set; }
    public double CollapseBelow { get; set; } = MorphNavTokens.DefaultCollapseBelow;
    public double? ViewportWidth { get; set; }
    public string Label { get; set; } = "Primary navigation";
    public string SearchPlaceholder { get; set; } = "Search components, tokens, guides...";
    public string SearchLabel { get; set; } = "Search";
    public string CloseSearchLabel { get; set; } = "Close search";
    public string SearchResultsLabel { get; set; } = "Search results";
    public string MenuLabel { get; set; } = "Menu";
    public string SuggestedLabel { get; set; } = "Suggested";
    public string SingleResultLabel { get; set; } = "1 result";
    public string ResultsFormat { get; set; } = "{0} results";
    public string NoResultsFormat { get; set; } = "No results for \u201c{0}\u201d";
    public bool ReduceTransparency { get; set; }
    public bool CloseOnOutsideClick { get; set; } = true;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<MorphNavNavigateEvent>? OnNavigate { get; set; }
    public Action? OnActionInvoked { get; set; }
    public Action<MorphNav>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Public read-only runtime state (mirrors official DirectProperties)
    public string? OpenValue
    {
        get
        {
            string? key = _openKey.Peek();
            return key is null || string.Equals(key, MenuFaceKey, StringComparison.Ordinal) ? null : key;
        }
    }

    public bool IsSearchOpen => _searchOpen.Peek();
    public bool IsCollapsed => ViewportWidth is { } vw ? vw < CollapseBelow : _collapsed.Peek();

    // Internal test/diagnostics accessors
    internal Size CurrentSurfaceSize => new((float)_anim.SurfaceWidth, (float)_anim.SurfaceHeight);
    internal double CurrentSurfaceRadius => _anim.SurfaceRadius;
    internal double CurrentShadowElevation => _anim.ShadowElevation;
    internal double CurrentCompactProgress => _anim.CompactProgress;
    internal double CurrentBrandRevealAmount => _anim.BrandRevealAmount;
    internal Rect CurrentHighlightRect => new((float)_anim.HighlightX, (float)_anim.HighlightY, (float)_anim.HighlightW, (float)_anim.HighlightH);
    internal double CurrentHighlightOpacity => _anim.HighlightOpacity;
    internal bool IsOpenPending => _openIntentTimer is not null;
    internal bool IsClosePending => _closeIntentTimer is not null;
    internal IReadOnlyList<MorphNavSearchEntry> Results => _rankedResults;
    internal int ActiveResultIndex => _activeResultIndex;
    internal string? OpenKeyInternal => _openKey.Peek();

    internal (double Opacity, double OffsetX, double OffsetY, double Blur) FaceSnapshot(string key)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            var m = _anim.MenuFaceLayer;
            return (m.Opacity, m.OffsetX, m.OffsetY, m.Blur);
        }
        if (_anim.TryGetPanelFace(key, out var f) && f is not null)
        {
            return (f.Opacity, f.OffsetX, f.OffsetY, f.Blur);
        }
        return (0, 0, 0, 0);
    }

    internal (double Opacity, double Scale, double Blur) BarSnapshot =>
        (_anim.BarLayer.Opacity, _anim.BarLayer.Scale, _anim.BarLayer.Blur);

    internal (double Opacity, double Scale, double Blur) SearchBarSnapshot =>
        (_anim.SearchBarLayer.Opacity, _anim.SearchBarLayer.Scale, _anim.SearchBarLayer.Blur);

    /// <summary>Opens the panel of the item with <paramref name="value"/> (or the folded menu when collapsed).</summary>
    public void Open(string value)
    {
        if (IsCollapsed)
        {
            OpenPanelInternal(MenuFaceKey, focusFirst: false);
            return;
        }
        var items = EffectiveItems();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].HasPanel && string.Equals(ItemKey(items[i], i), value, StringComparison.Ordinal))
            {
                OpenPanelInternal(value, focusFirst: false);
                return;
            }
        }
    }

    /// <summary>Opens the folded menu face when collapsed.</summary>
    public void OpenMenu() => OpenPanelInternal(MenuFaceKey, focusFirst: false);

    /// <summary>Closes any open panel.</summary>
    public void ClosePanel() => ClosePanelInternal(returnFocus: false);

    /// <summary>Opens inline search and focuses the input.</summary>
    public void OpenSearch() => ShowSearchInternal();

    /// <summary>Closes inline search.</summary>
    public void CloseSearch() => HideSearchInternal(returnFocus: false);

    protected override void OnUnmount()
    {
        _unmounted = true;
        UnsubscribeRootInput();
        CancelIntentTimers();
        StopAnimTimer();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<MorphNavItem> EffectiveItems() =>
        Items is { Count: > 0 } custom ? custom : s_defaultItems;

    private IReadOnlyList<MorphNavSearchEntry> EffectiveSearchEntries() =>
        SearchEntries is not null ? SearchEntries : s_defaultSearch;

    private bool HasSearch => EffectiveSearchEntries().Count > 0;

    private bool ShowBrand => !string.IsNullOrEmpty(BrandName) || BrandMark is not null;

    private bool ShowDefaultMark => BrandMark is null && Items is null && !string.IsNullOrEmpty(BrandName);

    private bool ShowAction => !string.IsNullOrEmpty(ActionLabel);

    private static string ItemKey(MorphNavItem item, int index) =>
        !string.IsNullOrEmpty(item.Value) ? item.Value : index.ToString(CultureInfo.InvariantCulture);

    protected override Node Build()
    {
        var items = EffectiveItems();
        var searchEntries = EffectiveSearchEntries();
        var tokens = ArcThemeManager.Tokens;
        var palette = MorphNavTokens.ResolvePalette(tokens, ReduceTransparency);
        var motion = MotionLevel ?? tokens.MotionLevel;

        string? openKey = _openKey.Value;
        string? activeCurrent = Current ?? _current.Value;
        bool searchOpen = _searchOpen.Value;
        string query = _query.Value;
        bool collapsed = ViewportWidth is { } forcedVw
            ? forcedVw < CollapseBelow
            : _collapsed.Value;
        bool tiny = ViewportWidth is { } forcedVw2
            ? forcedVw2 < MorphNavTokens.TinyViewportWidth
            : _tiny.Value;
        if (ViewportWidth is { } forcedVw3)
        {
            _measuredContainerWidth = forcedVw3;
        }

        EnsureRefCount(_triggerRefs, items.Count);
        EnsureRefCount(_chevronRefs, items.Count);
        _anim.EnsureTriggerCount(items.Count);

        // Rank search results
        MorphNavSearch.Rank(searchEntries, query, _rankedResults);
        if (_rankedResults.Count == 0)
        {
            _activeResultIndex = -1;
        }
        else if (_activeResultIndex < 0 || _activeResultIndex >= _rankedResults.Count)
        {
            _activeResultIndex = 0;
        }
        EnsureRefCount(_resultRowRefs, _rankedResults.Count);
        EnsureRefCount(_resultEnterRefs, _rankedResults.Count);

        // Compute effective room for faces & search
        double containerW = ResolveEffectiveContainerWidth();
        double room = double.IsInfinity(containerW)
            ? double.PositiveInfinity
            : Math.Max(160.0, containerW - MorphNavTokens.FaceGutter);
        double faceMaxWidth = Math.Min(MorphNavTokens.FaceMaxWidth, room);
        double searchWidth = Math.Min(MorphNavTokens.SearchWidth, room);

        // First-mount initialization
        if (!_hasMounted)
        {
            _hasMounted = true;
            _lastCompact = IsCompact;
            _lastCollapsed = collapsed;
            _lastSearchOpen = searchOpen;
            bool bare = IsCompact || collapsed;
            _anim.SetCompactAndBare(IsCompact, bare, motion, animate: false);
            _anim.BarLayer.JumpRest(shown: !searchOpen);
            _anim.SearchBarLayer.JumpRest(shown: searchOpen);
            _anim.SearchFaceLayer.JumpRest(shown: searchOpen);
            _anim.MenuFaceLayer.JumpRest(shown: !searchOpen && string.Equals(openKey, MenuFaceKey, StringComparison.Ordinal));
            double initBarH = IsCompact ? MorphNavTokens.CompactBarHeight : MorphNavTokens.BarHeight;
            double estBarW = EstimateBarWidth(items, collapsed, bare);
            _anim.MoveSurface(estBarW, initBarH, initBarH * 0.5, motion, animate: false);
            _anim.SetShadowOpen(openKey is not null || searchOpen, motion, animate: false);
        }

        // Build persistent layers inside clip
        Node barLayer = BuildBarLayer(items, activeCurrent, openKey, collapsed, tokens, palette);
        Node searchBarLayer = HasSearch
            ? BuildSearchBarLayer(query, searchWidth, tokens, palette)
            : new Div { Ref = _searchBarLayerRef, Style = "position:absolute;visibility:hidden;pointer-events:none;" };

        var clipChildren = new NodeList(items.Count + 4);
        clipChildren.Add(barLayer);
        clipChildren.Add(searchBarLayer);

        // Persistent panel faces for every item with HasPanel (enables smooth simultaneous exit+enter slide crossfades with ZERO DOM rebuilds!)
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!item.HasPanel) continue;
            string key = ItemKey(item, i);
            _anim.GetOrCreatePanelFace(key);
            if (!_panelFaceRefs.TryGetValue(key, out var faceRef))
            {
                faceRef = new Ref<Element>();
                _panelFaceRefs[key] = faceRef;
            }
            clipChildren.Add(BuildPanelFace(item, key, faceRef, faceMaxWidth, tiny, tokens, palette));
        }

        // Persistent folded Menu face
        clipChildren.Add(BuildMenuFace(items, faceMaxWidth, tiny, tokens, palette));

        // Persistent Search results face
        if (HasSearch)
        {
            clipChildren.Add(BuildSearchFace(query, searchWidth, tokens, palette));
        }

        double currentW = Math.Max(1.0, _anim.SurfaceWidth);
        double currentH = Math.Max(1.0, _anim.SurfaceHeight);
        double clampedR = Math.Min(_anim.SurfaceRadius, Math.Min(currentW, currentH) * 0.5);

        // Background DrawingSurface (ClipToBounds=false so Raised<->Floating box shadows never clip)
        var surfacePaint = new DrawingSurface(PaintSurfaceLayer)
        {
            Ref = _surfacePaintRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        surfacePaint.Attributes["aria-hidden"] = "true";

        var clip = new Div
        {
            Ref = _clipRef,
            Style = FormattableString.Invariant(
                $"position:absolute;inset:0;overflow:hidden;border-radius:{clampedR:0.##}px;"),
            Children = clipChildren,
        };

        var stage = new Div
        {
            Ref = _stageRef,
            Style = FormattableString.Invariant(
                $"position:relative;flex-shrink:0;width:{currentW:0.##}px;height:{currentH:0.##}px;overflow:visible;"),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _pointerInsideSurface = true;
                    CancelCloseIntent();
                }
            },
            OnPointerLeave = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _pointerInsideSurface = false;
                    CancelOpenIntent();
                    _hoveredKey = null;
                    if (_openKey.Peek() is not null)
                    {
                        StartCloseIntent();
                    }
                    SyncHighlight(animate: true);
                }
            },
            OnKeyDown = HandleNavKeyDown,
            Children = [surfacePaint, clip],
        };
        stage.Attributes["data-slot"] = "arc-morph-nav-stage";

        double reservedBarH = IsCompact ? MorphNavTokens.CompactBarHeight : MorphNavTokens.BarHeight;
        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant(
                $"position:relative;display:flex;justify-content:center;align-items:flex-start;width:100%;height:{reservedBarH:0.##}px;overflow:visible;z-index:10;"),
            Children = [stage],
        };
        root.Attributes["role"] = "navigation";
        root.Attributes["aria-label"] = Label;

        var styled = ArcSpecialParts.Style(root, "arc-morph-nav", null, Class, Rest);
        string dataState = searchOpen ? "search" : openKey is not null ? "open" : "idle";
        styled.Attributes["data-state"] = dataState;
        styled.Attributes["data-compact"] = IsCompact ? "true" : "false";
        styled.Attributes["data-collapsed"] = collapsed ? "true" : "false";
        if (OpenValue is { } ov)
        {
            styled.Attributes["data-open-value"] = ov;
        }

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            return null;
        });

        UseEffect(() =>
        {
            CheckResponsiveWidth();
            bool curCollapsed = IsCollapsed;
            bool compactChanged = IsCompact != _lastCompact;
            bool collapsedChanged = curCollapsed != _lastCollapsed;
            bool bare = IsCompact || curCollapsed;

            if (compactChanged || collapsedChanged)
            {
                _lastCompact = IsCompact;
                _lastCollapsed = curCollapsed;
                _anim.SetCompactAndBare(IsCompact, bare, motion, animate: true);
                if (collapsedChanged && _openKey.Peek() is not null)
                {
                    ClosePanelInternal(returnFocus: false);
                }
            }

            SyncRootSubscriptions(_openKey.Peek() is not null || _searchOpen.Peek());
            bool animateSurface = _anim.IsSurfaceMorphing || (!compactChanged && !collapsedChanged && (_openKey.Peek() is not null || _searchOpen.Peek() || _lastSearchOpen));
            _lastSearchOpen = _searchOpen.Peek();

            ApplyActiveResultRowStyles();
            ApplyAnimVisuals();

            // Measure real laid-out bar, brand name, and face dimensions right after layout completes in the same frame!
            void SyncAfterLayout()
            {
                if (_unmounted) return;
                CheckResponsiveWidth();
                MeasureBrandNameNaturalWidth();
                ApplyAnimVisuals();
                SyncSurfaceTarget(animate: animateSurface);
                SyncHighlight(animate: false, snap: compactChanged || collapsedChanged);
                ApplyAnimVisuals();
                EnsureAnimRunning();
                ApplyPendingFocus();
            }

            if (Root is { } rootInst)
            {
                rootInst.RequestAfterLayout(SyncAfterLayout);
            }
            else
            {
                SyncAfterLayout();
            }
            return null;
        }, openKey, activeCurrent, searchOpen, query, collapsed, tiny, IsCompact, CollapseBelow, ViewportWidth, items.Count, searchEntries.Count, tokens.IsDark, tokens.AccentPreset, motion);

        return styled;
    }

    // ────────────────────────── Top Bar & Track ──────────────────────────

    private Node BuildBarLayer(
        IReadOnlyList<MorphNavItem> items,
        string? activeCurrent,
        string? openKey,
        bool collapsed,
        ArcDesignTokens tokens,
        MorphNavPalette palette)
    {
        var barChildren = new NodeList(3);

        // 1. Brand button
        if (ShowBrand)
        {
            var brandContent = new NodeList(2);
            if (BrandMark is not null || ShowDefaultMark)
            {
                Node markInner = BrandMark ?? new Div
                {
                    Class = "flex items-center justify-center",
                    Style = FormattableString.Invariant(
                        $"width:{MorphNavTokens.BrandMarkSize:0}px;height:{MorphNavTokens.BrandMarkSize:0}px;border-radius:{MorphNavTokens.BrandMarkRadius:0}px;background:{ArcSpecialParts.CssColor(tokens.Foreground)};color:{ArcSpecialParts.CssColor(tokens.Background)};"),
                    Children = [StyledGlyph(ArcIcons.Sparkles, 15.0, ArcSpecialParts.CssColor(tokens.Background))],
                };
                brandContent.Add(new Div
                {
                    Ref = _brandMarkRef,
                    Class = "flex items-center justify-center shrink-0",
                    Style = FormattableString.Invariant(
                        $"width:{MorphNavTokens.BrandMarkSize:0}px;height:{MorphNavTokens.BrandMarkSize:0}px;transform-origin:50% 50%;"),
                    Children = [markInner],
                });
            }

            if (!string.IsNullOrEmpty(BrandName))
            {
                bool hasMark = BrandMark is not null || ShowDefaultMark;
                string marginCss = hasMark
                    ? FormattableString.Invariant($"margin-left:{MorphNavTokens.BrandNameMarginLeft:0}px;")
                    : "";
                string initWrapCss = _anim.BrandRevealAmount <= 0.001
                    ? "overflow:hidden;display:flex;align-items:center;flex-shrink:0;max-width:0px;opacity:0;"
                    : "overflow:hidden;display:flex;align-items:center;flex-shrink:0;";
                brandContent.Add(new Div
                {
                    Ref = _brandNameWrapRef,
                    Style = initWrapCss,
                    Children =
                    [
                        new UIText(BrandName)
                        {
                            Ref = _brandNameTextRef,
                            Class = "whitespace-nowrap select-none text-foreground",
                            Style = FormattableString.Invariant(
                                $"font-size:16px;font-weight:500;line-height:20px;{marginCss}"),
                        },
                    ],
                });
            }

            var brandBtn = new UIButton
            {
                Ref = _brandBtnRef,
                Class = "flex items-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                Style = FormattableString.Invariant(
                    $"height:{_anim.CurrentItemHeight:0.##}px;padding-left:{MorphNavTokens.BrandPaddingLeft:0}px;padding-right:{MorphNavTokens.BrandPaddingRight:0}px;border:none;background:transparent;"),
                OnClick = _ => NavigateTo(BrandName ?? string.Empty, BrandHref, null, null),
                Children = brandContent,
            };
            brandBtn.Attributes["type"] = "button";
            brandBtn.Attributes["aria-label"] = BrandName ?? "Home";
            brandBtn.Attributes["data-slot"] = "arc-morph-nav-brand";
            barChildren.Add(brandBtn);
        }

        // 2. Track (gliding highlight DrawingSurface + triggers + folded Menu trigger)
        var highlightSurface = new DrawingSurface(PaintHighlightLayer)
        {
            Ref = _highlightPaintRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        highlightSurface.Attributes["aria-hidden"] = "true";

        var trackChildren = new NodeList(items.Count + 2);
        trackChildren.Add(highlightSurface);

        if (collapsed)
        {
            bool menuOpen = string.Equals(openKey, MenuFaceKey, StringComparison.Ordinal);
            trackChildren.Add(BuildTriggerButton(
                key: MenuFaceKey,
                label: MenuLabel,
                hasPanel: true,
                isOpen: menuOpen,
                isCurrent: false,
                item: null,
                itemIndex: -1,
                triggerRef: _menuTriggerRef,
                chevronRef: _menuChevronRef,
                tokens: tokens));
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                string key = ItemKey(item, i);
                bool isOpen = string.Equals(openKey, key, StringComparison.Ordinal);
                bool isCurrent = !string.IsNullOrEmpty(activeCurrent) && string.Equals(key, activeCurrent, StringComparison.Ordinal);
                trackChildren.Add(BuildTriggerButton(
                    key: key,
                    label: item.Label,
                    hasPanel: item.HasPanel,
                    isOpen: isOpen,
                    isCurrent: isCurrent,
                    item: item,
                    itemIndex: i,
                    triggerRef: _triggerRefs[i],
                    chevronRef: _chevronRefs[i],
                    tokens: tokens));
            }
        }

        var track = new Div
        {
            Ref = _trackRef,
            Class = "relative flex items-center shrink-0",
            Style = "position:relative;display:flex;align-items:center;",
            Children = trackChildren,
        };
        track.Attributes["data-slot"] = "arc-morph-nav-track";
        barChildren.Add(track);

        // 3. Tools (Search round icon button + Foreground-filled Primary CTA)
        if (HasSearch || ShowAction)
        {
            var toolChildren = new NodeList(2);

            if (HasSearch)
            {
                var searchBtn = new UIButton
                {
                    Ref = _searchBtnRef,
                    Class = "flex items-center justify-center rounded-pill cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                    Style = FormattableString.Invariant(
                        $"width:{_anim.CurrentItemHeight:0.##}px;height:{_anim.CurrentItemHeight:0.##}px;border:none;background:transparent;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
                    OnClick = _ => ShowSearchInternal(),
                    OnPointerEnter = e =>
                    {
                        if (e.PointerType != PointerType.Touch && _searchBtnRef.Current is { } el)
                        {
                            var curTokens = ArcThemeManager.PeekTokens();
                            var curPal = MorphNavTokens.ResolvePalette(curTokens, ReduceTransparency);
                            el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.HighlightColor));
                            el.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.Foreground));
                        }
                    },
                    OnPointerLeave = _ =>
                    {
                        _anim.SetSearchPressed(false, EffectiveMotionLevel);
                        EnsureAnimRunning();
                        if (_searchBtnRef.Current is { } el)
                        {
                            el.SetStyleOverride("background-color", "transparent");
                            el.SetStyleOverride("color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().TextSecondary));
                        }
                    },
                    OnPointerDown = _ =>
                    {
                        _anim.SetSearchPressed(true, EffectiveMotionLevel);
                        EnsureAnimRunning();
                    },
                    OnPointerUp = _ =>
                    {
                        _anim.SetSearchPressed(false, EffectiveMotionLevel);
                        EnsureAnimRunning();
                    },
                    Children = [StyledGlyph(ArcIcons.Search, MorphNavTokens.ToolGlyphSize)],
                };
                searchBtn.Attributes["type"] = "button";
                searchBtn.Attributes["aria-label"] = SearchLabel;
                searchBtn.Attributes["data-slot"] = "arc-morph-nav-search";
                toolChildren.Add(searchBtn);
            }

            if (ShowAction)
            {
                var actionContent = new NodeList(2);
                if (ActionIcon is not null)
                {
                    actionContent.Add(StyledGlyph(ActionIcon, MorphNavTokens.ActionGlyphSize));
                }
                actionContent.Add(new UIText(ActionLabel!)
                {
                    Class = "whitespace-nowrap select-none",
                    Style = FormattableString.Invariant($"font-size:14px;font-weight:500;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;"),
                });

                var actionBtn = new UIButton
                {
                    Ref = _actionBtnRef,
                    Class = "flex items-center justify-center rounded-pill cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
                    Style = FormattableString.Invariant(
                        $"height:{_anim.CurrentItemHeight:0.##}px;padding-left:{_anim.CurrentActionPaddingX:0.##}px;padding-right:{_anim.CurrentActionPaddingX:0.##}px;gap:{MorphNavTokens.ActionSpacing:0}px;border:none;background-color:{ArcSpecialParts.CssColor(tokens.Foreground)};color:{ArcSpecialParts.CssColor(tokens.Background)};"),
                    OnClick = _ =>
                    {
                        ClosePanelInternal(returnFocus: false);
                        OnActionInvoked?.Invoke();
                    },
                    OnPointerEnter = e =>
                    {
                        if (e.PointerType != PointerType.Touch && _actionBtnRef.Current is { } el)
                        {
                            var curPal = MorphNavTokens.ResolvePalette(ArcThemeManager.PeekTokens(), ReduceTransparency);
                            el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.ActionHoverColor));
                        }
                    },
                    OnPointerLeave = _ =>
                    {
                        _anim.SetActionPressed(false, EffectiveMotionLevel);
                        EnsureAnimRunning();
                        if (_actionBtnRef.Current is { } el)
                        {
                            el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().Foreground));
                        }
                    },
                    OnPointerDown = _ =>
                    {
                        _anim.SetActionPressed(true, EffectiveMotionLevel);
                        EnsureAnimRunning();
                    },
                    OnPointerUp = _ =>
                    {
                        _anim.SetActionPressed(false, EffectiveMotionLevel);
                        EnsureAnimRunning();
                    },
                    Children = actionContent,
                };
                actionBtn.Attributes["type"] = "button";
                actionBtn.Attributes["data-slot"] = "arc-morph-nav-cta";
                toolChildren.Add(actionBtn);
            }

            barChildren.Add(new Div
            {
                Class = "flex items-center shrink-0",
                Style = FormattableString.Invariant(
                    $"margin-left:{MorphNavTokens.ToolsMarginLeft:0}px;gap:{MorphNavTokens.ToolsSpacing:0}px;"),
                Children = toolChildren,
            });
        }

        var bar = new Div
        {
            Ref = _barRef,
            Class = "flex items-center shrink-0",
            Style = FormattableString.Invariant(
                $"height:{_anim.CurrentBarHeight:0.##}px;padding-left:{MorphNavTokens.BarPaddingLeft:0}px;padding-right:{MorphNavTokens.BarPaddingRight:0}px;gap:{MorphNavTokens.BarSpacing:0}px;transform-origin:50% 50%;"),
            Children = barChildren,
        };
        bar.Attributes["data-slot"] = "arc-morph-nav-bar";

        return new Div
        {
            Ref = _barLayerRef,
            Style = "position:absolute;top:0;left:0;right:0;display:flex;justify-content:center;pointer-events:none;",
            Children = [bar],
        };
    }

    private Node BuildTriggerButton(
        string key,
        string label,
        bool hasPanel,
        bool isOpen,
        bool isCurrent,
        MorphNavItem? item,
        int itemIndex,
        Ref<Element> triggerRef,
        Ref<Element> chevronRef,
        ArcDesignTokens tokens)
    {
        bool emphasized = isOpen || isCurrent || string.Equals(_hoveredKey, key, StringComparison.Ordinal)
                          || string.Equals(_focusedKey, key, StringComparison.Ordinal);
        string fgCss = ArcSpecialParts.CssColor(emphasized ? tokens.Foreground : tokens.TextSecondary);

        var children = new NodeList(2);
        children.Add(new UIText(label)
        {
            Class = "whitespace-nowrap select-none",
            Style = FormattableString.Invariant(
                $"font-size:14px;font-weight:400;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;"),
        });

        if (hasPanel)
        {
            var chevronWrap = new Div
            {
                Ref = chevronRef,
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{MorphNavTokens.ChevronSize:0}px;height:{MorphNavTokens.ChevronSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};opacity:0.8;transform-origin:50% 50%;"),
                Children = [StyledGlyph(ArcIcons.ChevronDown, MorphNavTokens.ChevronSize)],
            };
            children.Add(chevronWrap);
        }

        var btn = new UIButton
        {
            Ref = triggerRef,
            Class = "relative flex items-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            Style = FormattableString.Invariant(
                $"height:{_anim.CurrentItemHeight:0.##}px;padding-left:{_anim.CurrentItemPaddingX:0.##}px;padding-right:{_anim.CurrentItemPaddingX:0.##}px;gap:{MorphNavTokens.ItemSpacing:0}px;border:none;background:transparent;color:{fgCss};"),
            OnClick = _ => OnTriggerClicked(key, item, hasPanel),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                OnTriggerHovered(key, hasPanel);
            },
            OnPointerLeave = _ => OnTriggerUnhovered(key),
            OnFocus = _ =>
            {
                _focusedKey = key;
                UpdateAllTriggerForegrounds();
                SyncHighlight(animate: true);
            },
            OnBlur = _ =>
            {
                if (string.Equals(_focusedKey, key, StringComparison.Ordinal))
                {
                    _focusedKey = null;
                    UpdateAllTriggerForegrounds();
                    SyncHighlight(animate: true);
                }
            },
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-expanded"] = hasPanel && isOpen ? "true" : "false";
        if (isCurrent)
        {
            btn.Attributes["aria-current"] = "page";
        }
        btn.Attributes["data-slot"] = string.Equals(key, MenuFaceKey, StringComparison.Ordinal)
            ? "arc-morph-nav-menu-trigger"
            : "arc-morph-nav-item";
        btn.Attributes["data-value"] = key;
        if (itemIndex >= 0)
        {
            btn.Attributes["data-index"] = itemIndex.ToString(CultureInfo.InvariantCulture);
        }
        return btn;
    }

    // ────────────────────────── Panel Face ──────────────────────────

    private Node BuildPanelFace(
        MorphNavItem item,
        string key,
        Ref<Element> faceRef,
        double faceMaxWidth,
        bool tiny,
        ArcDesignTokens tokens,
        MorphNavPalette palette)
    {
        int columns = item.Columns > 0 ? Math.Clamp(item.Columns, 1, 2) : (item.Links.Count > 3 ? 2 : 1);
        if (tiny) columns = 1;
        if (item.Links.Count == 0) columns = 0;

        bool hasFeature = item.Feature is not null || item.FeatureNode is not null;
        double maxInnerW = Math.Max(160.0, faceMaxWidth - 2.0 * MorphNavTokens.FacePadding);
        double featureSpan = hasFeature ? MorphNavTokens.FeatureGap + MorphNavTokens.FeatureWidth : 0.0;
        double linksWidth = columns == 0 ? 0.0 : columns * MorphNavTokens.LinkColumnWidth + (columns - 1) * MorphNavTokens.LinkGap;
        if (columns > 0 && linksWidth + featureSpan > maxInnerW)
        {
            linksWidth = Math.Max(columns * 120.0 + (columns - 1) * MorphNavTokens.LinkGap, maxInnerW - featureSpan);
        }
        double colWidth = columns == 0 ? 0.0 : (linksWidth - (columns - 1) * MorphNavTokens.LinkGap) / columns;
        double bodyWidth = columns == 0 && hasFeature ? MorphNavTokens.FeatureWidth : linksWidth + featureSpan;
        double faceWidth = bodyWidth + 2.0 * MorphNavTokens.FacePadding;

        var topRowChildren = new NodeList(2);

        if (columns > 0)
        {
            var rows = new NodeList((item.Links.Count + columns - 1) / columns);
            for (int start = 0; start < item.Links.Count; start += columns)
            {
                var rowNodes = new NodeList(columns);
                for (int i = start; i < Math.Min(item.Links.Count, start + columns); i++)
                {
                    rowNodes.Add(BuildPanelLinkButton(item, item.Links[i], colWidth, tokens, palette));
                }
                rows.Add(new Div
                {
                    Class = "flex items-stretch",
                    Style = FormattableString.Invariant($"gap:{MorphNavTokens.LinkGap:0}px;"),
                    Children = rowNodes,
                });
            }
            topRowChildren.Add(new Div
            {
                Class = "flex flex-col shrink-0",
                Style = FormattableString.Invariant($"width:{linksWidth:0.##}px;gap:{MorphNavTokens.LinkGap:0}px;"),
                Children = rows,
            });
        }

        if (hasFeature)
        {
            Node featureEl = item.Feature is { } story
                ? BuildStoryCard(item, story, tokens, palette)
                : new Div
                {
                    Style = FormattableString.Invariant($"width:{MorphNavTokens.FeatureWidth:0}px;flex-shrink:0;"),
                    Children = [item.FeatureNode!],
                };
            topRowChildren.Add(featureEl);
        }

        var bodyChildren = new NodeList(2);
        bodyChildren.Add(new Div
        {
            Class = "flex items-stretch",
            Style = FormattableString.Invariant(
                $"padding-top:{MorphNavTokens.BodyTopPadding:0}px;gap:{MorphNavTokens.FeatureGap:0}px;"),
            Children = topRowChildren,
        });

        // Optional footer (FooterLink, FooterNode, or FooterText)
        if (item.FooterLink is not null || item.FooterNode is not null || !string.IsNullOrEmpty(item.FooterText))
        {
            Node footerContent;
            if (item.FooterLink is { } fLink)
            {
                var flRef = new Ref<Element>();
                var flBtn = new UIButton
                {
                    Ref = flRef,
                    Class = "inline-flex items-center bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[6px]",
                    Style = FormattableString.Invariant(
                        $"gap:{MorphNavTokens.FooterLinkSpacing:0}px;border:none;background:transparent;padding:0;font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
                    OnClick = _ => NavigateTo(fLink.Label, fLink.Href, item.Value, fLink),
                    OnPointerEnter = e =>
                    {
                        if (e.PointerType != PointerType.Touch)
                        {
                            flRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().Foreground));
                        }
                    },
                    OnPointerLeave = _ =>
                    {
                        flRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().TextSecondary));
                    },
                    Children =
                    [
                        new UIText(fLink.Label),
                        StyledGlyph(ArcIcons.ArrowRight, MorphNavTokens.FooterGlyphSize),
                    ],
                };
                flBtn.Attributes["type"] = "button";
                flBtn.Attributes["data-slot"] = "arc-morph-nav-footer-link";
                footerContent = flBtn;
            }
            else if (item.FooterNode is not null)
            {
                footerContent = item.FooterNode;
            }
            else
            {
                footerContent = new UIText(item.FooterText!)
                {
                    Style = FormattableString.Invariant(
                        $"font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
                };
            }

            bodyChildren.Add(new Div
            {
                Style = FormattableString.Invariant(
                    $"margin:{MorphNavTokens.FooterMarginTop:0}px {MorphNavTokens.FooterMarginX:0}px 0 {MorphNavTokens.FooterMarginX:0}px;padding:{MorphNavTokens.FooterPaddingTop:0}px {MorphNavTokens.FooterPaddingX:0}px {MorphNavTokens.FooterPaddingBottom:0}px {MorphNavTokens.FooterPaddingX:0}px;border-top:1px solid {ArcSpecialParts.CssColor(tokens.BorderSubtle)};"),
                Children = [footerContent],
            });
        }

        var face = new Div
        {
            Ref = faceRef,
            Style = FormattableString.Invariant(
                $"position:absolute;top:{_anim.CurrentBarHeight:0.##}px;left:0;right:0;display:flex;justify-content:center;pointer-events:none;"),
            Children =
            [
                new Div
                {
                    Style = FormattableString.Invariant(
                        $"width:{faceWidth:0.##}px;padding:{MorphNavTokens.FacePadding:0}px;box-sizing:border-box;"),
                    Children = [new Div { Class = "flex flex-col", Children = bodyChildren }],
                },
            ],
        };
        face.Attributes["role"] = "region";
        face.Attributes["aria-label"] = item.Label;
        face.Attributes["data-slot"] = "arc-morph-nav-panel";
        face.Attributes["data-panel-key"] = key;
        return face;
    }

    private Node BuildPanelLinkButton(
        MorphNavItem parentItem,
        MorphNavLink link,
        double colWidth,
        ArcDesignTokens tokens,
        MorphNavPalette palette)
    {
        var btnRef = new Ref<Element>();
        var iconRef = new Ref<Element>();

        var rowChildren = new NodeList(2);
        if (link.Icon is not null)
        {
            rowChildren.Add(new Div
            {
                Ref = iconRef,
                Class = "flex items-center justify-center shrink-0",
                Style = FormattableString.Invariant(
                    $"width:{MorphNavTokens.LinkIconSize:0}px;height:{MorphNavTokens.LinkIconSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
                Children = [StyledGlyph(link.Icon, MorphNavTokens.LinkGlyphSize)],
            });
        }

        var textChildren = new NodeList(2);
        textChildren.Add(new UIText(link.Label)
        {
            Class = "text-foreground truncate",
            Style = FormattableString.Invariant(
                $"font-size:14px;font-weight:500;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;text-align:left;width:100%;"),
        });
        if (!string.IsNullOrEmpty(link.Description))
        {
            textChildren.Add(new UIText(link.Description)
            {
                Class = "text-muted",
                Style = FormattableString.Invariant(
                    $"font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;text-align:left;white-space:normal;width:100%;overflow:hidden;max-height:{MorphNavTokens.SmallLineHeight * 2.0 + 1.0:0.#}px;"),
            });
        }
        rowChildren.Add(new Div
        {
            Class = "flex flex-col min-w-0 flex-1",
            Style = FormattableString.Invariant($"gap:{MorphNavTokens.LinkTextGap:0}px;align-items:flex-start;"),
            Children = textChildren,
        });

        var btn = new UIButton
        {
            Ref = btnRef,
            Class = "flex items-start justify-start text-left bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"width:{colWidth:0.##}px;padding:{MorphNavTokens.LinkPaddingY:0}px {MorphNavTokens.LinkPaddingX:0}px;gap:{MorphNavTokens.LinkSpacing:0}px;border-radius:{MorphNavTokens.LinkCornerRadius:0}px;border:none;background:transparent;box-sizing:border-box;justify-content:flex-start;align-items:flex-start;text-align:left;white-space:normal;"),
            OnClick = _ => NavigateTo(link.Label, link.Href, parentItem.Value, link),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                var curTokens = ArcThemeManager.PeekTokens();
                var curPal = MorphNavTokens.ResolvePalette(curTokens, ReduceTransparency);
                btnRef.Current?.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.LinkHoverColor));
                iconRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.Foreground));
            },
            OnPointerLeave = _ =>
            {
                var curTokens = ArcThemeManager.PeekTokens();
                btnRef.Current?.SetStyleOverride("background-color", "transparent");
                iconRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.TextMuted));
            },
            Children = rowChildren,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-morph-nav-link";
        return btn;
    }

    private Node BuildStoryCard(MorphNavItem parentItem, MorphNavStory story, ArcDesignTokens tokens, MorphNavPalette palette)
    {
        var cardRef = new Ref<Element>();
        double imgW = MorphNavTokens.FeatureWidth - 2.0 * MorphNavTokens.StoryPadding;
        double imgH = Math.Round(imgW / MorphNavTokens.StoryImageAspect);

        var capturedStory = story;
        var artSurface = new DrawingSurface(ctx =>
        {
            var curTokens = ArcThemeManager.PeekTokens();
            MorphNavPainter.PaintStoryPicture(
                ctx.DrawingContext,
                ctx.ContentBox,
                capturedStory.Image,
                capturedStory.SceneIndex,
                capturedStory.AccentColor,
                curTokens);
        })
        {
            Width = (float)imgW,
            Height = (float)imgH,
            Class = "block shrink-0 pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{imgW:0}px;height:{imgH:0}px;border-radius:{MorphNavTokens.StoryImageRadius:0}px;margin-bottom:{MorphNavTokens.StoryImageMarginBottom:0}px;"),
        };

        double textW = imgW - 2.0 * MorphNavTokens.StoryTextMarginX;
        var cardChildren = new NodeList(3);
        cardChildren.Add(artSurface);
        cardChildren.Add(new UIText(story.Title)
        {
            Class = "text-foreground",
            Style = FormattableString.Invariant(
                $"width:{textW:0}px;font-size:14px;font-weight:500;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;margin:0 {MorphNavTokens.StoryTextMarginX:0}px;text-align:left;white-space:normal;"),
        });
        if (!string.IsNullOrEmpty(story.Description))
        {
            cardChildren.Add(new UIText(story.Description)
            {
                Class = "text-muted",
                Style = FormattableString.Invariant(
                    $"width:{textW:0}px;font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;margin:0 {MorphNavTokens.StoryTextMarginX:0}px;text-align:left;white-space:normal;"),
            });
        }

        var btn = new UIButton
        {
            Ref = cardRef,
            Class = "flex flex-col items-start justify-start text-left bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            Style = FormattableString.Invariant(
                $"width:{MorphNavTokens.FeatureWidth:0}px;padding:{MorphNavTokens.StoryPadding:0}px;gap:{MorphNavTokens.StorySpacing:0}px;border-radius:{MorphNavTokens.LinkCornerRadius:0}px;border:none;background:transparent;box-sizing:border-box;align-items:flex-start;justify-content:flex-start;text-align:left;white-space:normal;"),
            OnClick = _ => NavigateTo(story.Title, story.Href, parentItem.Value, story),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                var curPal = MorphNavTokens.ResolvePalette(ArcThemeManager.PeekTokens(), ReduceTransparency);
                cardRef.Current?.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.LinkHoverColor));
            },
            OnPointerLeave = _ => cardRef.Current?.SetStyleOverride("background-color", "transparent"),
            Children = cardChildren,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-morph-nav-story";
        return btn;
    }

    // ────────────────────────── Folded Menu Face ──────────────────────────

    private Node BuildMenuFace(
        IReadOnlyList<MorphNavItem> items,
        double faceMaxWidth,
        bool tiny,
        ArcDesignTokens tokens,
        MorphNavPalette palette)
    {
        double innerMax = Math.Max(160.0, faceMaxWidth - 2.0 * MorphNavTokens.FacePadding);
        double bodyW = Math.Min(innerMax, 2.0 * MorphNavTokens.FeatureWidth + MorphNavTokens.MenuColumnGap);
        int groupCols = bodyW >= MorphNavTokens.MenuTwoColumnWidth ? 2 : 1;
        double groupW = (bodyW - (groupCols - 1) * MorphNavTokens.MenuColumnGap) / groupCols;
        double faceW = bodyW + 2.0 * MorphNavTokens.FacePadding;

        var groups = new List<Node>();
        var plainItems = new List<MorphNavItem>();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.HasPanel)
            {
                var groupChildren = new NodeList(item.Links.Count + 1);
                string headingPad = tiny
                    ? FormattableString.Invariant($"{MorphNavTokens.MenuHeadingPadTop:0}px {MorphNavTokens.TinyMenuHeadingPadX:0}px {MorphNavTokens.MenuHeadingPadBottom:0}px {MorphNavTokens.TinyMenuHeadingPadX:0}px")
                    : FormattableString.Invariant($"{MorphNavTokens.MenuHeadingPadTop:0}px {MorphNavTokens.MenuHeadingPadRight:0}px {MorphNavTokens.MenuHeadingPadBottom:0}px {MorphNavTokens.MenuHeadingPadLeft:0}px");

                groupChildren.Add(new UIText(item.Label)
                {
                    Class = "text-muted truncate",
                    Style = FormattableString.Invariant(
                        $"font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;padding:{headingPad};"),
                });
                for (int j = 0; j < item.Links.Count; j++)
                {
                    var link = item.Links[j];
                    groupChildren.Add(BuildDenseMenuLink(link.Label, link.Href, item.Value, link, tiny ? null : link.Icon, tiny, tokens, palette));
                }
                groups.Add(new Div
                {
                    Class = "flex flex-col",
                    Style = FormattableString.Invariant($"width:{groupW:0.##}px;gap:{MorphNavTokens.LinkGap:0}px;"),
                    Children = groupChildren,
                });
            }
            else
            {
                plainItems.Add(item);
            }
        }

        if (plainItems.Count > 0)
        {
            var plainChildren = new NodeList(plainItems.Count);
            for (int i = 0; i < plainItems.Count; i++)
            {
                var pItem = plainItems[i];
                plainChildren.Add(BuildDenseMenuLink(pItem.Label, pItem.Href, pItem.Value, pItem, icon: null, tiny, tokens, palette));
            }
            groups.Add(new Div
            {
                Class = "flex flex-col",
                Style = FormattableString.Invariant($"width:{groupW:0.##}px;gap:{MorphNavTokens.LinkGap:0}px;padding-top:4px;"),
                Children = plainChildren,
            });
        }

        var rows = new NodeList((groups.Count + groupCols - 1) / groupCols);
        for (int start = 0; start < groups.Count; start += groupCols)
        {
            var rowNodes = new NodeList(groupCols);
            for (int i = start; i < Math.Min(groups.Count, start + groupCols); i++)
            {
                rowNodes.Add(groups[i]);
            }
            rows.Add(new Div
            {
                Class = "flex items-start",
                Style = FormattableString.Invariant($"gap:{MorphNavTokens.MenuColumnGap:0}px;"),
                Children = rowNodes,
            });
        }

        var face = new Div
        {
            Ref = _menuFaceRef,
            Style = FormattableString.Invariant(
                $"position:absolute;top:{_anim.CurrentBarHeight:0.##}px;left:0;right:0;display:flex;justify-content:center;pointer-events:none;"),
            Children =
            [
                new Div
                {
                    Style = FormattableString.Invariant(
                        $"width:{faceW:0.##}px;padding:{MorphNavTokens.FacePadding:0}px;box-sizing:border-box;"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = FormattableString.Invariant($"padding-top:{MorphNavTokens.BodyTopPadding:0}px;gap:{MorphNavTokens.LinkGap:0}px;"),
                            Children = rows,
                        },
                    ],
                },
            ],
        };
        face.Attributes["role"] = "region";
        face.Attributes["aria-label"] = MenuLabel;
        face.Attributes["data-slot"] = "arc-morph-nav-menu";
        face.Attributes["data-panel-key"] = MenuFaceKey;
        return face;
    }

    private Node BuildDenseMenuLink(
        string label,
        string? href,
        string? section,
        object destination,
        SvgDocument? icon,
        bool tiny,
        ArcDesignTokens tokens,
        MorphNavPalette palette)
    {
        var btnRef = new Ref<Element>();
        var iconRef = new Ref<Element>();
        double padX = tiny ? MorphNavTokens.TinyLinkPaddingX : MorphNavTokens.DenseLinkPaddingX;
        double padY = tiny ? MorphNavTokens.TinyLinkPaddingY : MorphNavTokens.DenseLinkPaddingY;

        var children = new NodeList(2);
        if (icon is not null)
        {
            children.Add(new Div
            {
                Ref = iconRef,
                Class = "flex items-center justify-center shrink-0",
                Style = FormattableString.Invariant(
                    $"width:{MorphNavTokens.DenseIconSize:0}px;height:{MorphNavTokens.DenseIconSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
                Children = [StyledGlyph(icon, MorphNavTokens.LinkGlyphSize)],
            });
        }
        children.Add(new UIText(label)
        {
            Class = "text-foreground truncate",
            Style = FormattableString.Invariant(
                $"font-size:14px;font-weight:500;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;"),
        });

        var btn = new UIButton
        {
            Ref = btnRef,
            Class = "flex items-center justify-start w-full text-left bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"padding:{padY:0}px {padX:0}px;gap:{MorphNavTokens.DenseLinkSpacing:0}px;border-radius:{MorphNavTokens.DenseLinkCornerRadius:0}px;border:none;background:transparent;box-sizing:border-box;justify-content:flex-start;align-items:center;text-align:left;"),
            OnClick = _ => NavigateTo(label, href, section, destination),
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Touch) return;
                var curTokens = ArcThemeManager.PeekTokens();
                var curPal = MorphNavTokens.ResolvePalette(curTokens, ReduceTransparency);
                btnRef.Current?.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.LinkHoverColor));
                iconRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.Foreground));
            },
            OnPointerLeave = _ =>
            {
                var curTokens = ArcThemeManager.PeekTokens();
                btnRef.Current?.SetStyleOverride("background-color", "transparent");
                iconRef.Current?.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.TextMuted));
            },
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-morph-nav-menu-link";
        return btn;
    }

    // ────────────────────────── Search Bar & Results Face ──────────────────────────

    private Node BuildSearchBarLayer(string query, double searchWidth, ArcDesignTokens tokens, MorphNavPalette palette)
    {
        var input = new UIInput
        {
            Ref = _searchInputRef,
            Value = query,
            Placeholder = SearchPlaceholder,
            InputType = "search",
            Class = "w-full min-w-0 flex-1 border-0 bg-transparent text-foreground placeholder:text-muted outline-none",
            Style = "font-size:16px;line-height:22px;background:transparent;border:none;",
            OnInput = e =>
            {
                _activeResultIndex = 0;
                _query.Value = e.Value;
            },
            OnKeyDown = HandleSearchInputKeyDown,
        };
        input.Attributes["aria-label"] = SearchLabel;
        input.Attributes["data-slot"] = "arc-morph-nav-search-input";

        var closeBtn = new UIButton
        {
            Ref = _closeSearchBtnRef,
            Class = "flex items-center justify-center rounded-pill cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring shrink-0",
            Style = FormattableString.Invariant(
                $"width:{_anim.CurrentItemHeight:0.##}px;height:{_anim.CurrentItemHeight:0.##}px;border:none;background:transparent;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
            OnClick = _ => HideSearchInternal(returnFocus: true),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch && _closeSearchBtnRef.Current is { } el)
                {
                    var curTokens = ArcThemeManager.PeekTokens();
                    var curPal = MorphNavTokens.ResolvePalette(curTokens, ReduceTransparency);
                    el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.HighlightColor));
                    el.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.Foreground));
                }
            },
            OnPointerLeave = _ =>
            {
                _anim.SetClosePressed(false, EffectiveMotionLevel);
                EnsureAnimRunning();
                if (_closeSearchBtnRef.Current is { } el)
                {
                    el.SetStyleOverride("background-color", "transparent");
                    el.SetStyleOverride("color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().TextSecondary));
                }
            },
            OnPointerDown = _ =>
            {
                _anim.SetClosePressed(true, EffectiveMotionLevel);
                EnsureAnimRunning();
            },
            OnPointerUp = _ =>
            {
                _anim.SetClosePressed(false, EffectiveMotionLevel);
                EnsureAnimRunning();
            },
            Children = [StyledGlyph(ArcIcons.X, MorphNavTokens.ToolGlyphSize)],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = CloseSearchLabel;
        closeBtn.Attributes["data-slot"] = "arc-morph-nav-search-close";

        var searchBar = new Div
        {
            Ref = _searchBarRef,
            Class = "flex items-center shrink-0",
            Style = FormattableString.Invariant(
                $"width:{searchWidth:0.##}px;height:{_anim.CurrentBarHeight:0.##}px;padding-left:{MorphNavTokens.SearchBarPaddingLeft:0}px;padding-right:{MorphNavTokens.SearchBarPaddingRight:0}px;gap:{MorphNavTokens.SearchBarSpacing:0}px;box-sizing:border-box;transform-origin:50% 50%;"),
            Children =
            [
                StyledGlyph(ArcIcons.Search, MorphNavTokens.SearchIconSize, ArcSpecialParts.CssColor(tokens.TextMuted)),
                input,
                closeBtn,
            ],
        };
        searchBar.Attributes["data-slot"] = "arc-morph-nav-search-bar";

        return new Div
        {
            Ref = _searchBarLayerRef,
            Style = "position:absolute;top:0;left:0;right:0;display:flex;justify-content:center;pointer-events:none;",
            Children = [searchBar],
        };
    }

    private Node BuildSearchFace(string query, double searchWidth, ArcDesignTokens tokens, MorphNavPalette palette)
    {
        string trimmed = query.Trim();
        string headingText;
        if (trimmed.Length == 0)
        {
            headingText = SuggestedLabel;
        }
        else if (_rankedResults.Count == 0)
        {
            headingText = string.Format(CultureInfo.CurrentCulture, NoResultsFormat, trimmed);
        }
        else if (_rankedResults.Count == 1)
        {
            headingText = SingleResultLabel;
        }
        else
        {
            headingText = string.Format(CultureInfo.CurrentCulture, ResultsFormat, _rankedResults.Count);
        }

        var heading = new UIText(headingText)
        {
            Class = "text-muted truncate",
            Style = FormattableString.Invariant(
                $"font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;padding:{MorphNavTokens.ResultsHeadingPadTop:0}px {MorphNavTokens.ResultsHeadingPadX:0}px {MorphNavTokens.ResultsHeadingPadBottom:0}px {MorphNavTokens.ResultsHeadingPadX:0}px;"),
        };
        heading.Attributes["aria-live"] = "polite";
        heading.Attributes["data-slot"] = "arc-morph-nav-search-heading";

        var rowNodes = new NodeList(_rankedResults.Count);
        for (int i = 0; i < _rankedResults.Count; i++)
        {
            int idx = i;
            var entry = _rankedResults[i];
            bool active = idx == _activeResultIndex;

            var rowChildren = new NodeList(4);
            if (entry.Icon is not null)
            {
                rowChildren.Add(new Div
                {
                    Class = "flex items-center justify-center shrink-0",
                    Style = FormattableString.Invariant(
                        $"width:{MorphNavTokens.LinkIconSize:0}px;height:{MorphNavTokens.LinkIconSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
                    Children = [StyledGlyph(entry.Icon, MorphNavTokens.LinkGlyphSize)],
                });
            }

            var textCol = new NodeList(2);
            textCol.Add(new UIText(entry.Label)
            {
                Class = "text-foreground truncate",
                Style = FormattableString.Invariant(
                    $"font-size:14px;font-weight:500;line-height:{MorphNavTokens.LabelLineHeight:0.#}px;"),
            });
            if (!string.IsNullOrEmpty(entry.Description))
            {
                textCol.Add(new UIText(entry.Description)
                {
                    Class = "text-muted truncate",
                    Style = FormattableString.Invariant(
                        $"font-size:12px;line-height:{MorphNavTokens.SmallLineHeight:0.#}px;"),
                });
            }
            rowChildren.Add(new Div
            {
                Class = "flex flex-col min-w-0 flex-1",
                Style = FormattableString.Invariant($"gap:{MorphNavTokens.LinkTextGap:0}px;"),
                Children = textCol,
            });

            if (!string.IsNullOrEmpty(entry.Group))
            {
                rowChildren.Add(new UIText(entry.Group)
                {
                    Class = "text-muted shrink-0",
                    Style = "font-size:12px;",
                });
            }

            rowChildren.Add(new Div
            {
                Ref = _resultEnterRefs[idx],
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{MorphNavTokens.EnterGlyphSize:0}px;height:{MorphNavTokens.EnterGlyphSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};opacity:{(active ? "1" : "0")};"),
                Children = [StyledGlyph(ArcIcons.CornerDownLeft, MorphNavTokens.EnterGlyphSize)],
            });

            var rowBtn = new UIButton
            {
                Ref = _resultRowRefs[idx],
                Class = "flex items-center justify-start w-full text-left cursor-pointer outline-none",
                Style = FormattableString.Invariant(
                    $"padding:{MorphNavTokens.ResultPaddingY:0}px {MorphNavTokens.ResultPaddingX:0}px;gap:{MorphNavTokens.ResultSpacing:0}px;border-radius:{MorphNavTokens.LinkCornerRadius:0}px;border:none;background-color:{(active ? ArcSpecialParts.CssColor(palette.HighlightColor) : "transparent")};box-sizing:border-box;justify-content:flex-start;align-items:center;text-align:left;"),
                OnClick = _ => InvokeSearchResult(idx),
                OnPointerEnter = e =>
                {
                    if (e.PointerType == PointerType.Mouse)
                    {
                        SetActiveResult(idx);
                    }
                },
                Children = rowChildren,
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["role"] = "option";
            rowBtn.Attributes["aria-selected"] = active ? "true" : "false";
            rowBtn.Attributes["data-slot"] = "arc-morph-nav-search-result";
            rowNodes.Add(rowBtn);
        }

        var list = new Div
        {
            Class = "flex flex-col",
            Style = FormattableString.Invariant($"gap:{MorphNavTokens.LinkGap:0}px;"),
            Children = rowNodes,
        };
        list.Attributes["role"] = "listbox";
        list.Attributes["aria-label"] = SearchResultsLabel;

        var face = new Div
        {
            Ref = _searchFaceRef,
            Style = FormattableString.Invariant(
                $"position:absolute;top:{_anim.CurrentBarHeight:0.##}px;left:0;right:0;display:flex;justify-content:center;pointer-events:none;"),
            Children =
            [
                new Div
                {
                    Style = FormattableString.Invariant(
                        $"width:{searchWidth:0.##}px;padding:{MorphNavTokens.FacePadding:0}px;box-sizing:border-box;"),
                    Children = [new Div { Class = "flex flex-col", Children = [heading, list] }],
                },
            ],
        };
        face.Attributes["role"] = "region";
        face.Attributes["aria-label"] = SearchResultsLabel;
        face.Attributes["data-slot"] = "arc-morph-nav-panel";
        face.Attributes["data-panel-key"] = "__search__";
        return face;
    }

    // ────────────────────────── Interactions & Hover Intent ──────────────────────────

    private void OnTriggerClicked(string key, MorphNavItem? item, bool hasPanel)
    {
        if (!hasPanel)
        {
            if (_openKey.Peek() is not null)
            {
                ClosePanelInternal(returnFocus: false);
            }
            if (item is not null)
            {
                NavigateTo(item.Label, item.Href, item.Value, item);
            }
            return;
        }

        if (string.Equals(_openKey.Peek(), key, StringComparison.Ordinal))
        {
            ClosePanelInternal(returnFocus: false);
        }
        else
        {
            OpenPanelInternal(key, focusFirst: false);
        }
    }

    private void OnTriggerHovered(string key, bool hasPanel)
    {
        _hoveredKey = key;
        if (_searchOpen.Peek())
        {
            return;
        }
        CancelCloseIntent();
        if (hasPanel)
        {
            if (_openKey.Peek() is not null)
            {
                // Already open: switch immediately without waiting for open-intent timer
                OpenPanelInternal(key, focusFirst: false);
            }
            else
            {
                StartOpenIntent(key);
            }
        }
        else
        {
            CancelOpenIntent();
            if (_openKey.Peek() is not null)
            {
                ClosePanelInternal(returnFocus: false);
            }
        }
        UpdateAllTriggerForegrounds();
        SyncHighlight(animate: true);
    }

    private void OnTriggerUnhovered(string key)
    {
        if (string.Equals(_hoveredKey, key, StringComparison.Ordinal))
        {
            _hoveredKey = null;
        }
        if (string.Equals(_pendingOpenKey, key, StringComparison.Ordinal))
        {
            CancelOpenIntent();
        }
        UpdateAllTriggerForegrounds();
        SyncHighlight(animate: true);
    }

    private void StartOpenIntent(string key)
    {
        CancelOpenIntent();
        _pendingOpenKey = key;
        if (Root?.Clock is { } clock)
        {
            _openIntentTimer = clock.Schedule(TimeSpan.FromMilliseconds(MorphNavTokens.OpenIntentMs), () =>
            {
                _openIntentTimer = null;
                CompleteOpenIntent();
            });
        }
    }

    private void StartCloseIntent()
    {
        CancelCloseIntent();
        if (Root?.Clock is { } clock)
        {
            _closeIntentTimer = clock.Schedule(TimeSpan.FromMilliseconds(MorphNavTokens.CloseIntentMs), () =>
            {
                _closeIntentTimer = null;
                CompleteCloseIntent();
            });
        }
    }

    internal void CompleteOpenIntent()
    {
        string? key = _pendingOpenKey;
        CancelOpenIntent();
        if (key is not null && !_searchOpen.Peek())
        {
            OpenPanelInternal(key, focusFirst: false);
        }
    }

    internal void CompleteCloseIntent()
    {
        CancelCloseIntent();
        if (_openKey.Peek() is not null && !_pointerInsideSurface)
        {
            ClosePanelInternal(returnFocus: false);
        }
    }

    private void CancelOpenIntent()
    {
        _openIntentTimer?.Dispose();
        _openIntentTimer = null;
        _pendingOpenKey = null;
    }

    private void CancelCloseIntent()
    {
        _closeIntentTimer?.Dispose();
        _closeIntentTimer = null;
    }

    private void CancelIntentTimers()
    {
        CancelOpenIntent();
        CancelCloseIntent();
    }

    private void OpenPanelInternal(string key, bool focusFirst)
    {
        CancelIntentTimers();
        var motion = EffectiveMotionLevel;

        if (_searchOpen.Peek())
        {
            HideSearchInternal(returnFocus: false);
        }

        string? oldKey = _openKey.Peek();
        if (string.Equals(oldKey, key, StringComparison.Ordinal))
        {
            if (focusFirst)
            {
                _pendingFocusFirstInPanel = true;
                ApplyPendingFocus();
            }
            return;
        }

        int direction = 0;
        if (oldKey is not null)
        {
            int oldIdx = IndexOfKey(oldKey);
            int newIdx = IndexOfKey(key);
            if (oldIdx >= 0 && newIdx >= 0)
            {
                direction = Math.Sign(newIdx - oldIdx);
            }
        }

        // Retire old face (horizontal slide out if switching neighbours, else vertical lift out)
        if (oldKey is not null)
        {
            var oldFaceAnim = FaceAnimFor(oldKey);
            if (direction != 0)
            {
                oldFaceAnim?.Hide(-direction * MorphNavTokens.SlideOutPx, 0.0, 1.0, MorphNavTokens.ExitFadeSec, motion);
            }
            else
            {
                oldFaceAnim?.Hide(0.0, -MorphNavTokens.LiftOutPx, 1.0, MorphNavTokens.ExitFadeSec, motion);
            }
            SetChevronOpenForKey(oldKey, open: false, motion);
        }

        // Enter new face (horizontal slide in from neighbour side, else drop in from -4 px)
        var newFaceAnim = FaceAnimFor(key);
        if (direction != 0)
        {
            newFaceAnim?.Show(direction * MorphNavTokens.SlideInPx, 0.0, 1.0, MorphNavTokens.EnterDelaySec, motion);
        }
        else
        {
            newFaceAnim?.Show(0.0, -MorphNavTokens.DropInPx, 1.0, MorphNavTokens.EnterDelaySec, motion);
        }
        SetChevronOpenForKey(key, open: true, motion);

        _anim.SetShadowOpen(true, motion, animate: true);
        _openKey.Value = key;
        if (focusFirst)
        {
            _pendingFocusFirstInPanel = true;
        }
        SyncSurfaceTarget(animate: true);
        SyncHighlight(animate: true);
        EnsureAnimRunning();
    }

    private void ClosePanelInternal(bool returnFocus)
    {
        CancelIntentTimers();
        string? oldKey = _openKey.Peek();
        if (oldKey is null)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        FaceAnimFor(oldKey)?.Hide(0.0, -MorphNavTokens.LiftOutPx, 1.0, MorphNavTokens.ExitFadeSec, motion);
        SetChevronOpenForKey(oldKey, open: false, motion);
        _anim.SetShadowOpen(_searchOpen.Peek(), motion, animate: true);

        if (returnFocus)
        {
            _pendingFocusReturnTrigger = true;
            _returnFocusTriggerKey = oldKey;
        }

        _openKey.Value = null;
        SyncSurfaceTarget(animate: true);
        SyncHighlight(animate: true);
        EnsureAnimRunning();
    }

    private void ShowSearchInternal()
    {
        if (!HasSearch)
        {
            return;
        }
        CancelIntentTimers();
        var motion = EffectiveMotionLevel;

        if (_searchOpen.Peek())
        {
            _pendingFocusSearch = true;
            ApplyPendingFocus();
            return;
        }

        string? oldKey = _openKey.Peek();
        if (oldKey is not null)
        {
            FaceAnimFor(oldKey)?.Hide(0.0, -MorphNavTokens.LiftOutPx, 1.0, MorphNavTokens.ExitFadeSec, motion);
            SetChevronOpenForKey(oldKey, open: false, motion);
            _openKey.Value = null;
        }

        _activeResultIndex = _rankedResults.Count > 0 ? 0 : -1;
        _query.Value = "";
        _searchOpen.Value = true;

        _anim.BarLayer.Hide(0.0, 0.0, MorphNavTokens.BarScale, MorphNavTokens.LayerExitFadeSec, motion);
        _anim.SearchBarLayer.Show(0.0, 0.0, MorphNavTokens.SearchScale, MorphNavTokens.LayerEnterDelaySec, motion);
        _anim.SearchFaceLayer.Show(0.0, -MorphNavTokens.DropInPx, 1.0, MorphNavTokens.EnterDelaySec, motion);
        _anim.SetShadowOpen(true, motion, animate: true);
        _anim.HideHighlight(motion);

        _pendingFocusSearch = true;
        SyncSurfaceTarget(animate: true);
        EnsureAnimRunning();
    }

    private void HideSearchInternal(bool returnFocus)
    {
        if (!_searchOpen.Peek())
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        _searchOpen.Value = false;
        _query.Value = "";

        _anim.BarLayer.Show(0.0, 0.0, MorphNavTokens.BarScale, MorphNavTokens.LayerEnterDelaySec, motion);
        _anim.SearchBarLayer.Hide(0.0, 0.0, MorphNavTokens.SearchScale, MorphNavTokens.LayerExitFadeSec, motion);
        _anim.SearchFaceLayer.Hide(0.0, -MorphNavTokens.LiftOutPx, 1.0, MorphNavTokens.ExitFadeSec, motion);
        _anim.SetShadowOpen(_openKey.Peek() is not null, motion, animate: true);

        if (returnFocus)
        {
            _pendingFocusSearchBtn = true;
        }
        SyncSurfaceTarget(animate: true);
        SyncHighlight(animate: true);
        EnsureAnimRunning();
    }

    private void SetActiveResult(int index)
    {
        if (index < 0 || index >= _rankedResults.Count)
        {
            return;
        }
        if (_activeResultIndex == index)
        {
            return;
        }
        _activeResultIndex = index;
        ApplyActiveResultRowStyles();
    }

    private void ApplyActiveResultRowStyles()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var pal = MorphNavTokens.ResolvePalette(tokens, ReduceTransparency);
        string activeBg = ArcSpecialParts.CssColor(pal.HighlightColor);

        for (int i = 0; i < _resultRowRefs.Count; i++)
        {
            bool active = i == _activeResultIndex;
            if (_resultRowRefs[i].Current is { } rowEl)
            {
                rowEl.SetStyleOverride("background-color", active ? activeBg : "transparent");
            }
            if (i < _resultEnterRefs.Count && _resultEnterRefs[i].Current is { } enterEl)
            {
                enterEl.SetStyleOverride("opacity", active ? "1" : "0");
            }
        }
    }

    private void InvokeSearchResult(int index)
    {
        if (index < 0 || index >= _rankedResults.Count)
        {
            return;
        }
        var entry = _rankedResults[index];
        HideSearchInternal(returnFocus: true);
        OnNavigate?.Invoke(new MorphNavNavigateEvent(entry.Label, entry.Href, null) { Destination = entry });
    }

    private void NavigateTo(string label, string? href, string? section, object? destination)
    {
        if (!string.IsNullOrEmpty(section))
        {
            _current.Value = section;
        }
        if (_searchOpen.Peek())
        {
            HideSearchInternal(returnFocus: false);
        }
        else if (_openKey.Peek() is not null)
        {
            ClosePanelInternal(returnFocus: false);
        }
        OnNavigate?.Invoke(new MorphNavNavigateEvent(label, href, section) { Destination = destination });
    }

    // ────────────────────────── Keyboard Navigation ──────────────────────────

    private void HandleSearchInputKeyDown(KeyEvent e)
    {
        int count = _rankedResults.Count;
        switch (e.Key)
        {
            case "ArrowDown" when count > 0:
                e.PreventDefault();
                SetActiveResult((_activeResultIndex + 1 + count) % count);
                break;
            case "ArrowUp" when count > 0:
                e.PreventDefault();
                SetActiveResult((_activeResultIndex - 1 + count) % count);
                break;
            case "Enter":
                e.PreventDefault();
                if (_activeResultIndex >= 0 && _activeResultIndex < count)
                {
                    InvokeSearchResult(_activeResultIndex);
                }
                break;
            case "Escape":
                e.PreventDefault();
                HideSearchInternal(returnFocus: true);
                break;
        }
    }

    private void HandleNavKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_searchOpen.Peek())
            {
                e.PreventDefault();
                HideSearchInternal(returnFocus: true);
                return;
            }
            if (_openKey.Peek() is not null)
            {
                e.PreventDefault();
                ClosePanelInternal(returnFocus: true);
                return;
            }
        }

        var focused = Root?.FocusManager.FocusedElement;
        if (focused is null)
        {
            return;
        }

        // 1. Focus is on a top-level trigger
        if (TryGetFocusedTriggerIndex(focused, out int trigIdx, out var visibleTriggers))
        {
            int nextIdx = e.Key switch
            {
                "ArrowRight" when visibleTriggers.Count > 0 => (trigIdx + 1) % visibleTriggers.Count,
                "ArrowLeft" when visibleTriggers.Count > 0 => (trigIdx - 1 + visibleTriggers.Count) % visibleTriggers.Count,
                "Home" when visibleTriggers.Count > 0 => 0,
                "End" when visibleTriggers.Count > 0 => visibleTriggers.Count - 1,
                _ => -1,
            };

            if (nextIdx >= 0)
            {
                e.PreventDefault();
                var next = visibleTriggers[nextIdx];
                next.Element.Focus();
                _focusedKey = next.Key;
                if (_openKey.Peek() is not null && !string.Equals(_openKey.Peek(), next.Key, StringComparison.Ordinal))
                {
                    if (next.HasPanel)
                    {
                        OpenPanelInternal(next.Key, focusFirst: false);
                    }
                    else
                    {
                        ClosePanelInternal(returnFocus: false);
                    }
                }
                UpdateAllTriggerForegrounds();
                SyncHighlight(animate: true);
                return;
            }

            if (e.Key == "ArrowDown" && visibleTriggers[trigIdx].HasPanel)
            {
                e.PreventDefault();
                OpenPanelInternal(visibleTriggers[trigIdx].Key, focusFirst: true);
                return;
            }
        }

        // 2. Focus is inside an open panel face
        if (_openKey.Peek() is { } openKey && (e.Key == "ArrowDown" || e.Key == "ArrowUp"))
        {
            var faceEl = FaceElementFor(openKey);
            if (faceEl is not null && IsInsideElement(focused, faceEl))
            {
                var focusables = CollectButtons(faceEl);
                int curIdx = focusables.IndexOf(focused);
                if (curIdx >= 0)
                {
                    e.PreventDefault();
                    if (e.Key == "ArrowDown")
                    {
                        focusables[Math.Min(curIdx + 1, focusables.Count - 1)].Focus();
                    }
                    else if (curIdx == 0)
                    {
                        TriggerElementFor(openKey)?.Focus();
                    }
                    else
                    {
                        focusables[curIdx - 1].Focus();
                    }
                }
            }
        }
    }

    // ────────────────────────── Outside Click Subscription ──────────────────────────

    private void SyncRootSubscriptions(bool watch)
    {
        var root = Root;
        if (!watch || root is null)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!CloseOnOutsideClick)
        {
            return;
        }
        if (IsInsideElement(e.Target, _stageRef.Current))
        {
            return;
        }
        if (_searchOpen.Peek())
        {
            HideSearchInternal(returnFocus: false);
        }
        if (_openKey.Peek() is not null)
        {
            ClosePanelInternal(returnFocus: false);
        }
    }

    // ────────────────────────── Surface Measurement & Animation Loop ──────────────────────────

    private void CheckResponsiveWidth()
    {
        if (ViewportWidth is { } forcedVw)
        {
            _measuredContainerWidth = forcedVw;
            return;
        }
        double width = double.PositiveInfinity;
        if (_rootRef.Current is { } rootEl)
        {
            var rect = rootEl.GetBoundingClientRect();
            if (rect.Width > 1f)
            {
                width = rect.Width;
            }
        }
        else if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 1f)
            {
                width = vp.Width;
            }
        }

        _measuredContainerWidth = width;
        if (!double.IsInfinity(width))
        {
            bool nextCollapsed = width < CollapseBelow;
            bool nextTiny = width < MorphNavTokens.TinyViewportWidth;
            if (nextCollapsed != _collapsed.Peek())
            {
                _collapsed.Value = nextCollapsed;
            }
            if (nextTiny != _tiny.Peek())
            {
                _tiny.Value = nextTiny;
            }
        }
    }

    private double ResolveEffectiveContainerWidth()
    {
        if (ViewportWidth is { } forcedVw)
        {
            return forcedVw;
        }
        if (!double.IsInfinity(_measuredContainerWidth) && _measuredContainerWidth > 1.0)
        {
            return _measuredContainerWidth;
        }
        if (_rootRef.Current is { } rootEl)
        {
            var rect = rootEl.GetBoundingClientRect();
            if (rect.Width > 1f) return rect.Width;
        }
        if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 1f) return vp.Width;
        }
        return double.PositiveInfinity;
    }

    private void MeasureBrandNameNaturalWidth()
    {
        if (_brandNameTextRef.Current is { } textEl)
        {
            var rect = textEl.GetBoundingClientRect();
            if (rect.Width > 1f)
            {
                bool hasMark = BrandMark is not null || ShowDefaultMark;
                _naturalBrandNameWidth = rect.Width + (hasMark ? MorphNavTokens.BrandNameMarginLeft : 0.0);
            }
        }
    }

    private void SyncSurfaceTarget(bool animate)
    {
        var motion = EffectiveMotionLevel;
        double barH = IsCompact ? MorphNavTokens.CompactBarHeight : MorphNavTokens.BarHeight;
        double barW = MeasureBarTargetWidth();
        bool barChanged = Math.Abs(barW - _lastBarWidth) > 0.5 || Math.Abs(barH - _lastBarHeight) > 0.5;
        _lastBarWidth = barW;
        _lastBarHeight = barH;

        double targetW;
        double targetH;
        double targetR;
        bool searchOpen = _searchOpen.Peek();
        string? openKey = _openKey.Peek();

        if (searchOpen)
        {
            double containerW = ResolveEffectiveContainerWidth();
            double room = double.IsInfinity(containerW) ? double.PositiveInfinity : Math.Max(160.0, containerW - MorphNavTokens.FaceGutter);
            double searchW = Math.Min(MorphNavTokens.SearchWidth, room);
            double faceH = MeasureFaceInnerHeight(_searchFaceRef.Current);
            targetW = searchW;
            targetH = barH + faceH;
            targetR = MorphNavTokens.OpenCornerRadius;
        }
        else if (openKey is not null)
        {
            var faceEl = FaceElementFor(openKey);
            var (faceW, faceH) = MeasureFaceInnerSize(faceEl);
            targetW = Math.Max(barW, faceW);
            targetH = barH + faceH;
            targetR = MorphNavTokens.OpenCornerRadius;
        }
        else
        {
            targetW = barW;
            targetH = barH;
            targetR = barH * 0.5;
        }

        bool open = searchOpen || openKey is not null;
        bool shouldAnimate = animate || _anim.IsSurfaceMorphing || (open && !barChanged);
        _anim.MoveSurface(targetW, targetH, targetR, motion, shouldAnimate);
    }

    private double MeasureBarTargetWidth()
    {
        if (_barRef.Current is { } barEl)
        {
            var rect = barEl.GetBoundingClientRect();
            if (rect.Width > 10f)
            {
                return rect.Width;
            }
        }
        return EstimateBarWidth(EffectiveItems(), IsCollapsed, IsCompact || IsCollapsed);
    }

    private double EstimateBarWidth(IReadOnlyList<MorphNavItem> items, bool collapsed, bool bare)
    {
        double w = MorphNavTokens.BarPaddingLeft + MorphNavTokens.BarPaddingRight;
        if (ShowBrand)
        {
            w += MorphNavTokens.BrandPaddingLeft + MorphNavTokens.BrandPaddingRight;
            if (BrandMark is not null || ShowDefaultMark) w += MorphNavTokens.BrandMarkSize;
            if (!bare && !string.IsNullOrEmpty(BrandName))
            {
                w += ((BrandMark is not null || ShowDefaultMark) ? MorphNavTokens.BrandNameMarginLeft : 0) + BrandName!.Length * 8.5;
            }
            w += MorphNavTokens.BarSpacing;
        }
        double padX = IsCompact ? MorphNavTokens.CompactItemPaddingX : MorphNavTokens.ItemPaddingX;
        if (collapsed)
        {
            w += padX * 2 + MenuLabel.Length * 7.5 + MorphNavTokens.ItemSpacing + MorphNavTokens.ChevronSize;
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                w += padX * 2 + items[i].Label.Length * 7.5;
                if (items[i].HasPanel) w += MorphNavTokens.ItemSpacing + MorphNavTokens.ChevronSize;
            }
        }
        if (HasSearch || ShowAction)
        {
            w += MorphNavTokens.BarSpacing + MorphNavTokens.ToolsMarginLeft;
            if (HasSearch) w += IsCompact ? MorphNavTokens.CompactItemHeight : MorphNavTokens.ItemHeight;
            if (HasSearch && ShowAction) w += MorphNavTokens.ToolsSpacing;
            if (ShowAction)
            {
                double actPad = IsCompact ? MorphNavTokens.CompactActionPaddingX : MorphNavTokens.ActionPaddingX;
                w += actPad * 2 + ActionLabel!.Length * 7.8;
                if (ActionIcon is not null) w += MorphNavTokens.ActionGlyphSize + MorphNavTokens.ActionSpacing;
            }
        }
        return Math.Max(140.0, Math.Round(w));
    }

    private static (double Width, double Height) MeasureFaceInnerSize(Element? faceWrapper)
    {
        if (faceWrapper is null || faceWrapper.Children.Count == 0)
        {
            return (0.0, 0.0);
        }
        var inner = faceWrapper.Children[0];
        var rect = inner.GetBoundingClientRect();
        return (rect.Width, rect.Height);
    }

    private static double MeasureFaceInnerHeight(Element? faceWrapper) =>
        MeasureFaceInnerSize(faceWrapper).Height;

    private void SyncHighlight(bool animate, bool snap = false)
    {
        var motion = EffectiveMotionLevel;
        if (_searchOpen.Peek() || _trackRef.Current is not { } trackEl)
        {
            _anim.HideHighlight(motion);
            InvalidateHighlightPaint();
            EnsureAnimRunning();
            return;
        }

        string? targetKey = _openKey.Peek() ?? _hoveredKey ?? _focusedKey;
        if (targetKey is null)
        {
            if (!snap)
            {
                _anim.HideHighlight(motion);
                InvalidateHighlightPaint();
                EnsureAnimRunning();
            }
            return;
        }

        var trigEl = TriggerElementFor(targetKey);
        if (trigEl is null)
        {
            if (!snap)
            {
                _anim.HideHighlight(motion);
                InvalidateHighlightPaint();
                EnsureAnimRunning();
            }
            return;
        }

        var trackRect = trackEl.GetBoundingClientRect();
        var trigRect = trigEl.GetBoundingClientRect();
        if (trigRect.Width <= 1f || trigRect.Height <= 1f)
        {
            return;
        }

        double rx = trigRect.X - trackRect.X;
        double ry = trigRect.Y - trackRect.Y;
        _anim.MoveHighlight(rx, ry, trigRect.Width, trigRect.Height, motion, animate: animate && !snap);
        InvalidateHighlightPaint();
        EnsureAnimRunning();
    }

    private void UpdateAllTriggerForegrounds()
    {
        var tokens = ArcThemeManager.PeekTokens();
        string fgCss = ArcSpecialParts.CssColor(tokens.Foreground);
        string secCss = ArcSpecialParts.CssColor(tokens.TextSecondary);
        string? openKey = _openKey.Peek();
        string? activeCurrent = Current ?? _current.Peek();

        if (IsCollapsed)
        {
            if (_menuTriggerRef.Current is { } mEl)
            {
                bool active = string.Equals(openKey, MenuFaceKey, StringComparison.Ordinal)
                              || string.Equals(_hoveredKey, MenuFaceKey, StringComparison.Ordinal)
                              || string.Equals(_focusedKey, MenuFaceKey, StringComparison.Ordinal);
                mEl.SetStyleOverride("color", active ? fgCss : secCss);
            }
            return;
        }

        var items = EffectiveItems();
        for (int i = 0; i < items.Count && i < _triggerRefs.Count; i++)
        {
            if (_triggerRefs[i].Current is not { } el) continue;
            string key = ItemKey(items[i], i);
            bool active = string.Equals(openKey, key, StringComparison.Ordinal)
                          || (!string.IsNullOrEmpty(activeCurrent) && string.Equals(activeCurrent, key, StringComparison.Ordinal))
                          || string.Equals(_hoveredKey, key, StringComparison.Ordinal)
                          || string.Equals(_focusedKey, key, StringComparison.Ordinal);
            el.SetStyleOverride("color", active ? fgCss : secCss);
        }
    }

    private void EnsureAnimRunning()
    {
        if (_unmounted || _animTimer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastAnimClock = Root.Clock.Now;
        _animTimer = Root.Clock.Schedule(s_frameInterval, OnAnimTick);
    }

    private void StopAnimTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _lastAnimClock = null;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (_unmounted || Root?.Clock is null)
        {
            return;
        }

        var now = Root.Clock.Now;
        double dt = _lastAnimClock.HasValue
            ? Math.Clamp((now - _lastAnimClock.Value).TotalSeconds, 0.001, 0.050)
            : 0.016;
        _lastAnimClock = now;

        bool moving = _anim.Step(dt, EffectiveMotionLevel);
        ApplyAnimVisuals();

        // Keep surface synced if bar width changed smoothly during compact/brand reveal spring
        if (_openKey.Peek() is null && !_searchOpen.Peek() && _barRef.Current is { } barEl)
        {
            var barRect = barEl.GetBoundingClientRect();
            if (barRect.Width > 10f && Math.Abs(barRect.Width - _anim.TargetSurfaceWidth) > 0.8)
            {
                _anim.MoveSurface(barRect.Width, _anim.CurrentBarHeight, _anim.CurrentBarHeight * 0.5, EffectiveMotionLevel, animate: false);
                ApplySurfaceStageStyles();
            }
        }

        if (moving)
        {
            _animTimer = Root.Clock.Schedule(s_frameInterval, OnAnimTick);
        }
        else
        {
            _lastAnimClock = null;
        }
    }

    private void ApplyAnimVisuals()
    {
        ApplySurfaceStageStyles();

        // Compact bar metrics (zero DOM rebuilds)
        double barH = _anim.CurrentBarHeight;
        double itemH = _anim.CurrentItemHeight;
        double itemPadX = _anim.CurrentItemPaddingX;
        double actionPadX = _anim.CurrentActionPaddingX;
        double markScale = _anim.CurrentBrandMarkScale;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("height", FormattableString.Invariant($"{barH:0.##}px"));
        }
        if (_barRef.Current is { } barEl)
        {
            barEl.SetStyleOverride("height", FormattableString.Invariant($"{barH:0.##}px"));
        }
        if (_searchBarRef.Current is { } sbEl)
        {
            sbEl.SetStyleOverride("height", FormattableString.Invariant($"{barH:0.##}px"));
        }
        if (_brandBtnRef.Current is { } brandBtnEl)
        {
            brandBtnEl.SetStyleOverride("height", FormattableString.Invariant($"{itemH:0.##}px"));
        }
        if (_brandMarkRef.Current is { } markEl)
        {
            markEl.SetStyleOverride("transform", Math.Abs(markScale - 1.0) > 0.001
                ? FormattableString.Invariant($"scale({markScale:0.####})")
                : null);
        }
        if (_brandNameWrapRef.Current is { } nameWrapEl)
        {
            double amt = Math.Clamp(_anim.BrandRevealAmount, 0.0, 1.0);
            double op = Math.Clamp(_anim.BrandRevealOpacity, 0.0, 1.0);
            if (_naturalBrandNameWidth > 1.0)
            {
                nameWrapEl.SetStyleOverride("max-width", FormattableString.Invariant($"{_naturalBrandNameWidth * amt:0.##}px"));
            }
            else if (amt < 0.001)
            {
                nameWrapEl.SetStyleOverride("max-width", "0px");
            }
            else
            {
                nameWrapEl.SetStyleOverride("max-width", "none");
            }
            // Explicit rest values: a rebuild while the name is folded away bakes max-width 0 and opacity 0 into the node.
            nameWrapEl.SetStyleOverride("opacity", op < 0.999 ? op.ToString("0.###", CultureInfo.InvariantCulture) : "1");
        }

        // Triggers height, padding, and chevron angles
        string itemHCss = FormattableString.Invariant($"{itemH:0.##}px");
        string itemPadCss = FormattableString.Invariant($"{itemPadX:0.##}px");
        for (int i = 0; i < _triggerRefs.Count; i++)
        {
            if (_triggerRefs[i].Current is { } trigEl)
            {
                trigEl.SetStyleOverride("height", itemHCss);
                trigEl.SetStyleOverride("padding-left", itemPadCss);
                trigEl.SetStyleOverride("padding-right", itemPadCss);
            }
            if (i < _chevronRefs.Count && _chevronRefs[i].Current is { } chevEl)
            {
                double deg = _anim.GetTriggerChevronAngle(i);
                chevEl.SetStyleOverride("transform", Math.Abs(deg) > 0.1
                    ? FormattableString.Invariant($"rotate({deg:0.##}deg)")
                    : null);
            }
        }
        if (_menuTriggerRef.Current is { } menuTrigEl)
        {
            menuTrigEl.SetStyleOverride("height", itemHCss);
            menuTrigEl.SetStyleOverride("padding-left", itemPadCss);
            menuTrigEl.SetStyleOverride("padding-right", itemPadCss);
        }
        if (_menuChevronRef.Current is { } menuChevEl)
        {
            double deg = _anim.MenuChevronAngle;
            menuChevEl.SetStyleOverride("transform", Math.Abs(deg) > 0.1
                ? FormattableString.Invariant($"rotate({deg:0.##}deg)")
                : null);
        }

        // Search, Close, and Action buttons size & press scales
        if (_searchBtnRef.Current is { } sBtnEl)
        {
            sBtnEl.SetStyleOverride("width", itemHCss);
            sBtnEl.SetStyleOverride("height", itemHCss);
            sBtnEl.SetStyleOverride("transform", Math.Abs(_anim.SearchPressScale - 1.0) > 0.0008
                ? FormattableString.Invariant($"scale({_anim.SearchPressScale:0.####})")
                : null);
        }
        if (_closeSearchBtnRef.Current is { } cBtnEl)
        {
            cBtnEl.SetStyleOverride("width", itemHCss);
            cBtnEl.SetStyleOverride("height", itemHCss);
            cBtnEl.SetStyleOverride("transform", Math.Abs(_anim.ClosePressScale - 1.0) > 0.0008
                ? FormattableString.Invariant($"scale({_anim.ClosePressScale:0.####})")
                : null);
        }
        if (_actionBtnRef.Current is { } aBtnEl)
        {
            aBtnEl.SetStyleOverride("height", itemHCss);
            string aPadCss = FormattableString.Invariant($"{actionPadX:0.##}px");
            aBtnEl.SetStyleOverride("padding-left", aPadCss);
            aBtnEl.SetStyleOverride("padding-right", aPadCss);
            aBtnEl.SetStyleOverride("transform", Math.Abs(_anim.ActionPressScale - 1.0) > 0.0008
                ? FormattableString.Invariant($"scale({_anim.ActionPressScale:0.####})")
                : null);
        }

        // Bar & SearchBar scaling crossfade layers
        ApplyLayerAnim(_barLayerRef.Current, _barRef.Current, _anim.BarLayer, topPx: null);
        ApplyLayerAnim(_searchBarLayerRef.Current, _searchBarRef.Current, _anim.SearchBarLayer, topPx: null);

        // Panel faces & Menu & Search face (directional slide / drop / lift + opacity + blur)
        foreach (var kv in _panelFaceRefs)
        {
            if (_anim.TryGetPanelFace(kv.Key, out var fAnim) && fAnim is not null)
            {
                var wrapper = kv.Value.Current;
                var inner = wrapper is { Children.Count: > 0 } ? wrapper.Children[0] : null;
                ApplyLayerAnim(wrapper, inner, fAnim, topPx: barH);
            }
        }
        {
            var mw = _menuFaceRef.Current;
            var mi = mw is { Children.Count: > 0 } ? mw.Children[0] : null;
            ApplyLayerAnim(mw, mi, _anim.MenuFaceLayer, topPx: barH);
        }
        {
            var sw = _searchFaceRef.Current;
            var si = sw is { Children.Count: > 0 } ? sw.Children[0] : null;
            ApplyLayerAnim(sw, si, _anim.SearchFaceLayer, topPx: barH);
        }

        InvalidateSurfacePaint();
        InvalidateHighlightPaint();
    }

    private void ApplySurfaceStageStyles()
    {
        double w = Math.Max(1.0, _anim.SurfaceWidth);
        double h = Math.Max(1.0, _anim.SurfaceHeight);
        double r = Math.Min(_anim.SurfaceRadius, Math.Min(w, h) * 0.5);

        if (_stageRef.Current is { } stageEl)
        {
            stageEl.SetStyleOverride("width", FormattableString.Invariant($"{w:0.##}px"));
            stageEl.SetStyleOverride("height", FormattableString.Invariant($"{h:0.##}px"));
        }
        if (_clipRef.Current is { } clipEl)
        {
            clipEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{r:0.##}px"));
        }
    }

    private static void ApplyLayerAnim(Element? wrapperEl, Element? contentEl, MorphNavLayerAnim layer, double? topPx)
    {
        if (wrapperEl is null) return;
        if (topPx.HasValue)
        {
            wrapperEl.SetStyleOverride("top", FormattableString.Invariant($"{topPx.Value:0.##}px"));
        }

        if (!layer.IsVisible)
        {
            wrapperEl.SetStyleOverride("visibility", "hidden");
            wrapperEl.SetStyleOverride("opacity", "0");
            if (contentEl is not null)
            {
                contentEl.SetStyleOverride("pointer-events", "none");
                contentEl.SetStyleOverride("transform", null);
                contentEl.SetStyleOverride("filter", null);
            }
            return;
        }

        wrapperEl.SetStyleOverride("visibility", "visible");
        double op = Math.Clamp(layer.Opacity, 0.0, 1.0);
        wrapperEl.SetStyleOverride("opacity", op < 0.999 ? op.ToString("0.###", CultureInfo.InvariantCulture) : null);

        if (contentEl is not null)
        {
            contentEl.SetStyleOverride("pointer-events", layer.IsHitTestVisible ? "auto" : "none");

            if (layer.Scales)
            {
                contentEl.SetStyleOverride("transform", Math.Abs(layer.Scale - 1.0) > 0.0008
                    ? FormattableString.Invariant($"scale({layer.Scale:0.####})")
                    : null);
            }
            else
            {
                bool hasX = Math.Abs(layer.OffsetX) > 0.05;
                bool hasY = Math.Abs(layer.OffsetY) > 0.05;
                if (hasX && hasY)
                {
                    contentEl.SetStyleOverride("transform", FormattableString.Invariant($"translate({layer.OffsetX:0.##}px, {layer.OffsetY:0.##}px)"));
                }
                else if (hasX)
                {
                    contentEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({layer.OffsetX:0.##}px)"));
                }
                else if (hasY)
                {
                    contentEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({layer.OffsetY:0.##}px)"));
                }
                else
                {
                    contentEl.SetStyleOverride("transform", null);
                }
            }

            contentEl.SetStyleOverride("filter", layer.Blur > 0.05
                ? FormattableString.Invariant($"blur({layer.Blur:0.##}px)")
                : null);
        }
    }

    private void ApplyPendingFocus()
    {
        if (_pendingFocusSearch)
        {
            _pendingFocusSearch = false;
            _searchInputRef.Current?.Focus();
        }
        else if (_pendingFocusSearchBtn)
        {
            _pendingFocusSearchBtn = false;
            _searchBtnRef.Current?.Focus();
        }
        else if (_pendingFocusFirstInPanel)
        {
            _pendingFocusFirstInPanel = false;
            if (_openKey.Peek() is { } key && FaceElementFor(key) is { } faceEl)
            {
                var btns = CollectButtons(faceEl);
                if (btns.Count > 0)
                {
                    btns[0].Focus();
                }
            }
        }
        else if (_pendingFocusReturnTrigger)
        {
            _pendingFocusReturnTrigger = false;
            if (_returnFocusTriggerKey is { } rKey)
            {
                TriggerElementFor(rKey)?.Focus();
                _returnFocusTriggerKey = null;
            }
        }
    }

    // ────────────────────────── DrawingSurface Callbacks ──────────────────────────

    private void PaintSurfaceLayer(DrawingSurfacePaintContext ctx)
    {
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        var tokens = ArcThemeManager.PeekTokens();
        var pal = MorphNavTokens.ResolvePalette(tokens, ReduceTransparency);

        // Compute max visible face opacity for the inset hairline divider under the bar
        double divOp = _anim.SearchFaceLayer.Opacity;
        if (_anim.MenuFaceLayer.Opacity > divOp) divOp = _anim.MenuFaceLayer.Opacity;
        foreach (var kv in _panelFaceRefs)
        {
            if (_anim.TryGetPanelFace(kv.Key, out var f) && f is not null && f.Opacity > divOp)
            {
                divOp = f.Opacity;
            }
        }

        MorphNavPainter.PaintSurface(
            ctx.DrawingContext,
            rect,
            (float)_anim.SurfaceRadius,
            pal.SurfaceColor,
            pal.EdgeColor,
            (float)_anim.ShadowElevation,
            tokens.IsDark,
            dividerY: (float)_anim.CurrentBarHeight,
            dividerOpacity: (float)divOp,
            dividerColor: pal.DividerColor);
    }

    private void PaintHighlightLayer(DrawingSurfacePaintContext ctx)
    {
        if (_anim.HighlightOpacity <= 0.002 || _anim.HighlightW <= 0.5 || _anim.HighlightH <= 0.5)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        var pal = MorphNavTokens.ResolvePalette(tokens, ReduceTransparency);
        var rect = new Rect(
            (float)_anim.HighlightX,
            (float)_anim.HighlightY,
            (float)_anim.HighlightW,
            (float)_anim.HighlightH);
        MorphNavPainter.PaintGlidingHighlight(
            ctx.DrawingContext,
            rect,
            (float)_anim.HighlightOpacity,
            pal.HighlightColor);
    }

    private void InvalidateSurfacePaint() => (_surfacePaintRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateHighlightPaint() => (_highlightPaintRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ────────────────────────── Lookup Helpers ──────────────────────────

    private MorphNavLayerAnim? FaceAnimFor(string key)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            return _anim.MenuFaceLayer;
        }
        return _anim.GetOrCreatePanelFace(key);
    }

    private Element? FaceElementFor(string key)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            return _menuFaceRef.Current;
        }
        return _panelFaceRefs.TryGetValue(key, out var r) ? r.Current : null;
    }

    private Element? TriggerElementFor(string key)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            return _menuTriggerRef.Current;
        }
        var items = EffectiveItems();
        for (int i = 0; i < items.Count && i < _triggerRefs.Count; i++)
        {
            if (string.Equals(ItemKey(items[i], i), key, StringComparison.Ordinal))
            {
                return _triggerRefs[i].Current;
            }
        }
        return null;
    }

    private int IndexOfKey(string key)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            return -1;
        }
        var items = EffectiveItems();
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(ItemKey(items[i], i), key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void SetChevronOpenForKey(string key, bool open, ArcMotionLevel motion)
    {
        if (string.Equals(key, MenuFaceKey, StringComparison.Ordinal))
        {
            _anim.SetMenuOpen(open, motion);
            return;
        }
        int idx = IndexOfKey(key);
        if (idx >= 0)
        {
            _anim.SetTriggerOpen(idx, open, motion);
        }
    }

    private bool TryGetFocusedTriggerIndex(
        Element focused,
        out int index,
        out List<(string Key, bool HasPanel, Element Element)> triggers)
    {
        triggers = new List<(string, bool, Element)>();
        index = -1;
        if (IsCollapsed)
        {
            if (_menuTriggerRef.Current is { } mEl)
            {
                triggers.Add((MenuFaceKey, true, mEl));
                if (ReferenceEquals(focused, mEl)) index = 0;
            }
            return index >= 0;
        }

        var items = EffectiveItems();
        for (int i = 0; i < items.Count && i < _triggerRefs.Count; i++)
        {
            if (_triggerRefs[i].Current is not { } el) continue;
            string key = ItemKey(items[i], i);
            int curPos = triggers.Count;
            triggers.Add((key, items[i].HasPanel, el));
            if (ReferenceEquals(focused, el))
            {
                index = curPos;
            }
        }
        return index >= 0;
    }

    private static List<Element> CollectButtons(Element root)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.Tag, "button", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }

    private static bool IsInsideElement(Element? target, Element? ancestor)
    {
        if (target is null || ancestor is null) return false;
        for (Element? cur = target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
        }
        return false;
    }

    private static void EnsureRefCount(List<Ref<Element>> list, int count)
    {
        while (list.Count < count) list.Add(new Ref<Element>());
        while (list.Count > count) list.RemoveAt(list.Count - 1);
    }

    private static AwAUI.UI.Svg StyledGlyph(SvgDocument doc, double sizePx, string? colorCss = null)
    {
        var svg = ArcSpecialParts.Glyph(doc, "shrink-0 pointer-events-none");
        svg.Style = colorCss is not null
            ? FormattableString.Invariant($"width:{sizePx:0.##}px;height:{sizePx:0.##}px;color:{colorCss};")
            : FormattableString.Invariant($"width:{sizePx:0.##}px;height:{sizePx:0.##}px;");
        return svg;
    }
}
