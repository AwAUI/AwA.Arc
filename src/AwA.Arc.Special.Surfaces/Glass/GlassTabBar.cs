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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One floating navigation destination inside <see cref="GlassTabBar"/>.</summary>
public sealed class GlassTab
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public string? Badge { get; set; }

    /// <summary>When true, this tab cannot be selected by pointer, drag scrubbing, or keyboard navigation.</summary>
    public bool IsDisabled { get; set; }
}

/// <summary>
/// A floating bottom tab bar of frosted glass for an app shell: a pill that hovers over scrolling or ambient
/// content, blurring what lies behind it (<see cref="DrawingContext.DrawBackdrop"/>) with a 1px directional
/// specular rim and pointer-tracked sheen. The selected tab sits inside a lifted refractive glass lens capsule
/// whose leading and trailing edges spring independently so it stretches toward its destination and draws
/// itself together as it lands; pressing and dragging the selected tab lifts and scrubs the lens across tabs
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class GlassTabBar : Component
{
    private static readonly IReadOnlyList<GlassTab> s_defaultTabs =
    [
        new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
        new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
        new GlassTab { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
        new GlassTab { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
    ];

    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _lensRef = new();
    private readonly State<int?> _selectedIndex = new((int?)null);
    private readonly GlassTabBarTrack _track = new();

    private readonly List<Ref<Element>> _tabRefs = new();
    private readonly List<Ref<Element>> _iconRefs = new();
    private readonly List<Ref<Element>> _labelRefs = new();

    private IReadOnlyList<GlassTab> _activeTabs = s_defaultTabs;
    private int _resolvedSelectedIndex;
    private bool _hasMounted;
    private bool _suppressNextClick;
    private Rect _lastPaintedBarRect;
    private int _lastPaintedTabCount;
    private IDisposable? _animTimer;
    private TimeSpan _lastTick;

    /// <summary>Tabs rendered inside the floating bar. Defaults to 4 canonical navigation destinations.</summary>
    public IReadOnlyList<GlassTab>? Tabs { get; set; }

    /// <summary>Controlled selected tab index. When null, selection is managed internally starting at <see cref="DefaultSelectedIndex"/>.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial selected tab index for uncontrolled usage (default 0).</summary>
    public int DefaultSelectedIndex { get; set; }

    /// <summary>
    /// Whether each tab shows its label under the icon (true, the default). False shows icons only in a lower
    /// compact bar (44px tab height vs 52px); labels remain the tabs' accessible names.
    /// </summary>
    public bool ShowLabels { get; set; } = true;

    /// <summary>Accessible name of the tab bar (<c>aria-label</c>).</summary>
    public string Label { get; set; } = "Floating tab bar";

    /// <summary>Invoked when a tab is selected by tap, drag-scrub release, or keyboard navigation.</summary>
    public Action<int, GlassTab>? OnSelect { get; set; }

    /// <summary>How far the selection lens swells on every side while pressed or dragged, in px (default 3).</summary>
    public double LensSwell { get; set; } = GlassTabBarMaterial.DefaultLensSwell;

    /// <summary>Backdrop blur radius in px (default 22, matching <c>GlassPaneToken.BlurRadius</c>).</summary>
    public double BlurRadius { get; set; } = GlassTabBarMaterial.DefaultBlurRadius;

    /// <summary>Strength of the pointer sheen and localized rim glow (0..1); 0 leaves the glass still.</summary>
    public double SheenIntensity { get; set; } = 1.0;

    /// <summary>
    /// When true, disables compositor backdrop blur and paints the higher-opacity translucent fallback tint so
    /// whatever lies behind the bar shows through sharp.
    /// </summary>
    public bool NoBackdrop { get; set; }

    /// <summary>
    /// When true, renders opaque surfaces with plain 1px borders, no blur, and no sheen
    /// (matching the ArcDesign <c>ReduceTransparency</c> accessibility token).
    /// </summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>When true, disables the entire bar (opacity 0.5, no pointer or keyboard selection).</summary>
    public bool IsDisabled { get; set; }

    /// <summary>When true, right-to-left keyboard navigation flips <c>ArrowLeft</c> and <c>ArrowRight</c>.</summary>
    public bool IsRightToLeft { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the blurred backdrop shows through the bar.</summary>
    public bool IsFrosted => !NoBackdrop && !ReduceTransparency;

    /// <summary>True under <see cref="ReduceTransparency"/>: opaque surfaces with plain borders.</summary>
    public bool IsSolid => ReduceTransparency;

    /// <summary>True while the pointer is actively dragging the selection lens across tabs.</summary>
    public bool IsDragging => _track.IsDragging;

    /// <summary>Index of the tab currently under the selection lens.</summary>
    public int UnderLensIndex => _track.UnderLensIndex;

    /// <summary>Current bar-local lens rectangle (without press swell).</summary>
    public Rect CurrentLensRect => _track.CurrentRect;

    /// <summary>Target bar-local lens rectangle.</summary>
    public Rect TargetLensRect => _track.TargetRect;

    /// <summary>Current press swell factor (0..1).</summary>
    public double CurrentLensLift => _track.CurrentLift;

    /// <summary>Current lens opacity (0..1).</summary>
    public double CurrentLensOpacity => _track.CurrentOpacity;

    /// <summary>True while either lens edge is springing or cross-fading.</summary>
    public bool IsLensMoving => _track.IsLensMoving;

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasMounted = false;
        _track.CancelPointer(ArcMotionLevel.Off);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var tabs = Tabs is { Count: > 0 } custom ? custom : s_defaultTabs;
        _activeTabs = tabs;

        int selected = ResolveSelectedIndex(tabs);
        _resolvedSelectedIndex = selected;
        EnsureSlotRefs(tabs.Count);

        bool compact = !ShowLabels;
        float barInset = GlassTabBarMaterial.DefaultBarInset;
        float tabH = compact ? GlassTabBarMaterial.CompactTabHeight : GlassTabBarMaterial.TabHeight;
        double safeSwell = SanitizeNonNegative(LensSwell, GlassTabBarMaterial.DefaultLensSwell);
        double safeBlur = SanitizeNonNegative(BlurRadius, GlassTabBarMaterial.DefaultBlurRadius);
        double safeSheen = SanitizeUnit(SheenIntensity, 1.0);

        UseEffect(() =>
        {
            bool animate = _hasMounted;
            _hasMounted = true;
            if (!_track.IsDragging)
            {
                SyncLensToSelected(selected, tabs.Count, animate);
                ApplyUnderLensElementStyles(selected, tabs);
            }
            if (tokens.MotionLevel != ArcMotionLevel.Full || ReduceTransparency || safeSheen <= 0.0)
            {
                _track.PointAt(null, allowSheen: false, ArcMotionLevel.Off);
            }
            EnsureAnim();
            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return null;
        }, selected, tabs.Count, ShowLabels, safeSwell, safeBlur, safeSheen, NoBackdrop, ReduceTransparency, IsDisabled, tokens.IsDark, tokens.MotionLevel);

        var lensCanvas = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            float bleed = GlassTabBarMaterial.SurfaceBleed;
            Rect barRect = ctx.ContentBox.Inflate(-bleed);
            if (barRect.Width <= 1f || barRect.Height <= 1f)
            {
                barRect = ctx.ContentBox;
            }

            // Synchronize first placement or layout resize directly from actual laid-out bar box (matches GlassLensTrack.OnLayoutUpdated).
            int count = _activeTabs.Count;
            int sel = Math.Clamp(_resolvedSelectedIndex, 0, Math.Max(0, count - 1));
            if (!_track.HasTarget && count > 0)
            {
                var target = ComputeSlotRect(barRect, sel, count);
                _track.MoveTo(target, animate: false, t.MotionLevel);
                _track.SetUnderLens(sel);
                _lastPaintedBarRect = barRect;
                _lastPaintedTabCount = count;
            }
            else if (!_track.IsDragging && !_track.IsLensMoving && count > 0 &&
                     (MathF.Abs(barRect.Width - _lastPaintedBarRect.Width) > 0.5f ||
                      MathF.Abs(barRect.Height - _lastPaintedBarRect.Height) > 0.5f ||
                      count != _lastPaintedTabCount))
            {
                var target = ComputeSlotRect(barRect, sel, count);
                _track.MoveTo(target, animate: false, t.MotionLevel);
                _track.SetUnderLens(sel);
                _lastPaintedBarRect = barRect;
                _lastPaintedTabCount = count;
            }

            GlassTabBarOptics.PaintBarAndLens(
                ctx.DrawingContext,
                barRect,
                (float)SanitizeNonNegative(BlurRadius, GlassTabBarMaterial.DefaultBlurRadius),
                frosted: IsFrosted,
                isSolid: IsSolid,
                sheenLocalPos: _track.SheenLocalPosition,
                sheenAlpha: (float)_track.SheenAlpha,
                sheenIntensity: (float)SanitizeUnit(SheenIntensity, 1.0),
                hasLens: _track.HasTarget,
                lensRectBarLocal: _track.CurrentRect,
                lensOpacity: (float)_track.CurrentOpacity,
                lensLift: (float)_track.CurrentLift,
                lensSwell: (float)SanitizeNonNegative(LensSwell, GlassTabBarMaterial.DefaultLensSwell),
                tokens: t);
        })
        {
            Ref = _lensRef,
            ClipToBounds = false,
            AlwaysRepaint = true,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant(
                $"left: -{GlassTabBarMaterial.SurfaceBleed:0}px; top: -{GlassTabBarMaterial.SurfaceBleed:0}px; right: -{GlassTabBarMaterial.SurfaceBleed:0}px; bottom: -{GlassTabBarMaterial.SurfaceBleed:0}px;"),
        };
        lensCanvas.Attributes["data-slot"] = "arc-glass-tab-bar-lens";

        var row = new Div
        {
            Class = "relative z-10 items-center",
            Style = FormattableString.Invariant(
                $"display: grid; grid-template-columns: repeat({tabs.Count}, minmax({GlassTabBarMaterial.TabMinWidth:0}px, 1fr)); width: 100%;"),
        };

        int activeUnderLens = _track.IsDragging && _track.UnderLensIndex >= 0 ? _track.UnderLensIndex : selected;
        int tabStopIndex = IsTabUsable(selected, tabs) ? selected : FindFirstUsableIndex(tabs);

        for (int i = 0; i < tabs.Count; i++)
        {
            int idx = i;
            var tab = tabs[i];
            bool tabDisabled = IsDisabled || tab.IsDisabled;
            bool isSelected = i == selected;
            bool isUnderLens = i == activeUnderLens;
            bool isBadgeDot = tab.Badge is { Length: 0 };
            bool isBadgeCount = tab.Badge is { Length: > 0 };

            var iconStack = new NodeList(2);
            if (tab.Icon is not null)
            {
                var glyph = ArcSpecialParts.Glyph(
                    tab.Icon,
                    ArcSpecialParts.Cn(
                        "pointer-events-none shrink-0 transition-colors",
                        isSelected ? "text-accent" : isUnderLens ? "text-foreground" : "text-secondary"));
                glyph.Style = FormattableString.Invariant($"width: {GlassTabBarMaterial.IconSize:0}px; height: {GlassTabBarMaterial.IconSize:0}px;");
                glyph.Ref = _iconRefs[i];
                iconStack.Add(glyph);
            }

            if (isBadgeDot)
            {
                var dot = new Div
                {
                    Class = "pointer-events-none absolute rounded-pill bg-accent",
                    Style = FormattableString.Invariant(
                        $"top: -3px; right: -6px; width: {GlassTabBarMaterial.BadgeDotSize:0}px; height: {GlassTabBarMaterial.BadgeDotSize:0}px;"),
                };
                dot.Attributes["data-slot"] = "arc-glass-tab-bar-badge";
                iconStack.Add(dot);
            }
            else if (isBadgeCount)
            {
                var badge = new Div
                {
                    Class = "pointer-events-none absolute flex items-center justify-center rounded-pill bg-accent font-medium text-accent-foreground",
                    Style = FormattableString.Invariant(
                        $"top: -4px; right: -10px; min-width: {GlassTabBarMaterial.BadgeHeight:0}px; height: {GlassTabBarMaterial.BadgeHeight:0}px; padding: 0 4px; font-size: {GlassTabBarMaterial.BadgeFontSize:0}px; line-height: 1;"),
                    Children = [new UIText(tab.Badge!)],
                };
                badge.Attributes["data-slot"] = "arc-glass-tab-bar-badge";
                iconStack.Add(badge);
            }

            var tabContent = new NodeList(2);
            tabContent.Add(new Div
            {
                Class = "relative flex items-center justify-center",
                Style = FormattableString.Invariant($"width: {GlassTabBarMaterial.IconSize:0}px; height: {GlassTabBarMaterial.IconSize:0}px;"),
                Children = iconStack,
            });

            if (ShowLabels)
            {
                var labelText = new UIText(tab.Label)
                {
                    Ref = _labelRefs[i],
                    Class = ArcSpecialParts.Cn(
                        "pointer-events-none font-medium leading-none truncate transition-colors",
                        isSelected || isUnderLens ? "text-foreground" : "text-secondary"),
                    Style = FormattableString.Invariant($"font-size: {GlassTabBarMaterial.LabelFontSize:0}px; margin-top: {GlassTabBarMaterial.LabelGap:0}px;"),
                };
                labelText.Attributes["data-slot"] = "arc-glass-tab-bar-label";
                tabContent.Add(labelText);
            }

            var btn = new UIButton
            {
                Ref = _tabRefs[i],
                TabIndex = !tabDisabled && i == tabStopIndex ? 0 : -1,
                Style = FormattableString.Invariant(
                    $"min-width: {GlassTabBarMaterial.TabMinWidth:0}px; height: {tabH:0}px; padding: 0 {GlassTabBarMaterial.TabHorizontalPadding:0}px;"),
                Class = ArcSpecialParts.Cn(
                    "relative flex flex-col items-center justify-center rounded-pill bg-transparent border-0 select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    tabDisabled ? "opacity-50 cursor-not-allowed" : "cursor-pointer",
                    isSelected || isUnderLens ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnClick = _ => HandleTabClick(idx, tabs),
                Children = tabContent,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "tab";
            btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            btn.Attributes["aria-disabled"] = tabDisabled ? "true" : "false";
            btn.Attributes["aria-label"] = FormatAccessibleTabName(tab);
            btn.Attributes["data-slot"] = "arc-glass-tab-bar-tab";
            btn.Attributes["data-selected"] = isSelected ? "true" : "false";
            btn.Attributes["data-under-lens"] = isUnderLens ? "true" : "false";
            btn.Attributes["data-compact"] = compact ? "true" : "false";
            btn.Attributes["data-badge-dot"] = isBadgeDot ? "true" : "false";
            btn.Attributes["data-badge-count"] = isBadgeCount ? "true" : "false";
            if (tabDisabled)
            {
                btn.Attributes["disabled"] = "disabled";
            }

            row.Children.Add(btn);
        }

        var bar = new Div
        {
            Ref = _barRef,
            Role = Role.TabList,
            Style = FormattableString.Invariant($"padding: {barInset:0}px; border-radius: 9999px;"),
            OnPointerEnter = HandlePointerEnter,
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerLeave = HandlePointerLeave,
            OnKeyDown = HandleKeyDown,
            Children = [lensCanvas, row],
        };
        bar.Attributes["aria-label"] = Label;
        bar.Attributes["aria-disabled"] = IsDisabled ? "true" : "false";

        var styled = ArcSpecialParts.Style(
            bar,
            "arc-glass-tab-bar",
            ArcSpecialParts.Cn(
                "relative inline-flex items-center rounded-pill select-none outline-none",
                IsDisabled ? "opacity-50 cursor-default" : "cursor-pointer"),
            Class,
            Rest);

        styled.Attributes["data-compact"] = compact ? "true" : "false";
        styled.Attributes["data-frosted"] = IsFrosted ? "true" : "false";
        styled.Attributes["data-solid"] = IsSolid ? "true" : "false";
        styled.Attributes["data-disabled"] = IsDisabled ? "true" : "false";
        styled.Attributes["data-dragging"] = _track.IsDragging ? "true" : "false";
        return styled;
    }

    private void HandlePointerEnter(PointerEvent e)
    {
        if (IsDisabled) return;
        UpdateSheenFromPointer(e);
        EnsureAnim();
    }

    private void HandlePointerDown(PointerEvent e)
    {
        _suppressNextClick = false;
        if (IsDisabled || e.Button != PointerButtons.Left || _track.ActivePointerId.HasValue)
        {
            return;
        }
        if (!TryGetBarLocalPoint(e.Position, out Point local, out Rect barBounds))
        {
            return;
        }

        var tabs = _activeTabs;
        int count = tabs.Count;
        if (count == 0) return;

        Span<Rect> tabRects = count <= 16 ? stackalloc Rect[count] : new Rect[count];
        Span<bool> usable = count <= 16 ? stackalloc bool[count] : new bool[count];
        PopulateTabMetrics(barBounds, tabs, tabRects, usable);

        int hit = GlassTabBarTrack.HitIndex(local.X, tabRects, usable);
        if (hit < 0)
        {
            return;
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        _barRef.Current?.SetPointerCapture(e.PointerId);
        _track.BeginPress(e.PointerId, hit, local.X, isSelected: hit == _resolvedSelectedIndex, motion);
        FocusTab(hit);
        UpdateSheenFromPointer(e);
        EnsureAnim();
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (IsDisabled) return;
        UpdateSheenFromPointer(e);

        if (_track.ActivePointerId == e.PointerId && TryGetBarLocalPoint(e.Position, out Point local, out Rect barBounds))
        {
            var tabs = _activeTabs;
            int count = tabs.Count;
            Span<Rect> tabRects = count <= 16 ? stackalloc Rect[count] : new Rect[count];
            Span<bool> usable = count <= 16 ? stackalloc bool[count] : new bool[count];
            PopulateTabMetrics(barBounds, tabs, tabRects, usable);

            var motion = ArcThemeManager.Peek().MotionLevel;
            if (_track.TryDragMove(e.PointerId, local.X, _resolvedSelectedIndex, tabRects, usable, motion, out int newUnderLens))
            {
                _barRef.Current?.SetAttributeOverride("data-dragging", "true");
                ApplyUnderLensElementStyles(newUnderLens, tabs);
                EnsureAnim();
                (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                return;
            }
        }

        EnsureAnim();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_track.ActivePointerId != e.PointerId)
        {
            return;
        }

        _barRef.Current?.ReleasePointerCapture(e.PointerId);
        _barRef.Current?.SetAttributeOverride("data-dragging", "false");

        var tabs = _activeTabs;
        int count = tabs.Count;
        var motion = ArcThemeManager.Peek().MotionLevel;
        int target = -1;

        if (count > 0 && TryGetBarLocalPoint(e.Position, out Point local, out Rect barBounds))
        {
            Span<Rect> tabRects = count <= 16 ? stackalloc Rect[count] : new Rect[count];
            Span<bool> usable = count <= 16 ? stackalloc bool[count] : new bool[count];
            PopulateTabMetrics(barBounds, tabs, tabRects, usable);
            target = _track.FinishRelease(e.PointerId, local.X, tabRects, usable, motion, out _);
        }
        else
        {
            _track.CancelPointer(motion);
        }

        _suppressNextClick = true;

        if (target >= 0 && target != _resolvedSelectedIndex && IsTabUsable(target, tabs))
        {
            CommitSelection(target, tabs, animate: true);
        }
        else
        {
            SyncLensToSelected(_resolvedSelectedIndex, count, animate: true);
            ApplyUnderLensElementStyles(_resolvedSelectedIndex, tabs);
            EnsureAnim();
            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_track.ActivePointerId != e.PointerId)
        {
            return;
        }

        _barRef.Current?.ReleasePointerCapture(e.PointerId);
        _barRef.Current?.SetAttributeOverride("data-dragging", "false");
        _track.CancelPointer(ArcThemeManager.Peek().MotionLevel);
        SyncLensToSelected(_resolvedSelectedIndex, _activeTabs.Count, animate: true);
        ApplyUnderLensElementStyles(_resolvedSelectedIndex, _activeTabs);
        EnsureAnim();
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        bool allowSheen = !ReduceTransparency && SanitizeUnit(SheenIntensity, 1.0) > 0.0;
        _track.PointAt(null, allowSheen, motion);
        EnsureAnim();
    }

    private void HandleTabClick(int index, IReadOnlyList<GlassTab> tabs)
    {
        if (_suppressNextClick)
        {
            _suppressNextClick = false;
            return;
        }
        if (IsDisabled || !IsTabUsable(index, tabs))
        {
            return;
        }
        CommitSelection(index, tabs, animate: true);
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (IsDisabled || e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        var tabs = _activeTabs;
        int count = tabs.Count;
        if (count == 0) return;

        int current = _resolvedSelectedIndex;
        bool IsUsableLocal(int i) => IsTabUsable(i, tabs);

        int next = e.Key switch
        {
            "ArrowRight" => GlassTabBarTrack.StepNavigation(current, IsRightToLeft ? -1 : 1, count, IsUsableLocal),
            "ArrowLeft" => GlassTabBarTrack.StepNavigation(current, IsRightToLeft ? 1 : -1, count, IsUsableLocal),
            "ArrowDown" => GlassTabBarTrack.StepNavigation(current, 1, count, IsUsableLocal),
            "ArrowUp" => GlassTabBarTrack.StepNavigation(current, -1, count, IsUsableLocal),
            "Home" => GlassTabBarTrack.StepNavigation(-1, 1, count, IsUsableLocal),
            "End" => GlassTabBarTrack.StepNavigation(count, -1, count, IsUsableLocal),
            _ => -2,
        };

        if (next == -2)
        {
            return;
        }

        e.PreventDefault();
        if (next < 0)
        {
            return;
        }

        CommitSelection(next, tabs, animate: true);
        FocusTab(next);
    }

    private void CommitSelection(int index, IReadOnlyList<GlassTab> tabs, bool animate)
    {
        int clamped = Math.Clamp(index, 0, tabs.Count - 1);
        _resolvedSelectedIndex = clamped;
        SyncLensToSelected(clamped, tabs.Count, animate);
        ApplyUnderLensElementStyles(clamped, tabs);

        if (!SelectedIndex.HasValue)
        {
            _selectedIndex.Value = clamped;
        }

        EnsureAnim();
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnSelect?.Invoke(clamped, tabs[clamped]);
    }

    private void SyncLensToSelected(int selected, int count, bool animate)
    {
        if (count <= 0) return;
        int clamped = Math.Clamp(selected, 0, count - 1);
        var motion = ArcThemeManager.Peek().MotionLevel;

        if (_barRef.Current is { } barEl)
        {
            var barBounds = GetFiniteRect(barEl);
            if (barBounds.Width > 1f && barBounds.Height > 1f)
            {
                Rect target = ResolveTabBarLocalRect(barBounds, clamped, count);
                _track.SetUnderLens(clamped);
                if (!_track.HasTarget || _track.TargetRect != target || !animate)
                {
                    _track.MoveTo(target, animate, motion);
                }
                return;
            }
        }

        if (_lastPaintedBarRect.Width > 1f && _lastPaintedBarRect.Height > 1f)
        {
            Rect target = ComputeSlotRect(_lastPaintedBarRect, clamped, count);
            _track.SetUnderLens(clamped);
            _track.MoveTo(target, animate, motion);
        }
    }

    private void UpdateSheenFromPointer(PointerEvent e)
    {
        bool allowSheen = !ReduceTransparency && SanitizeUnit(SheenIntensity, 1.0) > 0.0;
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (!TryGetBarLocalPoint(e.Position, out Point local, out _))
        {
            return;
        }
        _track.PointAt(local, allowSheen, motion);
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    /// <summary>
    /// Updates <c>data-under-lens</c> and live foreground color directly on mounted tab elements during drag
    /// scrubbing without triggering any component rebuild.
    /// </summary>
    private void ApplyUnderLensElementStyles(int underLensIndex, IReadOnlyList<GlassTab> tabs)
    {
        var tokens = ArcThemeManager.PeekTokens();
        string fgCss = ArcSpecialParts.CssColor(tokens.Foreground);
        string secCss = ArcSpecialParts.CssColor(tokens.TextSecondary);
        string accentCss = ArcSpecialParts.CssColor(tokens.Accent);

        for (int i = 0; i < tabs.Count && i < _tabRefs.Count; i++)
        {
            bool isSelected = i == _resolvedSelectedIndex;
            bool isUnder = i == underLensIndex;

            if (_tabRefs[i].Current is { } tabEl)
            {
                tabEl.SetAttributeOverride("data-under-lens", isUnder ? "true" : "false");
            }
            if (i < _iconRefs.Count && _iconRefs[i].Current is { } iconEl)
            {
                string iconColor = isSelected ? accentCss : isUnder ? fgCss : secCss;
                iconEl.SetStyleOverride("color", iconColor);
            }
            if (i < _labelRefs.Count && _labelRefs[i].Current is { } labelEl)
            {
                string labelColor = isSelected || isUnder ? fgCss : secCss;
                labelEl.SetStyleOverride("color", labelColor);
            }
        }
    }

    private void FocusTab(int index)
    {
        if (index >= 0 && index < _tabRefs.Count)
        {
            _tabRefs[index].Current?.Focus();
        }
    }

    private void EnsureAnim()
    {
        if (!_track.IsAnimating)
        {
            return;
        }

        if (Root?.Clock is null)
        {
            // Headless without a clock: settle immediately so static snapshots are never stuck mid-flight.
            for (int i = 0; i < 120 && _track.StepFrame(1.0 / 60.0); i++) { }
            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        _lastTick = Root.Clock.Now;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        // Advance once per display frame by the time that really passed. A free-running 16 ms timer drifts against vsync
        // (some frames step twice, others not at all), caps the motion at ~60 updates per second on 90/120 Hz screens,
        // and with a fixed step plays in slow motion whenever a frame runs long.
        _animTimer = Root?.Clock?.ScheduleFrame(() =>
        {
            _animTimer = null;
            if (!IsMounted || Root?.Clock is not { } clock)
            {
                return;
            }

            var now = clock.Now;
            bool more = _track.StepFrame((now - _lastTick).TotalSeconds);
            _lastTick = now;
            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (more)
            {
                ScheduleTick();
            }
        });
    }

    private void EnsureSlotRefs(int count)
    {
        while (_tabRefs.Count < count) _tabRefs.Add(new Ref<Element>());
        while (_iconRefs.Count < count) _iconRefs.Add(new Ref<Element>());
        while (_labelRefs.Count < count) _labelRefs.Add(new Ref<Element>());
    }

    private int ResolveSelectedIndex(IReadOnlyList<GlassTab> tabs)
    {
        int raw = SelectedIndex ?? _selectedIndex.Value ?? FindInitialUsableIndex(tabs, DefaultSelectedIndex);
        return Math.Clamp(raw, 0, Math.Max(0, tabs.Count - 1));
    }

    private bool IsTabUsable(int index, IReadOnlyList<GlassTab> tabs)
        => !IsDisabled && index >= 0 && index < tabs.Count && !tabs[index].IsDisabled;

    private int FindInitialUsableIndex(IReadOnlyList<GlassTab> tabs, int preferred)
    {
        if (tabs.Count == 0) return 0;
        int clamped = Math.Clamp(preferred, 0, tabs.Count - 1);
        if (!tabs[clamped].IsDisabled) return clamped;
        int first = FindFirstUsableIndex(tabs);
        return first >= 0 ? first : clamped;
    }

    private int FindFirstUsableIndex(IReadOnlyList<GlassTab> tabs)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            if (!tabs[i].IsDisabled) return i;
        }
        return -1;
    }

    private bool TryGetBarLocalPoint(Point viewportPos, out Point local, out Rect barBounds)
    {
        if (_barRef.Current is { } barEl)
        {
            barBounds = GetFiniteRect(barEl);
            if (barBounds.Width > 0f && barBounds.Height > 0f)
            {
                local = new Point(viewportPos.X - barBounds.Left, viewportPos.Y - barBounds.Top);
                return true;
            }
        }
        barBounds = default;
        local = default;
        return false;
    }

    private void PopulateTabMetrics(Rect barBounds, IReadOnlyList<GlassTab> tabs, Span<Rect> rects, Span<bool> usable)
    {
        int count = tabs.Count;
        for (int i = 0; i < count; i++)
        {
            rects[i] = ResolveTabBarLocalRect(barBounds, i, count);
            usable[i] = !IsDisabled && !tabs[i].IsDisabled;
        }
    }

    private Rect ResolveTabBarLocalRect(Rect barBounds, int index, int count)
    {
        if (index >= 0 && index < _tabRefs.Count && _tabRefs[index].Current is { } tabEl)
        {
            var tabRect = GetFiniteRect(tabEl);
            if (tabRect.Width > 1f && tabRect.Height > 1f)
            {
                return new Rect(
                    tabRect.Left - barBounds.Left,
                    tabRect.Top - barBounds.Top,
                    tabRect.Width,
                    tabRect.Height);
            }
        }
        return ComputeSlotRect(new Rect(0f, 0f, barBounds.Width, barBounds.Height), index, count);
    }

    private static Rect ComputeSlotRect(Rect barRect, int index, int count)
    {
        float inset = GlassTabBarMaterial.DefaultBarInset;
        float innerW = MathF.Max(1f, barRect.Width - inset * 2f);
        float innerH = MathF.Max(1f, barRect.Height - inset * 2f);
        float slotW = innerW / Math.Max(1, count);
        int clamped = Math.Clamp(index, 0, Math.Max(0, count - 1));
        return new Rect(inset + clamped * slotW, inset, slotW, innerH);
    }

    private static Rect GetFiniteRect(Element el)
    {
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        return rect;
    }

    private static string FormatAccessibleTabName(GlassTab tab)
    {
        string name = string.IsNullOrWhiteSpace(tab.Label) ? tab.Id : tab.Label;
        return tab.Badge switch
        {
            null => name,
            { Length: 0 } => $"{name}, new",
            var count => $"{name}, {count}",
        };
    }

    private static double SanitizeNonNegative(double value, double fallback)
        => double.IsFinite(value) ? Math.Max(0.0, value) : fallback;

    private static double SanitizeUnit(double value, double fallback)
        => double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : fallback;
}
