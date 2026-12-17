// Ported from Arc's free site-header block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="SiteHeader"/>.</summary>
public enum SiteHeaderVariant
{
    /// <summary>Left brand, nav items with spring-height mega panels and gliding hover/active indicators, right actions.</summary>
    Mega,
    /// <summary>Left brand, flat navigation links with gliding hover pill and active underline, right actions.</summary>
    Simple,
    /// <summary>Three-column grid with centered pill navigation container and morphing active pill.</summary>
    Centered,
}

/// <summary>Origin of a navigation activation inside <see cref="SiteHeader"/>.</summary>
public enum SiteHeaderNavigationKind
{
    Item,
    PanelLink,
    Feature,
    Brand,
    PrimaryAction,
    SecondaryAction,
}

/// <summary>Navigation event payload emitted by <see cref="SiteHeader"/>.</summary>
public sealed record SiteHeaderNavigateEventArgs(
    string Label,
    string? Href,
    string? Section,
    SiteHeaderNavigationKind Kind);

/// <summary>A destination link inside a <see cref="SiteHeader"/> mega panel or mobile sheet.</summary>
public sealed record SiteHeaderLink(
    string Label,
    string Description,
    SvgDocument? Icon = null,
    string? Href = null);

/// <summary>Featured highlight card inside a <see cref="SiteHeader"/> mega panel.</summary>
public sealed record SiteHeaderFeature(
    string Title,
    string Description,
    string? Href = null,
    bool ShowFacadeArtwork = true);

/// <summary>A top-level navigation item of <see cref="SiteHeader"/>.</summary>
public sealed record SiteHeaderItem(
    string Value,
    string Label,
    string? Href = null,
    IReadOnlyList<SiteHeaderLink>? Links = null,
    SiteHeaderFeature? Feature = null);

/// <summary>Legacy mega-menu destination descriptor kept for backwards compatibility.</summary>
public sealed record HeaderMegaItem(string Title, string Description, SvgDocument Icon, string? Badge = null);

/// <summary>
/// Faithful marketing site header matching official <c>uiarc.dev/components/blocks/site-header</c>:
/// <see cref="SiteHeaderVariant.Mega"/>, <see cref="SiteHeaderVariant.Simple"/>, and <see cref="SiteHeaderVariant.Centered"/>
/// layouts, scroll-hysteresis solid background transition, spring-gliding hover pill (<c>GLIDE 0.30s</c>),
/// morphing active indicator (<c>MORPH 0.42s</c>), spring-height mega panel (<c>GROW 0.44s</c> / <c>SHRINK 0.34s</c>)
/// with 70ms hover intent &amp; 180ms leave grace and directional horizontal face slide (<c>SLIDE 0.40s</c>),
/// featured 16:10 facade card, and responsive collapsible mobile sheet with staggered rows.
/// </summary>
public sealed partial class SiteHeader : Component
{
    private const double HoverIntentSeconds = 0.070;
    private const double LeaveGraceSeconds = 0.180;
    private const double PanelSlideDistance = 36.0;

    private readonly State<string?> _current = new((string?)"product");
    private readonly State<string?> _openItem = new((string?)null);
    private readonly State<bool> _menuOpen = new(false);
    private readonly State<string?> _expandedSheetGroup = new((string?)null);
    private readonly State<bool> _isScrolled = new(false);

    // Zero-rebuild spring channels & hover transforms driven via SetStyleOverride
    private readonly Ref<Element> _navListRef = new();
    private readonly Ref<Element> _hoverPillRef = new();
    private readonly Ref<Element> _activeIndRef = new();
    private readonly Ref<Element> _panelShellRef = new();
    private readonly Ref<Element> _panelFaceRef = new();
    private readonly Ref<Element> _sheetShellRef = new();
    private readonly Ref<Element> _featureFacadeRef = new();
    private readonly Ref<Element> _featureArrowRef = new();
    private readonly List<Ref<Element>> _itemRefs = new(8);

    private SiteSpringChannel _hoverX = new(0, 0.25, 1.0);
    private SiteSpringChannel _hoverW = new(0, 0.25, 1.0);
    private SiteSpringChannel _hoverAlpha = new(0, 0.01, 0.05);
    private bool _hoverPlaced;
    private int _hoveredIndex = -1;

    private SiteSpringChannel _activeX = new(0, 0.25, 1.0);
    private SiteSpringChannel _activeW = new(0, 0.25, 1.0);
    private bool _activePlaced;

    private SiteSpringChannel _panelHeight = new(0, 0.4, 2.0);
    private SiteSpringChannel _panelAlpha = new(0, 0.01, 0.05);
    private SiteSpringChannel _panelY = new(-6, 0.15, 0.8);
    private SiteSpringChannel _faceSlideX = new(0, 0.25, 1.2);
    private SiteSpringChannel _faceAlpha = new(1, 0.01, 0.05);
    private int _lastOpenIndex = -1;

    private SiteSpringChannel _sheetAlpha = new(0, 0.01, 0.05);

    private double _intentTimer = -1;
    private string? _pendingHoverItem;
    private double _leaveTimer = -1;
    private bool _pointerInHeader;

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;
    private bool _currentInitialized;

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public SiteHeaderVariant Variant { get; set; } = SiteHeaderVariant.Mega;
    public string BrandName { get; set; } = "Arc";
    public string? BrandHref { get; set; }
    public IReadOnlyList<SiteHeaderItem>? Items { get; set; }
    public string? InitialCurrent { get; set; }
    public string PrimaryActionLabel { get; set; } = "Get Arc";
    public string? PrimaryActionHref { get; set; }
    public bool IsPrimaryActionVisible { get; set; } = true;
    public string SecondaryActionLabel { get; set; } = "Sign in";
    public string? SecondaryActionHref { get; set; }
    public bool IsSecondaryActionVisible { get; set; } = true;
    public bool IsSticky { get; set; } = true;
    public double ScrollThreshold { get; set; } = 8.0;
    public bool CompactLayout { get; set; }
    public bool ShowShadowWhenSolid { get; set; } = true;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SiteHeaderNavigateEventArgs>? OnNavigate { get; set; }
    public Action<string?>? OnCurrentChange { get; set; }
    public Action<SiteHeader>? OnReady { get; set; }

    /// <summary>Legacy alias for <see cref="PrimaryActionLabel"/>.</summary>
    public string? PrimaryCta { get; set; }

    private string EffectivePrimaryActionLabel => PrimaryCta ?? PrimaryActionLabel;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string? Current => _current.Peek();
    public string? OpenItemValue => _openItem.Peek();
    public bool IsMenuOpen => _menuOpen.Peek();
    public bool IsScrolled => _isScrolled.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    private IReadOnlyList<SiteHeaderItem> EffectiveItems() =>
        Items is { Count: > 0 } custom ? custom : DefaultItems;

    /// <summary>Updates scroll offset with official hysteresis (<c>y &gt; threshold</c> solid, <c>y &lt;= threshold/2</c> clear).</summary>
    public void UpdateScrollOffset(double scrollY)
    {
        bool was = _isScrolled.Peek();
        bool next = was ? scrollY > ScrollThreshold * 0.5 : scrollY > ScrollThreshold;
        if (next != was) _isScrolled.Value = next;
    }

    public void SetCurrent(string? value)
    {
        if (string.Equals(_current.Peek(), value, StringComparison.Ordinal)) return;
        _current.Value = value;
        OnCurrentChange?.Invoke(value);
        SyncActiveIndicator(animate: Animates);
    }

    public void OpenPanel(string value)
    {
        if (Variant != SiteHeaderVariant.Mega || CompactLayout) return;
        var items = EffectiveItems();
        int idx = FindItemIndex(items, value);
        if (idx < 0 || items[idx].Links is not { Count: > 0 }) return;

        CancelTimers();
        string? prev = _openItem.Peek();
        int prevIdx = prev is not null ? FindItemIndex(items, prev) : -1;
        int dir = prevIdx >= 0 && prevIdx != idx ? Math.Sign(idx - prevIdx) : 0;

        bool wasClosed = prev is null;
        _openItem.Value = items[idx].Value;
        _lastOpenIndex = idx;

        double targetH = EstimatePanelHeight(items[idx]);
        if (wasClosed)
        {
            _panelHeight.Jump(targetH);
            _panelAlpha.Jump(0);
            _panelY.Jump(-6);
            _panelAlpha.SpringTo(1, SiteMotion.Grow, Animates);
            _panelY.SpringTo(0, SiteMotion.Grow, Animates);
            _faceSlideX.Jump(0);
            _faceAlpha.Jump(Animates ? 0 : 1);
            _faceAlpha.SpringTo(1, SiteMotion.Slide, Animates);
        }
        else
        {
            var spec = targetH >= _panelHeight.Value ? SiteMotion.Grow : SiteMotion.Shrink;
            _panelHeight.SpringTo(targetH, spec, Animates);
            _panelAlpha.SpringTo(1, SiteMotion.Grow, Animates);
            _panelY.SpringTo(0, SiteMotion.Grow, Animates);
            if (dir != 0 && Animates)
            {
                _faceSlideX.Jump(dir * PanelSlideDistance);
                _faceSlideX.SpringTo(0, SiteMotion.Slide, true);
                _faceAlpha.Jump(0.25);
                _faceAlpha.SpringTo(1, SiteMotion.Slide, true);
            }
            else
            {
                _faceSlideX.Jump(0);
                _faceAlpha.Jump(1);
            }
        }
        StartOrApplyMotion();
    }

    public void ClosePanel()
    {
        CancelTimers();
        if (_openItem.Peek() is null) return;
        _openItem.Value = null;
        _lastOpenIndex = -1;
        _panelAlpha.Jump(0);
        _panelHeight.Jump(0);
        _panelY.Jump(-4);
    }

    public void ToggleMenu()
    {
        bool next = !_menuOpen.Peek();
        _menuOpen.Value = next;
        if (next)
        {
            _openItem.Value = null;
            _sheetAlpha.Jump(Animates ? 0 : 1);
            _sheetAlpha.SpringTo(1, SiteMotion.Grow, Animates);
            StartOrApplyMotion();
        }
        else
        {
            _expandedSheetGroup.Value = null;
            _sheetAlpha.Jump(0);
        }
    }

    public void CloseMenu()
    {
        if (!_menuOpen.Peek()) return;
        _menuOpen.Value = false;
        _expandedSheetGroup.Value = null;
        _sheetAlpha.Jump(0);
    }

    protected override void OnMount()
    {
        base.OnMount();
        if (!_currentInitialized)
        {
            _currentInitialized = true;
            if (InitialCurrent is not null) _current.Value = InitialCurrent;
        }
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void CancelTimers()
    {
        _intentTimer = -1;
        _pendingHoverItem = null;
        _leaveTimer = -1;
    }

    private static int FindItemIndex(IReadOnlyList<SiteHeaderItem> items, string? value)
    {
        if (string.IsNullOrEmpty(value)) return -1;
        for (int i = 0; i < items.Count; i++)
            if (string.Equals(items[i].Value, value, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    private static double EstimatePanelHeight(SiteHeaderItem item)
    {
        int linkCount = item.Links?.Count ?? 0;
        int rows = (linkCount + 1) / 2;
        double linkH = rows * 76.0 + Math.Max(0, rows - 1) * 4.0 + 24.0;
        double featureH = item.Feature is not null ? 248.0 : 0.0;
        return Math.Max(linkH, featureH);
    }

    private void OnNavItemHoverEnter(int index, SiteHeaderItem item)
    {
        _pointerInHeader = true;
        _leaveTimer = -1;
        _hoveredIndex = index;

        if (Variant != SiteHeaderVariant.Centered)
        {
            MoveHoverPillTo(index, animate: _hoverPlaced && Animates);
        }

        if (Variant == SiteHeaderVariant.Mega && !CompactLayout)
        {
            bool hasLinks = item.Links is { Count: > 0 };
            if (hasLinks)
            {
                if (_openItem.Peek() is not null)
                {
                    if (!string.Equals(_openItem.Peek(), item.Value, StringComparison.Ordinal))
                        OpenPanel(item.Value);
                }
                else
                {
                    _pendingHoverItem = item.Value;
                    _intentTimer = HoverIntentSeconds;
                    EnsureAnimationLoop();
                }
            }
            else if (_openItem.Peek() is not null)
            {
                _pendingHoverItem = null;
                _intentTimer = -1;
                _leaveTimer = LeaveGraceSeconds;
                EnsureAnimationLoop();
            }
        }
    }

    private void OnNavListLeave()
    {
        _hoveredIndex = -1;
        _hoverAlpha.SpringTo(0, SiteMotion.Snappy, Animates);
        StartOrApplyMotion();
    }

    private void OnHeaderPointerEnter()
    {
        _pointerInHeader = true;
        _leaveTimer = -1;
    }

    private void OnHeaderPointerLeave()
    {
        _pointerInHeader = false;
        _intentTimer = -1;
        _pendingHoverItem = null;
        if (_openItem.Peek() is not null)
        {
            _leaveTimer = LeaveGraceSeconds;
            EnsureAnimationLoop();
        }
    }

    private void MoveHoverPillTo(int index, bool animate)
    {
        if (TryGetItemBounds(index, out double x, out double w))
        {
            if (!_hoverPlaced)
            {
                _hoverX.Jump(x);
                _hoverW.Jump(w);
                _hoverPlaced = true;
            }
            else
            {
                _hoverX.SpringTo(x, SiteMotion.Glide, animate);
                _hoverW.SpringTo(w, SiteMotion.Glide, animate);
            }
            _hoverAlpha.SpringTo(1, SiteMotion.Snappy, animate);
            StartOrApplyMotion();
        }
    }

    private void SyncActiveIndicator(bool animate)
    {
        var items = EffectiveItems();
        int idx = FindItemIndex(items, _current.Peek());
        if (idx < 0) return;

        if (TryGetItemBounds(idx, out double x, out double w))
        {
            bool hasChevron = Variant == SiteHeaderVariant.Mega && items[idx].Links is { Count: > 0 };
            double tx = Variant == SiteHeaderVariant.Centered ? x : x + 12.0;
            double tw = Variant == SiteHeaderVariant.Centered ? w : Math.Max(12.0, w - (hasChevron ? 30.0 : 24.0));
            if (!_activePlaced)
            {
                _activeX.Jump(tx);
                _activeW.Jump(tw);
                _activePlaced = true;
            }
            else
            {
                _activeX.SpringTo(tx, SiteMotion.Morph, animate);
                _activeW.SpringTo(tw, SiteMotion.Morph, animate);
            }
            StartOrApplyMotion();
        }
    }

    private bool TryGetItemBounds(int index, out double x, out double w)
    {
        x = 0; w = 0;
        if ((uint)index >= (uint)_itemRefs.Count) return false;
        var navEl = _navListRef.Current;
        var itemEl = _itemRefs[index].Current;
        if (navEl is null || itemEl is null) return false;
        var nr = navEl.GetBoundingClientRect();
        var ir = itemEl.GetBoundingClientRect();
        if (ir.Width <= 1f) return false;
        x = ir.Left - nr.Left;
        w = ir.Width;
        return true;
    }

    private void StartOrApplyMotion()
    {
        ApplyStyleOverrides();
        if (Animates && HasPendingMotion()) EnsureAnimationLoop();
    }

    private bool HasPendingMotion() =>
        _hoverX.IsMoving || _hoverW.IsMoving || _hoverAlpha.IsMoving
        || _activeX.IsMoving || _activeW.IsMoving
        || _panelHeight.IsMoving || _panelAlpha.IsMoving || _panelY.IsMoving
        || _faceSlideX.IsMoving || _faceAlpha.IsMoving
        || _sheetAlpha.IsMoving
        || _intentTimer >= 0 || _leaveTimer >= 0;

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { ApplyStyleOverrides(); return; }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(SiteMotion.FrameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        const double dt = 1.0 / 60.0;
        if (_intentTimer >= 0)
        {
            _intentTimer -= dt;
            if (_intentTimer <= 0)
            {
                string? target = _pendingHoverItem;
                _intentTimer = -1;
                _pendingHoverItem = null;
                if (target is not null && _pointerInHeader) OpenPanel(target);
            }
        }
        if (_leaveTimer >= 0)
        {
            _leaveTimer -= dt;
            if (_leaveTimer <= 0)
            {
                _leaveTimer = -1;
                if (!_pointerInHeader || _hoveredIndex >= 0) ClosePanel();
            }
        }

        bool hoverXMoved = _hoverX.Step(dt);
        bool hoverWMoved = _hoverW.Step(dt);
        bool hoverAMoved = _hoverAlpha.Step(dt);
        bool activeXMoved = _activeX.Step(dt);
        bool activeWMoved = _activeW.Step(dt);
        bool panelHMoved = _panelHeight.Step(dt);
        bool panelAMoved = _panelAlpha.Step(dt);
        bool panelYMoved = _panelY.Step(dt);
        bool faceXMoved = _faceSlideX.Step(dt);
        bool faceAMoved = _faceAlpha.Step(dt);
        bool sheetAMoved = _sheetAlpha.Step(dt);

        bool moving = hoverXMoved || hoverWMoved || hoverAMoved
            || activeXMoved || activeWMoved
            || panelHMoved || panelAMoved || panelYMoved
            || faceXMoved || faceAMoved || sheetAMoved;

        if (_hoverAlpha.Value <= 0.01 && _hoveredIndex < 0) _hoverPlaced = false;

        if (moving)
        {
            ApplyStyleOverrides(
                hoverXMoved, hoverWMoved, hoverAMoved,
                activeXMoved, activeWMoved,
                panelHMoved, panelAMoved, panelYMoved,
                faceXMoved, faceAMoved, sheetAMoved);
        }
        if (moving || _intentTimer >= 0 || _leaveTimer >= 0) EnsureAnimationLoop();
    }

    private void ApplyStyleOverrides(
        bool hoverX = true, bool hoverW = true, bool hoverA = true,
        bool activeX = true, bool activeW = true,
        bool panelH = true, bool panelA = true, bool panelY = true,
        bool faceX = true, bool faceA = true, bool sheetA = true)
    {
        if ((hoverX || hoverW || hoverA) && _hoverPillRef.Current is { } hp)
        {
            if (hoverX) hp.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"translate3d({_hoverX.Value:0.##}px, 0, 0)"));
            if (hoverW) hp.SetStyleOverride("width", string.Create(CultureInfo.InvariantCulture, $"{_hoverW.Value:0.##}px"));
            if (hoverA) hp.SetStyleOverride("opacity", string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_hoverAlpha.Value, 0, 1):0.###}"));
        }
        if ((activeX || activeW) && _activeIndRef.Current is { } ai && _activePlaced)
        {
            if (activeX) ai.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"translate3d({_activeX.Value:0.##}px, 0, 0)"));
            if (activeW) ai.SetStyleOverride("width", string.Create(CultureInfo.InvariantCulture, $"{_activeW.Value:0.##}px"));
            ai.SetStyleOverride("opacity", "1");
        }
        if ((panelH || panelA || panelY) && _panelShellRef.Current is { } ps)
        {
            if (panelH) ps.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0, _panelHeight.Value):0.##}px"));
            if (panelA) ps.SetStyleOverride("opacity", string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_panelAlpha.Value, 0, 1):0.###}"));
            if (panelY) ps.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"translate3d(0, {_panelY.Value:0.##}px, 0)"));
        }
        if ((faceX || faceA) && _panelFaceRef.Current is { } pf)
        {
            if (faceX) pf.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"translate3d({_faceSlideX.Value:0.##}px, 0, 0)"));
            if (faceA) pf.SetStyleOverride("opacity", string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_faceAlpha.Value, 0, 1):0.###}"));
        }
        if (sheetA && _sheetShellRef.Current is { } ss)
        {
            ss.SetStyleOverride("opacity", string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_sheetAlpha.Value, 0, 1):0.###}"));
        }
    }

    private void SetFeatureHover(bool hovered)
    {
        _featureFacadeRef.Current?.SetStyleOverride("transform", hovered ? "scale(1.03)" : "scale(1)");
        _featureArrowRef.Current?.SetStyleOverride("transform", hovered ? "translate3d(2px, 0, 0)" : "translate3d(0, 0, 0)");
    }

    private void InvokeNavigate(string label, string? href, string? section, SiteHeaderNavigationKind kind)
    {
        if (!string.IsNullOrEmpty(section))
        {
            SetCurrent(section);
        }
        ClosePanel();
        CloseMenu();
        OnNavigate?.Invoke(new SiteHeaderNavigateEventArgs(label, href, section, kind));
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_openItem.Peek() is not null) { ClosePanel(); e.PreventDefault(); }
            else if (_menuOpen.Peek()) { CloseMenu(); e.PreventDefault(); }
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        var items = EffectiveItems();
        while (_itemRefs.Count < items.Count) _itemRefs.Add(new Ref<Element>());

        string? current = _current.Value;
        string? openVal = Variant == SiteHeaderVariant.Mega && !CompactLayout ? _openItem.Value : null;
        bool menuOpen = CompactLayout && _menuOpen.Value;
        bool isSolid = _isScrolled.Value || openVal is not null || menuOpen;
        bool centered = Variant == SiteHeaderVariant.Centered && !CompactLayout;

        UseEffect(() =>
        {
            SyncActiveIndicator(animate: false);
            ApplyStyleOverrides();
            return null;
        }, Variant, current, CompactLayout);

        // Brand button (Arc arch mark 22x22 + name)
        var brandBtn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-2 rounded-[12px] py-2 pr-2 text-[15px] font-medium text-foreground cursor-pointer hover:opacity-85 transition-opacity shrink-0",
            OnClick = _ => InvokeNavigate(BrandName, BrandHref, null, SiteHeaderNavigationKind.Brand),
            Children =
            [
                BlockParts.Glyph(SiteArtwork.ArcMarkSvg, "size-[22px] text-foreground shrink-0"),
                new UIText(BrandName) { Class = "tracking-tight font-medium text-foreground" },
            ],
        };
        brandBtn.Attributes["type"] = "button";

        // Desktop nav items
        var navChildren = new NodeList();
        if (!CompactLayout)
        {
            if (!centered)
            {
                // Gliding hover pill behind nav items
                navChildren.Add(new Div
                {
                    Ref = _hoverPillRef,
                    Class = "pointer-events-none absolute top-0 left-0 h-9 rounded-[12px] bg-surface-muted",
                    Style = "opacity: 0; width: 0px;",
                });
            }

            // Active indicator (bottom accent line for Mega/Simple, white pill for Centered)
            int curIdx = FindItemIndex(items, current);
            navChildren.Add(new Div
            {
                Ref = _activeIndRef,
                Class = centered
                    ? "pointer-events-none absolute top-[3px] bottom-[3px] left-0 rounded-full border border-border bg-surface shadow-resting"
                    : "pointer-events-none absolute bottom-1 left-0 h-[2px] rounded-full bg-accent",
                Style = curIdx >= 0 && _activePlaced
                    ? string.Create(CultureInfo.InvariantCulture, $"transform: translate3d({_activeX.Value:0.##}px, 0, 0); width: {_activeW.Value:0.##}px; opacity: 1;")
                    : "opacity: 0; width: 0px;",
            });

            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var item = items[i];
                bool hasPanel = Variant == SiteHeaderVariant.Mega && item.Links is { Count: > 0 };
                bool isCurrent = string.Equals(current, item.Value, StringComparison.OrdinalIgnoreCase);
                bool isOpen = string.Equals(openVal, item.Value, StringComparison.OrdinalIgnoreCase);

                var btnKids = new NodeList { new UIText(item.Label) };
                if (hasPanel)
                {
                    btnKids.Add(BlockParts.Glyph(
                        isOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown,
                        "size-3.5 text-muted transition-transform duration-200"));
                }

                var itemBtn = new UIButton
                {
                    Ref = _itemRefs[i],
                    Class = BlockParts.Cn(
                        "relative z-10 border-0 bg-transparent inline-flex items-center gap-1 text-[13.5px] font-medium cursor-pointer transition-colors select-none",
                        centered ? "h-8 px-3.5 rounded-full" : "h-9 px-3 rounded-[12px]",
                        isCurrent || isOpen ? "text-foreground" : "text-secondary hover:text-foreground"),
                    OnPointerEnter = _ => OnNavItemHoverEnter(idx, item),
                    OnClick = _ =>
                    {
                        if (hasPanel)
                        {
                            if (isOpen) ClosePanel();
                            else OpenPanel(item.Value);
                        }
                        else
                        {
                            InvokeNavigate(item.Label, item.Href, item.Value, SiteHeaderNavigationKind.Item);
                        }
                    },
                    Children = btnKids,
                };
                itemBtn.Attributes["type"] = "button";
                if (hasPanel) itemBtn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
                if (isCurrent) itemBtn.Attributes["aria-current"] = "page";
                navChildren.Add(itemBtn);
            }
        }

        Node? navNode = CompactLayout
            ? null
            : new Div
            {
                Ref = _navListRef,
                Class = centered
                    ? "relative inline-flex items-center gap-0.5 rounded-full border border-border bg-surface-muted p-[3px]"
                    : "relative inline-flex items-center gap-0.5 ml-4",
                OnPointerLeave = _ => OnNavListLeave(),
                Children = navChildren,
            };

        // Right-side actions
        var actionKids = new NodeList();
        if (!CompactLayout && IsSecondaryActionVisible)
        {
            var sec = new UIButton
            {
                Class = "border-0 bg-transparent inline-flex items-center justify-center h-9 px-3.5 rounded-control text-[13.5px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => InvokeNavigate(SecondaryActionLabel, SecondaryActionHref, null, SiteHeaderNavigationKind.SecondaryAction),
                Children = [new UIText(SecondaryActionLabel)],
            };
            sec.Attributes["type"] = "button";
            actionKids.Add(sec);
        }
        if (IsPrimaryActionVisible)
        {
            var pri = new UIButton
            {
                Class = "border-0 inline-flex items-center justify-center h-9 px-3.5 rounded-control bg-foreground text-background text-[13.5px] font-medium hover:opacity-90 cursor-pointer transition-opacity",
                OnClick = _ => InvokeNavigate(EffectivePrimaryActionLabel, PrimaryActionHref, null, SiteHeaderNavigationKind.PrimaryAction),
                Children = [new UIText(EffectivePrimaryActionLabel)],
            };
            pri.Attributes["type"] = "button";
            actionKids.Add(pri);
        }
        if (CompactLayout)
        {
            var menuBtn = new UIButton
            {
                Class = "border-0 bg-transparent inline-flex items-center justify-center size-10 rounded-[12px] text-foreground hover:bg-surface-muted cursor-pointer transition-colors",
                OnClick = _ => ToggleMenu(),
                Children = [BlockParts.Glyph(menuOpen ? ArcIcons.X : ArcIcons.Menu, "size-5")],
            };
            menuBtn.Attributes["type"] = "button";
            menuBtn.Attributes["aria-label"] = menuOpen ? "Close menu" : "Open menu";
            menuBtn.Attributes["aria-expanded"] = menuOpen ? "true" : "false";
            actionKids.Add(menuBtn);
        }

        // Top bar inner layout
        Node innerBar = centered
            ? new Div
            {
                Class = "mx-auto grid h-16 w-full max-w-[1200px] grid-cols-[1fr_auto_1fr] items-center gap-2 px-6",
                Children =
                [
                    new Div { Class = "flex items-center justify-start", Children = [brandBtn] },
                    navNode!,
                    new Div { Class = "flex items-center justify-end gap-2", Children = actionKids },
                ],
            }
            : new Div
            {
                Class = CompactLayout
                    ? "mx-auto flex h-16 w-full max-w-[1200px] items-center justify-between gap-2 px-4"
                    : "mx-auto flex h-16 w-full max-w-[1200px] items-center gap-2 px-6",
                Children = CompactLayout
                    ? [brandBtn, new Div { Class = "flex items-center gap-1.5", Children = actionKids }]
                    : [brandBtn, navNode!, new Div { Class = "ml-auto flex items-center gap-2", Children = actionKids }],
            };

        var rootChildren = new NodeList { innerBar };

        // Mega panel dropdown
        if (openVal is not null)
        {
            int oIdx = FindItemIndex(items, openVal);
            if (oIdx >= 0 && items[oIdx].Links is { Count: > 0 } links)
            {
                var openItemObj = items[oIdx];
                var linkCards = new NodeList(links.Count);
                for (int li = 0; li < links.Count; li++)
                {
                    var lnk = links[li];
                    var rowBtn = new UIButton
                    {
                        Class = "w-full border-0 bg-transparent text-left items-start justify-start rounded-[16px] p-3 flex flex-row gap-3 hover:bg-surface-muted cursor-pointer transition-colors",
                        OnClick = _ => InvokeNavigate(lnk.Label, lnk.Href, openItemObj.Value, SiteHeaderNavigationKind.PanelLink),
                        Children =
                        [
                            new Div
                            {
                                Class = "mt-0.5 text-secondary shrink-0",
                                Children = [BlockParts.Glyph(lnk.Icon ?? ArcIcons.Sparkles, "size-4")],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new UIText(lnk.Label) { Class = "text-[13.5px] font-medium text-foreground" },
                                    new UIText(lnk.Description) { Class = "text-[13px] text-muted leading-snug whitespace-normal" },
                                ],
                            },
                        ],
                    };
                    rowBtn.Attributes["type"] = "button";
                    linkCards.Add(rowBtn);
                }

                var panelGridChildren = new NodeList
                {
                    new Div { Class = "grid grid-cols-2 gap-1 flex-1 min-w-0 content-stretch", Children = linkCards },
                };

                if (openItemObj.Feature is { } feat)
                {
                    var featKids = new NodeList();
                    if (feat.ShowFacadeArtwork)
                    {
                        featKids.Add(new Div
                        {
                            Class = "w-full h-[126px] rounded-[12px] overflow-hidden border border-border-subtle mb-1 bg-surface-muted",
                            Children =
                            [
                                new DrawingSurface(ctx => SiteArtwork.PaintFacade(ctx.DrawingContext, ctx.ContentBox))
                                {
                                    Ref = _featureFacadeRef,
                                    Class = "w-full h-full block transition-transform duration-300",
                                    Style = "transform: scale(1);",
                                },
                            ],
                        });
                    }
                    featKids.Add(new Div
                    {
                        Class = "w-full px-1 flex items-center justify-between gap-1",
                        Children =
                        [
                            new UIText(feat.Title) { Class = "text-[13.5px] font-medium text-foreground" },
                            new Div
                            {
                                Ref = _featureArrowRef,
                                Class = "text-muted transition-transform duration-150",
                                Style = "transform: translate3d(0, 0, 0);",
                                Children = [BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                            },
                        ],
                    });
                    featKids.Add(new UIText(feat.Description) { Class = "w-full px-1 text-left text-[13px] text-muted leading-snug whitespace-normal" });

                    var featBtn = new UIButton
                    {
                        Class = "w-[236px] shrink-0 border-0 text-left items-start justify-start rounded-[18px] bg-surface-muted p-2 pb-3 flex flex-col gap-1.5 cursor-pointer transition-colors hover:bg-surface-muted/80",
                        OnPointerEnter = _ => SetFeatureHover(true),
                        OnPointerLeave = _ => SetFeatureHover(false),
                        OnClick = _ => InvokeNavigate(feat.Title, feat.Href, openItemObj.Value, SiteHeaderNavigationKind.Feature),
                        Children = featKids,
                    };
                    featBtn.Attributes["type"] = "button";
                    panelGridChildren.Add(featBtn);
                }

                var panelWrap = new Div
                {
                    Class = "mx-auto w-full max-w-[1200px] px-6 pb-3",
                    Children =
                    [
                        new Div
                        {
                            Ref = _panelShellRef,
                            Class = "rounded-[20px] border border-border bg-surface shadow-floating overflow-hidden",
                            Style = string.Create(CultureInfo.InvariantCulture, $"height: {Math.Max(0, _panelHeight.Value):0.##}px; opacity: {Math.Clamp(_panelAlpha.Value, 0, 1):0.###}; transform: translate3d(0, {_panelY.Value:0.##}px, 0);"),
                            Children =
                            [
                                new Div
                                {
                                    Ref = _panelFaceRef,
                                    Class = "p-3 flex flex-row gap-2 items-stretch",
                                    Style = string.Create(CultureInfo.InvariantCulture, $"transform: translate3d({_faceSlideX.Value:0.##}px, 0, 0); opacity: {Math.Clamp(_faceAlpha.Value, 0, 1):0.###};"),
                                    Children = panelGridChildren,
                                },
                            ],
                        },
                    ],
                };
                rootChildren.Add(panelWrap);
            }
        }

        // Narrow mobile sheet
        if (menuOpen)
        {
            string? expanded = _expandedSheetGroup.Value;
            var sheetRows = new NodeList();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool hasLinks = item.Links is { Count: > 0 };
                bool isExp = string.Equals(expanded, item.Value, StringComparison.OrdinalIgnoreCase);
                bool isCur = string.Equals(current, item.Value, StringComparison.OrdinalIgnoreCase);

                var rowBtn = new UIButton
                {
                    Class = "w-full border-0 bg-transparent min-h-[52px] px-1 flex items-center justify-between text-[15px] font-medium text-foreground cursor-pointer",
                    OnClick = _ =>
                    {
                        if (hasLinks) _expandedSheetGroup.Value = isExp ? null : item.Value;
                        else InvokeNavigate(item.Label, item.Href, item.Value, SiteHeaderNavigationKind.Item);
                    },
                    Children =
                    [
                        new UIText(item.Label),
                        hasLinks
                            ? BlockParts.Glyph(isExp ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-[18px] text-muted")
                            : isCur
                                ? new Div { Class = "size-1.5 rounded-full bg-accent" }
                                : new Span(),
                    ],
                };
                rowBtn.Attributes["type"] = "button";

                var groupKids = new NodeList { rowBtn };
                if (hasLinks && isExp)
                {
                    var subList = new NodeList();
                    foreach (var lnk in item.Links!)
                    {
                        var subBtn = new UIButton
                        {
                            Class = "w-full border-0 bg-transparent min-h-[44px] px-2 rounded-[12px] flex items-center gap-3 text-[13.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                            OnClick = _ => InvokeNavigate(lnk.Label, lnk.Href, item.Value, SiteHeaderNavigationKind.PanelLink),
                            Children =
                            [
                                BlockParts.Glyph(lnk.Icon ?? ArcIcons.Sparkles, "size-4 shrink-0"),
                                new UIText(lnk.Label),
                            ],
                        };
                        subBtn.Attributes["type"] = "button";
                        subList.Add(subBtn);
                    }
                    groupKids.Add(new Div { Class = "flex flex-col gap-0.5 pb-3", Children = subList });
                }

                sheetRows.Add(new Div { Class = "border-b border-border-subtle flex flex-col", Children = groupKids });
            }

            var sheetActions = new NodeList();
            if (IsSecondaryActionVisible)
            {
                var sb = new UIButton
                {
                    Class = "flex-1 h-10 rounded-control border border-border bg-surface text-sm font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => InvokeNavigate(SecondaryActionLabel, SecondaryActionHref, null, SiteHeaderNavigationKind.SecondaryAction),
                    Children = [new UIText(SecondaryActionLabel)],
                };
                sb.Attributes["type"] = "button";
                sheetActions.Add(sb);
            }
            if (IsPrimaryActionVisible)
            {
                var pb = new UIButton
                {
                    Class = "flex-1 h-10 border-0 rounded-control bg-foreground text-background text-sm font-medium hover:opacity-90 cursor-pointer",
                    OnClick = _ => InvokeNavigate(EffectivePrimaryActionLabel, PrimaryActionHref, null, SiteHeaderNavigationKind.PrimaryAction),
                    Children = [new UIText(EffectivePrimaryActionLabel)],
                };
                pb.Attributes["type"] = "button";
                sheetActions.Add(pb);
            }

            rootChildren.Add(new Div
            {
                Ref = _sheetShellRef,
                Class = "w-full border-b border-border bg-background px-4 pt-2 pb-5 flex flex-col",
                Style = string.Create(CultureInfo.InvariantCulture, $"opacity: {Math.Clamp(_sheetAlpha.Value, 0, 1):0.###};"),
                Children =
                [
                    new Div { Class = "flex flex-col", Children = sheetRows },
                    new Div { Class = "flex flex-row gap-2 mt-5", Children = sheetActions },
                ],
            });
        }

        var root = new Div
        {
            Class = BlockParts.Cn(
                "relative z-20 w-full transition-all duration-200",
                isSolid
                    ? (ShowShadowWhenSolid ? "bg-background border-b border-border shadow-resting" : "bg-background border-b border-border")
                    : "bg-transparent border-b border-transparent",
                Class),
            OnPointerEnter = _ => OnHeaderPointerEnter(),
            OnPointerLeave = _ => OnHeaderPointerLeave(),
            OnKeyDown = OnKeyDown,
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-block-site-header";
        if (Rest is not null)
        {
            foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        }
        return root;
    }

    /// <summary>Arc's official default items: Product (with 16:10 facade feature card), Resources, Pricing, Customers.</summary>
    public static IReadOnlyList<SiteHeaderItem> DefaultItems { get; } = CreateExampleItems();

    public static IReadOnlyList<SiteHeaderItem> CreateExampleItems(bool includeFacade = true) =>
    [
        new(
            "product",
            "Product",
            Links:
            [
                new("Components", "140 interactive components", SiteArtwork.BoxesSvg),
                new("Blocks", "Complete sections, ready to ship", SiteArtwork.PanelsTopLeftSvg),
                new("Templates", "Starter sites with every page", ArcIcons.LayoutTemplate),
                new("Themes", "Tune color, radius, and motion", ArcIcons.Palette),
            ],
            Feature: new("What's new in 2.4", "Site headers, footers, and hero sections.", ShowFacadeArtwork: includeFacade)),
        new(
            "resources",
            "Resources",
            Links:
            [
                new("Documentation", "Install, theme, and compose", ArcIcons.BookOpen),
                new("Guides", "Patterns for real product work", SiteArtwork.RouteSvg),
                new("Changelog", "Every release, week by week", SiteArtwork.HistorySvg),
                new("Community", "Questions, answers, and showcases", SiteArtwork.MessagesSquareSvg),
            ]),
        new("pricing", "Pricing"),
        new("customers", "Customers"),
    ];
}
