using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>Label visibility mode for <see cref="LiquidTabBar"/>.</summary>
public enum LiquidTabBarLabels
{
    /// <summary>Only the selected tab opens to show its label; all others show their glyph alone.</summary>
    ActiveOnly = 0,

    /// <summary>Alias for <see cref="ActiveOnly"/> matching official Arc's <c>Active</c> enum member.</summary>
    Active = ActiveOnly,

    /// <summary>Every tab shows its label.</summary>
    Always = 1,

    /// <summary>No tab shows its label (glyphs only); screen readers still hear the labels.</summary>
    Never = 2,

    /// <summary>Alias for <see cref="Never"/> matching official Arc's <c>None</c> enum member.</summary>
    None = Never,
}

/// <summary>One tab destination inside <see cref="LiquidTabBar"/>.</summary>
public sealed class LiquidTabBarItem
{
    public string Id { get; set; } = "";
    public string? Value { get; set; }
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public SvgDocument? ActiveGlyph { get; set; }
    public string? Badge { get; set; }
    public int? BadgeCount { get; set; }
    public string? BadgeLabel { get; set; }
    public bool IsEnabled { get; set; } = true;

    internal string EffectiveValue => !string.IsNullOrEmpty(Value) ? Value : Id;

    internal string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : EffectiveValue;

    internal int EffectiveBadgeCount
    {
        get
        {
            if (BadgeCount.HasValue)
            {
                return Math.Max(0, BadgeCount.Value);
            }
            if (!string.IsNullOrEmpty(Badge)
                && int.TryParse(Badge, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return Math.Max(0, parsed);
            }
            return 0;
        }
    }

    internal string AccessibleName
    {
        get
        {
            string label = EffectiveLabel;
            int badge = EffectiveBadgeCount;
            if (badge <= 0)
            {
                return label;
            }
            string spoken = !string.IsNullOrEmpty(BadgeLabel)
                ? BadgeLabel
                : badge.ToString(CultureInfo.CurrentCulture);
            return label.Length == 0 ? spoken : label + ", " + spoken;
        }
    }
}

/// <summary>
/// Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, adapts to each tab's
/// width, redraws covered tabs in inverted colors (filling outline glyphs and swapping badge/label contrast),
/// leans subtly toward a mouse-hovered tab, squeezes on press, and supports pointer drag-scrubbing and velocity flicks
/// with rubber-band edge resistance.
/// </summary>
public sealed partial class LiquidTabBar : Component
{
    private sealed class TabState
    {
        public LiquidTabBarSpring Open = new(0.0, LiquidTabBarMetrics.Slide);
        public double LabelFade = 1.0;
        public bool LabelFadeActive;
        public double HoverLinear;
        public double HoverTarget;
        public LiquidTabBarSpring BadgePresence = new(0.0, LiquidTabBarMetrics.BadgePop);
        public LiquidTabBarSpring BadgeRollSpring = new(1.0, LiquidTabBarMetrics.BadgeRoll);
        public readonly LiquidTabBarBadgeRoll BadgeRoll = new();
        public int LastBadgeCount;
        public bool BadgeInitialized;

        public string CachedLabel = "";
        public TextEngine? CachedEngine;
        public TextLayout? LabelLayout;
        public double LabelWidth;
        public bool IsTextTab;

        public double LastBtnLeft = double.NaN;
        public double LastBtnWidth = double.NaN;
        public string? LastCursor;

        public double LabelOpacity => IsTextTab ? 1.0 : LiquidTabBarMetrics.LabelOpacity(Open.Value, LabelFade);
        public bool HasVisibleBadge => BadgePresence.Value > 0.001 && BadgeRoll.Count > 0;
        public bool HasActiveBadge => LastBadgeCount > 0;

        public double LabelX(bool hasBadge) => IsTextTab
            ? LiquidTabBarMetrics.TextPadding
            : LiquidTabBarMetrics.LabelOffset + (hasBadge ? LiquidTabBarMetrics.BadgeLabelShift : 0.0);

        public double BadgeWidth(double digitWidth) => Math.Max(
            LiquidTabBarMetrics.BadgeMinWidth,
            Math.Max(1, BadgeRoll.Count) * digitWidth + 2.0 * LiquidTabBarMetrics.BadgePadding);

        public double ClosedWidth(double digitWidth) => IsTextTab ? OpenWidth(digitWidth) : LiquidTabBarMetrics.SlotWidth;

        public double OpenWidth(double digitWidth)
        {
            double label = Math.Round(LabelWidth);
            if (IsTextTab)
            {
                double badge = HasActiveBadge ? BadgeWidth(digitWidth) + LiquidTabBarMetrics.BadgeLabelShift : 0.0;
                return LiquidTabBarMetrics.TextPadding * 2.0 + label + badge;
            }
            return LabelX(HasActiveBadge) + label + LiquidTabBarMetrics.LabelTrailing;
        }

        public double CurrentWidth(double digitWidth)
        {
            double closed = ClosedWidth(digitWidth);
            double open = OpenWidth(digitWidth);
            return closed + (open - closed) * Math.Clamp(Open.Value, 0.0, 1.2);
        }

        public double WidthAt(double openness, double digitWidth)
        {
            double closed = ClosedWidth(digitWidth);
            double open = OpenWidth(digitWidth);
            return closed + (open - closed) * openness;
        }
    }

    private static readonly IReadOnlyList<LiquidTabBarItem> s_defaultItems =
    [
        new LiquidTabBarItem { Id = "home", Label = "Home", Glyph = ArcIcons.House },
        new LiquidTabBarItem { Id = "search", Label = "Explore", Glyph = ArcIcons.Search },
        new LiquidTabBarItem { Id = "inbox", Label = "Inbox", Glyph = ArcIcons.Bell, Badge = "3", BadgeLabel = "3 new" },
        new LiquidTabBarItem { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings },
    ];

    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly List<Ref<Element>> _tabRefs = new();
    private readonly List<TabState> _tabs = new();
    private readonly LiquidTabBarDigits _digits = new();
    private readonly LiquidTabBarVelocityTracker _velocity = new();

    private IReadOnlyList<LiquidTabBarItem> _currentItems = s_defaultItems;
    private int _selectedIndex;
    private bool _selectionInitialized;
    private bool _motionInitialized;
    private LiquidTabBarLabels _lastLabels = LiquidTabBarLabels.ActiveOnly;
    private int _paintVersion;
    private int _layoutVersion;

    // Layout geometry in bar coordinates.
    private double[] _lefts = [];
    private double[] _rights = [];
    private double[] _centers = [];
    private int _count;
    private double _boxWidth;
    private double _trackX;
    private double _trackWidth;

    // Lens physics: independent left/right fractional tab-index edges, hover lean, press squeeze.
    private LiquidTabBarSpring _edgeA = new(0.0, LiquidTabBarMetrics.Slide);
    private LiquidTabBarSpring _edgeB = new(0.0, LiquidTabBarMetrics.Slide);
    private LiquidTabBarSpring _lean = new(0.0, LiquidTabBarMetrics.LeanMotion);
    private LiquidTabBarSpring _squeeze = new(0.0, LiquidTabBarMetrics.Press);

    // Pointer, hover, drag & keyboard focus state.
    private int _hoverIndex = -1;
    private int _focusedIndex = -1;
    private bool _showFocusRing;
    private bool _pressed;
    private bool _pressOnSelected;
    private int _pressTabIndex = -1;
    private long _pressPointerId = -1;
    private double _pressStartX;
    private double _pressStartY;
    private bool _dragging;
    private int _dragOrigin;
    private double _dragStartIndex;
    private double _dragFrom;
    private double _dragTarget;

    // Cached theme snapshot to detect appearance/accent changes in Build().
    private ArcDesignTokens? _lastTokens;
    private Color? _lastLensBgProp;
    private Color? _lastLensFgProp;

    // Frame timer driven by UIClock (zero State<T> mutations per frame).
    private IDisposable? _animTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    public IReadOnlyList<LiquidTabBarItem>? Items { get; set; }
    public int? SelectedIndex { get; set; }
    public string? SelectedValue { get; set; }
    public int DefaultSelectedIndex { get; set; }
    public string? DefaultSelectedValue { get; set; }
    public LiquidTabBarLabels Labels { get; set; } = LiquidTabBarLabels.ActiveOnly;
    public Color? LensColor { get; set; }
    public Color? LensBackground { get; set; }
    public Color? LensForeground { get; set; }
    public string? AriaLabel { get; set; }
    public double TrackAnchor { get; set; } = 0.5;
    public Action<int, LiquidTabBarItem>? OnSelect { get; set; }
    public Action<string>? OnSelectedValueChange { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal inspection hooks for fidelity tests (matching TKCode.Arc's internal API).
    internal Rect LensRect => LensVisible ? ComputeLensRect() : default;
    internal (double Left, double Right) LensEdges => (_edgeA.Value + Math.Min(_lean.Value, 0.0), _edgeB.Value + Math.Max(_lean.Value, 0.0));
    internal double Lean => _lean.Value;
    internal double Squeeze => _squeeze.Value;
    internal bool IsDragging => _dragging;
    internal Rect TrackRect => new((float)_trackX, 0f, (float)_trackWidth, (float)LiquidTabBarMetrics.TrackHeight);
    internal int CurrentSelectedIndex => _selectedIndex;
    internal double GetTabOpenness(int index) => (uint)index < (uint)_tabs.Count ? _tabs[index].Open.Value : 0.0;
    internal double GetTabLabelOpacity(int index) => (uint)index < (uint)_tabs.Count ? _tabs[index].LabelOpacity : 0.0;

    private bool LensVisible => _count > 0 && _selectedIndex >= 0 && _selectedIndex < _count;
    private static bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopAnimation();
        _dragging = false;
        _pressed = false;
        _pressPointerId = -1;
        _hoverIndex = -1;
        _focusedIndex = -1;
        _showFocusRing = false;
    }

    protected override Node Build()
    {
        // Subscribe to theme changes so dark/light/accent/motion updates immediately repaint.
        var tokens = ArcThemeManager.Tokens;
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        _currentItems = items;

        bool countChanged = EnsureTabStates(items);
        int resolvedSelected = ResolveSelectedIndex(items);
        bool selectionChanged = _selectionInitialized && resolvedSelected != _selectedIndex;
        bool labelsChanged = _motionInitialized && _lastLabels != Labels;

        _selectedIndex = resolvedSelected;
        _selectionInitialized = true;
        _lastLabels = Labels;

        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        bool animate = _motionInitialized && fullMotion;

        bool badgeChanged = SyncItemsAndBadges(items, animate);
        SyncOpenTargets(items, animate);

        if (!_motionInitialized)
        {
            _edgeA.Jump(_selectedIndex);
            _edgeB.Jump(_selectedIndex);
            _lean.Jump(0.0);
            _squeeze.Jump(0.0);
            _motionInitialized = true;
        }
        else if (selectionChanged && !_dragging)
        {
            MoveLensTo(_selectedIndex, animate);
        }
        else if (!fullMotion)
        {
            SnapAllMotion(items);
        }

        Color? resolvedLensBg = LensBackground ?? LensColor;
        Color? resolvedLensFg = LensForeground;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens)
            || _lastLensBgProp != resolvedLensBg
            || _lastLensFgProp != resolvedLensFg;
        _lastTokens = tokens;
        _lastLensBgProp = resolvedLensBg;
        _lastLensFgProp = resolvedLensFg;

        if (countChanged || selectionChanged || labelsChanged || badgeChanged)
        {
            _layoutVersion++;
            _paintVersion++;
        }
        else if (themeChanged)
        {
            _paintVersion++;
        }

        // Seed initial geometry estimates before Measure runs so initial DOM layout is already aligned.
        ComputeLayout(_boxWidth > 0.5 ? _boxWidth : ComputeEstimatedTargetWidth(items));

        if (HasActiveAnimations())
        {
            EnsureAnimationLoop();
        }

        _measureDelegate ??= MeasureSurface;
        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _canvasRef,
            Measure = _measureDelegate,
            OnContentBoxChanged = _boxChangedDelegate,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            ClipToBounds = false,
            Class = "block pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-liquid-tab-bar-canvas";

        var children = new NodeList(items.Count + 1);
        children.Add(surface);

        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var item = items[i];
            bool isSelected = i == _selectedIndex;
            bool isEnabled = item.IsEnabled;
            double left = i < _count ? _lefts[i] : LiquidTabBarMetrics.TrackPadding;
            double width = i < _count ? Math.Max(1.0, _rights[i] - _lefts[i]) : LiquidTabBarMetrics.SlotWidth;
            string cursor = ResolveTabCursor(isSelected, isEnabled);

            var btn = new UIButton
            {
                Ref = _tabRefs[i],
                TabIndex = isSelected ? 0 : -1,
                Disabled = !isEnabled,
                Class = "absolute bg-transparent border-0 p-0 m-0 outline-none select-none rounded-pill",
                Style = FormattableString.Invariant(
                    $"left: {left:0.##}px; top: {LiquidTabBarMetrics.TrackPadding:0.##}px; width: {width:0.##}px; height: {LiquidTabBarMetrics.ItemHeight:0.##}px; cursor: {cursor};"),
                OnClick = e =>
                {
                    if ((e.IsSynthetic || e.PointerId < 0) && item.IsEnabled)
                    {
                        SelectTab(idx, _currentItems, focusTab: true, fromKeyboard: true);
                    }
                },
                OnFocus = _ => HandleTabFocus(idx),
                OnBlur = _ => HandleTabBlur(idx),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "tab";
            btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            btn.Attributes["aria-label"] = item.AccessibleName;
            if (!isEnabled)
            {
                btn.Attributes["aria-disabled"] = "true";
            }
            btn.Attributes["data-slot"] = "arc-liquid-tab-bar-tab";
            btn.Attributes["data-selected"] = isSelected ? "true" : "false";
            btn.Attributes["data-index"] = idx.ToString(CultureInfo.InvariantCulture);
            children.Add(btn);
        }

        var root = new Div
        {
            Ref = _barRef,
            Role = Role.TabList,
            Style = FormattableString.Invariant($"height: {LiquidTabBarMetrics.TrackHeight:0.##}px; overflow: visible; touch-action: pan-y;"),
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerLeave = HandlePointerLeave,
            OnKeyDown = HandleKeyDown,
            Children = children,
        };
        root.Attributes["aria-label"] = string.IsNullOrWhiteSpace(AriaLabel) ? "Sections" : AriaLabel;
        root.Attributes["data-dragging"] = _dragging ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-liquid-tab-bar",
            "relative inline-flex items-center select-none outline-none",
            Class,
            Rest);
    }

    // ---- Model & Geometry --------------------------------------------------------------------------------------------

    private bool EnsureTabStates(IReadOnlyList<LiquidTabBarItem> items)
    {
        bool changed = _tabs.Count != items.Count;
        while (_tabs.Count < items.Count)
        {
            _tabs.Add(new TabState());
        }
        while (_tabs.Count > items.Count)
        {
            _tabs.RemoveAt(_tabs.Count - 1);
        }
        while (_tabRefs.Count < items.Count)
        {
            _tabRefs.Add(new Ref<Element>());
        }
        while (_tabRefs.Count > items.Count)
        {
            _tabRefs.RemoveAt(_tabRefs.Count - 1);
        }
        return changed;
    }

    private int ResolveSelectedIndex(IReadOnlyList<LiquidTabBarItem> items)
    {
        if (items.Count == 0)
        {
            return -1;
        }
        if (SelectedIndex.HasValue)
        {
            return Math.Clamp(SelectedIndex.Value, 0, items.Count - 1);
        }
        if (!string.IsNullOrEmpty(SelectedValue))
        {
            int idx = FindIndexByValue(items, SelectedValue);
            if (idx >= 0)
            {
                return idx;
            }
        }
        if (!_selectionInitialized)
        {
            if (!string.IsNullOrEmpty(DefaultSelectedValue))
            {
                int idx = FindIndexByValue(items, DefaultSelectedValue);
                if (idx >= 0)
                {
                    return idx;
                }
            }
            int initial = Math.Clamp(DefaultSelectedIndex, 0, items.Count - 1);
            if (!items[initial].IsEnabled)
            {
                int enabled = FirstEnabled(items, 0, 1);
                return enabled >= 0 ? enabled : initial;
            }
            return initial;
        }
        return Math.Clamp(_selectedIndex, 0, items.Count - 1);
    }

    private static int FindIndexByValue(IReadOnlyList<LiquidTabBarItem> items, string value)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].EffectiveValue, value, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private bool LabelShown(int index) => Labels switch
    {
        LiquidTabBarLabels.Always => true,
        LiquidTabBarLabels.Never => false,
        _ => index == _selectedIndex,
    };

    private bool SyncItemsAndBadges(IReadOnlyList<LiquidTabBarItem> items, bool animate)
    {
        bool geometryChanged = false;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var tab = _tabs[i];
            bool isText = item.Glyph is null;
            if (tab.IsTextTab != isText)
            {
                tab.IsTextTab = isText;
                geometryChanged = true;
            }
            string label = item.EffectiveLabel;
            if (!string.Equals(tab.CachedLabel, label, StringComparison.Ordinal))
            {
                tab.CachedLabel = label;
                tab.LabelLayout = null;
                tab.LabelWidth = EstimateLabelWidth(label);
                geometryChanged = true;
            }

            int badge = item.EffectiveBadgeCount;
            if (!tab.BadgeInitialized)
            {
                tab.BadgeInitialized = true;
                tab.LastBadgeCount = badge;
                if (badge > 0)
                {
                    tab.BadgeRoll.SetValue(badge, animate: false);
                    tab.BadgeRollSpring.Jump(1.0);
                    tab.BadgePresence.Jump(1.0);
                }
                else
                {
                    tab.BadgeRollSpring.Jump(1.0);
                    tab.BadgePresence.Jump(0.0);
                }
            }
            else if (badge != tab.LastBadgeCount)
            {
                bool hadBadge = tab.LastBadgeCount > 0;
                tab.LastBadgeCount = badge;
                if (badge > 0)
                {
                    bool wasVisible = tab.BadgeRoll.Count > 0 && tab.BadgePresence.Value > 0.001;
                    bool rolls = tab.BadgeRoll.SetValue(badge, animate && wasVisible);
                    if (rolls)
                    {
                        tab.BadgeRollSpring.Jump(0.0);
                        tab.BadgeRollSpring.AnimateTo(1.0, LiquidTabBarMetrics.BadgeRoll, animate: true);
                    }
                    else
                    {
                        tab.BadgeRollSpring.Jump(1.0);
                        tab.BadgeRoll.Progress = 1.0;
                    }
                    tab.BadgePresence.AnimateTo(1.0, LiquidTabBarMetrics.BadgePop, animate);
                }
                else
                {
                    tab.BadgePresence.AnimateTo(0.0, LiquidTabBarMetrics.BadgePop, animate);
                }
                if (hadBadge != (badge > 0) || tab.IsTextTab)
                {
                    geometryChanged = true;
                }
            }
        }
        return geometryChanged;
    }

    private void SyncOpenTargets(IReadOnlyList<LiquidTabBarItem> items, bool animate)
    {
        bool fullMotion = IsFullMotion;
        for (int i = 0; i < items.Count; i++)
        {
            var tab = _tabs[i];
            bool shown = tab.IsTextTab || LabelShown(i);
            double target = shown ? 1.0 : 0.0;

            if (!animate)
            {
                tab.Open.Jump(target);
                tab.LabelFade = shown ? 1.0 : 0.0;
                tab.LabelFadeActive = false;
            }
            else
            {
                tab.Open.AnimateTo(target, LiquidTabBarMetrics.Slide, animate: true);
                if (shown)
                {
                    tab.LabelFade = 1.0;
                    tab.LabelFadeActive = false;
                }
                else if (tab.LabelFade > 0.0)
                {
                    if (fullMotion)
                    {
                        tab.LabelFadeActive = true;
                    }
                    else
                    {
                        tab.LabelFade = 0.0;
                        tab.LabelFadeActive = false;
                    }
                }
            }
        }
    }

    private void SnapAllMotion(IReadOnlyList<LiquidTabBarItem> items)
    {
        _edgeA.Jump(_selectedIndex);
        _edgeB.Jump(_selectedIndex);
        _lean.Jump(0.0);
        _squeeze.Jump(0.0);
        for (int i = 0; i < items.Count && i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            bool shown = tab.IsTextTab || LabelShown(i);
            tab.Open.Jump(shown ? 1.0 : 0.0);
            tab.LabelFade = shown ? 1.0 : 0.0;
            tab.LabelFadeActive = false;
            tab.HoverLinear = tab.HoverTarget;
            tab.BadgePresence.Jump(tab.LastBadgeCount > 0 ? 1.0 : 0.0);
            tab.BadgeRollSpring.Jump(1.0);
            tab.BadgeRoll.Progress = 1.0;
        }
    }

    private void EnsureMeasured(TextEngine engine, IReadOnlyList<LiquidTabBarItem> items)
    {
        _digits.Ensure(engine);
        for (int i = 0; i < items.Count && i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            string label = items[i].EffectiveLabel;
            if (!ReferenceEquals(tab.CachedEngine, engine)
                || !string.Equals(tab.CachedLabel, label, StringComparison.Ordinal)
                || (tab.LabelLayout is null && label.Length > 0))
            {
                tab.CachedEngine = engine;
                tab.CachedLabel = label;
                if (label.Length == 0)
                {
                    tab.LabelLayout = null;
                    tab.LabelWidth = 0.0;
                }
                else
                {
                    tab.LabelLayout = LiquidTabBarPainter.CreateLabelLayout(engine, label);
                    tab.LabelWidth = tab.LabelLayout.Width;
                }
            }
        }
    }

    private static double EstimateLabelWidth(string label)
        => string.IsNullOrEmpty(label) ? 0.0 : label.Length * 7.6;

    private double ComputeEstimatedTargetWidth(IReadOnlyList<LiquidTabBarItem> items)
    {
        int count = items.Count;
        if (count == 0)
        {
            return 0.0;
        }
        double width = 2.0 * LiquidTabBarMetrics.TrackPadding + (count - 1) * LiquidTabBarMetrics.ItemSpacing;
        double dw = _digits.DigitWidth;
        for (int i = 0; i < count && i < _tabs.Count; i++)
        {
            bool open = LabelShown(i) || _tabs[i].IsTextTab;
            width += _tabs[i].WidthAt(open ? 1.0 : 0.0, dw);
        }
        return width;
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        var items = _currentItems;
        if (items.Count == 0)
        {
            return new Size(0f, (float)LiquidTabBarMetrics.TrackHeight);
        }
        EnsureMeasured(ctx.TextEngine, items);
        double width = ComputeEstimatedTargetWidth(items);
        return new Size((float)Math.Ceiling(width), (float)LiquidTabBarMetrics.TrackHeight);
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 0.5f)
        {
            _boxWidth = box.Width;
        }
        ComputeLayout(_boxWidth);
        SyncTabButtonBounds();
        InvalidateCanvas();
    }

    private void ComputeLayout(double boxWidth)
    {
        int count = _tabs.Count;
        if (_lefts.Length < count)
        {
            _lefts = new double[count];
            _rights = new double[count];
            _centers = new double[count];
        }
        _count = count;
        if (count == 0)
        {
            _trackX = 0.0;
            _trackWidth = 0.0;
            return;
        }

        double dw = _digits.DigitWidth;
        double content = 2.0 * LiquidTabBarMetrics.TrackPadding + (count - 1) * LiquidTabBarMetrics.ItemSpacing;
        for (int i = 0; i < count; i++)
        {
            content += _tabs[i].CurrentWidth(dw);
        }

        double containerWidth = boxWidth > 0.5 ? boxWidth : content;
        double anchor = Math.Clamp(TrackAnchor, 0.0, 1.0);
        _trackX = (containerWidth - content) * anchor;
        _trackWidth = content;

        double x = _trackX + LiquidTabBarMetrics.TrackPadding;
        for (int i = 0; i < count; i++)
        {
            double w = _tabs[i].CurrentWidth(dw);
            _lefts[i] = x;
            _rights[i] = x + w;
            _centers[i] = x + w * 0.5;
            x += w + LiquidTabBarMetrics.ItemSpacing;
        }
    }

    private Rect ComputeLensRect()
    {
        ReadOnlySpan<double> lefts = _lefts.AsSpan(0, _count);
        ReadOnlySpan<double> rights = _rights.AsSpan(0, _count);
        var (a, b) = LensEdges;
        double left = LiquidTabBarMetrics.EdgeAt(lefts, a);
        double right = LiquidTabBarMetrics.EdgeAt(rights, b);
        double inset = LiquidTabBarMetrics.PressInset * Math.Clamp(_squeeze.Value, 0.0, 1.0);
        double top = LiquidTabBarMetrics.TrackPadding + inset;
        double w = Math.Max(0.0, right - left - 2.0 * inset);
        double h = Math.Max(0.0, LiquidTabBarMetrics.ItemHeight - 2.0 * inset);
        return new Rect((float)(left + inset), (float)top, (float)w, (float)h);
    }

    private void SyncTabButtonBounds()
    {
        for (int i = 0; i < _count && i < _tabRefs.Count && i < _tabs.Count; i++)
        {
            if (_tabRefs[i].Current is not { } btn)
            {
                continue;
            }
            var tab = _tabs[i];
            double left = _lefts[i];
            double width = Math.Max(1.0, _rights[i] - _lefts[i]);
            if (double.IsNaN(tab.LastBtnLeft) || Math.Abs(tab.LastBtnLeft - left) > 0.1)
            {
                tab.LastBtnLeft = left;
                btn.SetStyleOverride("left", FormattableString.Invariant($"{left:0.##}px"));
            }
            if (double.IsNaN(tab.LastBtnWidth) || Math.Abs(tab.LastBtnWidth - width) > 0.1)
            {
                tab.LastBtnWidth = width;
                btn.SetStyleOverride("width", FormattableString.Invariant($"{width:0.##}px"));
            }
            bool isSelected = i == _selectedIndex;
            bool isEnabled = i < _currentItems.Count && _currentItems[i].IsEnabled;
            string cursor = ResolveTabCursor(isSelected, isEnabled);
            if (!string.Equals(tab.LastCursor, cursor, StringComparison.Ordinal))
            {
                tab.LastCursor = cursor;
                btn.SetStyleOverride("cursor", cursor);
            }
        }
    }

    private void SyncTabButtonAccessibility()
    {
        for (int i = 0; i < _currentItems.Count && i < _tabRefs.Count; i++)
        {
            if (_tabRefs[i].Current is not { } btn)
            {
                continue;
            }
            bool isSelected = i == _selectedIndex;
            btn.SetAttributeOverride("aria-selected", isSelected ? "true" : "false");
            btn.SetAttributeOverride("data-selected", isSelected ? "true" : "false");
            btn.SetAttributeOverride("tabindex", isSelected ? "0" : "-1");
        }
    }

    private string ResolveTabCursor(bool isSelected, bool isEnabled)
    {
        if (!isEnabled) return "default";
        if (_dragging) return "grabbing";
        return isSelected ? "grab" : "pointer";
    }

    // ---- Motion & Animation Loop (Zero DOM Rebuilds) -----------------------------------------------------------------

    private void MoveLensTo(int index, bool animate)
    {
        if (index < 0)
        {
            return;
        }
        _edgeA.AnimateTo(index, LiquidTabBarMetrics.Slide, animate);
        _edgeB.AnimateTo(index, LiquidTabBarMetrics.Slide, animate);
        if (animate)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    private void SetSqueeze(double target, in SpringSpec spec)
    {
        bool fullMotion = IsFullMotion;
        if (target > 0.0 && !fullMotion)
        {
            target = 0.0;
        }
        _squeeze.AnimateTo(target, spec, fullMotion);
        if (_squeeze.Active)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    private void UpdateLean()
    {
        bool fullMotion = IsFullMotion;
        double target = 0.0;
        if (!_dragging
            && !_pressed
            && _hoverIndex >= 0
            && _selectedIndex >= 0
            && _hoverIndex != _selectedIndex
            && IsSelectable(_hoverIndex)
            && fullMotion)
        {
            target = _hoverIndex > _selectedIndex ? LiquidTabBarMetrics.Lean : -LiquidTabBarMetrics.Lean;
        }
        _lean.AnimateTo(target, LiquidTabBarMetrics.LeanMotion, fullMotion);
        if (_lean.Active)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    private void UpdateHoverTargets(int hoveredIndex)
    {
        bool fullMotion = IsFullMotion;
        bool anyAnimating = false;
        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            double target = (i == hoveredIndex && IsSelectable(i)) ? 1.0 : 0.0;
            tab.HoverTarget = target;
            if (!fullMotion)
            {
                tab.HoverLinear = target;
            }
            else if (Math.Abs(tab.HoverLinear - target) > 0.001)
            {
                anyAnimating = true;
            }
        }
        if (anyAnimating)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    private bool HasActiveAnimations()
    {
        if (_edgeA.Active || _edgeB.Active || _lean.Active || _squeeze.Active)
        {
            return true;
        }
        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            if (tab.Open.Active
                || tab.LabelFadeActive
                || tab.BadgePresence.Active
                || tab.BadgeRollSpring.Active
                || Math.Abs(tab.HoverLinear - tab.HoverTarget) > 0.001)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_animTimer is not null)
        {
            return;
        }
        if (Root?.Clock is null)
        {
            return;
        }
        _hasLastTickTime = true;
        _lastTickTime = Root.Clock.Now;
        ScheduleNextTick();
    }

    private void StopAnimation()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private void ScheduleNextTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), OnAnimationTick);
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }

        var now = clock.Now;
        double dt = _hasLastTickTime ? (now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        bool anyMoving = false;
        bool geometryMoved = false;

        anyMoving |= _edgeA.Step(dt);
        anyMoving |= _edgeB.Step(dt);
        anyMoving |= _lean.Step(dt);
        anyMoving |= _squeeze.Step(dt);

        double fadeStep = dt / LiquidTabBarMetrics.LabelFadeOutSeconds;
        double hoverStep = dt / LiquidTabBarMetrics.HoverColorSeconds;

        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            double prevOpen = tab.Open.Value;
            bool openMoving = tab.Open.Step(dt);
            if (openMoving || Math.Abs(tab.Open.Value - prevOpen) > 1e-5)
            {
                geometryMoved = true;
                anyMoving |= openMoving;
            }

            if (tab.LabelFadeActive)
            {
                tab.LabelFade = Math.Max(0.0, tab.LabelFade - fadeStep);
                if (tab.LabelFade <= 0.0005)
                {
                    tab.LabelFade = 0.0;
                    tab.LabelFadeActive = false;
                }
                else
                {
                    anyMoving = true;
                }
            }

            if (Math.Abs(tab.HoverLinear - tab.HoverTarget) > 0.001)
            {
                if (tab.HoverLinear < tab.HoverTarget)
                {
                    tab.HoverLinear = Math.Min(tab.HoverTarget, tab.HoverLinear + hoverStep);
                }
                else
                {
                    tab.HoverLinear = Math.Max(tab.HoverTarget, tab.HoverLinear - hoverStep);
                }
                if (Math.Abs(tab.HoverLinear - tab.HoverTarget) > 0.001)
                {
                    anyMoving = true;
                }
            }

            anyMoving |= tab.BadgePresence.Step(dt);
            if (tab.BadgeRollSpring.Step(dt))
            {
                tab.BadgeRoll.Progress = tab.BadgeRollSpring.Value;
                anyMoving = true;
            }
            else if (Math.Abs(tab.BadgeRoll.Progress - tab.BadgeRollSpring.Value) > 1e-5)
            {
                tab.BadgeRoll.Progress = tab.BadgeRollSpring.Value;
            }
        }

        if (geometryMoved)
        {
            ComputeLayout(_boxWidth);
            SyncTabButtonBounds();
        }

        InvalidateCanvas();

        if (anyMoving)
        {
            ScheduleNextTick();
        }
    }

    private void InvalidateCanvas()
        => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
        => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidateLayout();

    // ---- Rendering (Base Layer + Clipped Inverted Lens Layer + Focus Ring) ------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var items = _currentItems;
        if (items.Count == 0)
        {
            return;
        }

        EnsureMeasured(ctx.TextEngine, items);
        if (ctx.ContentBox.Width > 0.5f)
        {
            _boxWidth = ctx.ContentBox.Width;
        }
        ComputeLayout(_boxWidth);

        if (_count == 0 || _trackWidth <= 0.5)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;

        Color trackBg = tokens.SurfaceMuted;
        Color trackBorder = tokens.BorderSubtle;
        Color lensBg = LensBackground ?? LensColor ?? tokens.Foreground;
        Color lensFg = LensForeground ?? tokens.Background;
        Color textSecondary = tokens.TextSecondary;
        Color textHover = tokens.Foreground;
        Color textMuted = tokens.TextMuted;

        // 1. Track pill.
        var trackRect = new Rect((float)_trackX, 0f, (float)_trackWidth, (float)LiquidTabBarMetrics.TrackHeight);
        LiquidTabBarPainter.DrawTrack(dc, trackRect, trackBg, trackBorder);

        // 2. Base layer: every tab (outline glyph, label when Always or text-only, badge with track-color cutout ring).
        for (int i = 0; i < _count && i < items.Count; i++)
        {
            var item = items[i];
            var tab = _tabs[i];
            double tabWidth = _rights[i] - _lefts[i];
            Color fg = ResolveBaseForeground(item, tab, textSecondary, textHover, textMuted);

            dc.Save();
            dc.Translate((float)_lefts[i], (float)LiquidTabBarMetrics.TrackPadding);
            DrawTabBase(dc, item, tab, tabWidth, fg, trackBg, lensBg, lensFg, fullMotion);
            dc.Restore();
        }

        // 3. Lens layer: clipped to the lens pill, filled with LensBackground, redrawing covered tabs inverted.
        if (LensVisible)
        {
            var lensRect = ComputeLensRect();
            if (lensRect.Width >= 0.5f && lensRect.Height >= 0.5f)
            {
                float radius = MathF.Min(lensRect.Height, lensRect.Width) * 0.5f;
                var lensShape = new RoundRect(lensRect, radius);

                dc.Save();
                dc.ClipRoundRect(lensShape);
                dc.FillRoundRect(lensShape, lensBg);

                for (int i = 0; i < _count && i < items.Count; i++)
                {
                    if (_rights[i] < lensRect.Left || _lefts[i] > lensRect.Right)
                    {
                        continue;
                    }
                    var item = items[i];
                    var tab = _tabs[i];
                    double tabWidth = _rights[i] - _lefts[i];

                    dc.Save();
                    dc.Translate((float)_lefts[i], (float)LiquidTabBarMetrics.TrackPadding);
                    DrawTabInverted(dc, item, tab, tabWidth, lensBg, lensFg, fullMotion);
                    dc.Restore();
                }

                dc.Restore();
            }
        }

        // 4. Keyboard focus ring (drawn around the focused tab pill when focused via keyboard).
        if (_showFocusRing && _focusedIndex >= 0 && _focusedIndex < _count)
        {
            var focusedRect = new Rect(
                (float)_lefts[_focusedIndex],
                (float)LiquidTabBarMetrics.TrackPadding,
                (float)Math.Max(0.0, _rights[_focusedIndex] - _lefts[_focusedIndex]),
                (float)LiquidTabBarMetrics.ItemHeight);
            LiquidTabBarPainter.DrawFocusRing(dc, focusedRect, tokens.FocusRing);
        }
    }

    private void DrawTabBase(
        DrawingContext dc,
        LiquidTabBarItem item,
        TabState tab,
        double tabWidth,
        Color foreground,
        Color trackBg,
        Color lensBg,
        Color lensFg,
        bool fullMotion)
    {
        const double height = LiquidTabBarMetrics.ItemHeight;
        if (item.Glyph is { } glyph)
        {
            LiquidTabBarPainter.DrawGlyph(dc, glyph, GlyphOrigin(height), foreground, filled: false);
        }

        bool drawBaseLabel = tab.IsTextTab || Labels == LiquidTabBarLabels.Always;
        if (drawBaseLabel)
        {
            LiquidTabBarPainter.DrawLabel(
                dc,
                tab.LabelLayout,
                tab.LabelX(tab.HasActiveBadge),
                tabWidth,
                height,
                tab.Open.Value,
                tab.LabelOpacity,
                tab.IsTextTab,
                fullMotion,
                foreground);
        }

        if (tab.HasVisibleBadge)
        {
            var badgeRect = ComputeBadgeRect(tab, height);
            LiquidTabBarPainter.DrawBadge(
                dc,
                badgeRect,
                tab.BadgePresence.Value,
                ringColor: trackBg,
                fillColor: lensBg,
                digitColor: lensFg,
                digits: _digits,
                roll: tab.BadgeRoll);
        }
    }

    private void DrawTabInverted(
        DrawingContext dc,
        LiquidTabBarItem item,
        TabState tab,
        double tabWidth,
        Color lensBg,
        Color lensFg,
        bool fullMotion)
    {
        const double height = LiquidTabBarMetrics.ItemHeight;
        if ((item.ActiveGlyph ?? item.Glyph) is { } glyph)
        {
            LiquidTabBarPainter.DrawGlyph(dc, glyph, GlyphOrigin(height), lensFg, filled: true);
        }

        LiquidTabBarPainter.DrawLabel(
            dc,
            tab.LabelLayout,
            tab.LabelX(tab.HasActiveBadge),
            tabWidth,
            height,
            tab.Open.Value,
            tab.LabelOpacity,
            tab.IsTextTab,
            fullMotion,
            lensFg);

        if (tab.HasVisibleBadge)
        {
            var badgeRect = ComputeBadgeRect(tab, height);
            LiquidTabBarPainter.DrawBadge(
                dc,
                badgeRect,
                tab.BadgePresence.Value,
                ringColor: lensBg,
                fillColor: lensFg,
                digitColor: lensBg,
                digits: _digits,
                roll: tab.BadgeRoll);
        }
    }

    private static Color ResolveBaseForeground(
        LiquidTabBarItem item,
        TabState tab,
        Color textSecondary,
        Color textHover,
        Color textMuted)
    {
        if (!item.IsEnabled)
        {
            return textMuted;
        }
        if (tab.HoverLinear <= 0.001)
        {
            return textSecondary;
        }
        double eased = LiquidTabBarMetrics.EvaluateStandardEase(tab.HoverLinear);
        return ArcSpecialParts.LerpColor(textSecondary, textHover, (float)eased);
    }

    private static Point GlyphOrigin(double height)
        => new((float)LiquidTabBarMetrics.GlyphInset, (float)((height - LiquidTabBarMetrics.GlyphSize) * 0.5));

    private Rect ComputeBadgeRect(TabState tab, double height)
    {
        if (tab.IsTextTab)
        {
            double x = LiquidTabBarMetrics.TextPadding + Math.Round(tab.LabelWidth) + LiquidTabBarMetrics.BadgeLabelShift;
            return LiquidTabBarPainter.BadgeRect(
                new Point((float)x, (float)((height - LiquidTabBarMetrics.BadgeHeight) * 0.5)),
                tab.BadgeRoll.Count,
                _digits.DigitWidth);
        }
        var glyph = GlyphOrigin(height);
        return LiquidTabBarPainter.BadgeRect(
            new Point(
                (float)(glyph.X + LiquidTabBarMetrics.BadgeOffsetX),
                (float)(glyph.Y + LiquidTabBarMetrics.BadgeOffsetY)),
            tab.BadgeRoll.Count,
            _digits.DigitWidth);
    }

    // ---- Pointer, Hover, Drag & Flick Input --------------------------------------------------------------------------

    private Point ToLocalPoint(PointerEvent e)
    {
        if (_barRef.Current is not { } el)
        {
            return e.Position;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
    }

    private double EventTimeSeconds(PointerEvent e)
    {
        if (e.Timestamp > TimeSpan.Zero)
        {
            return e.Timestamp.TotalSeconds;
        }
        return Root?.Clock?.Now.TotalSeconds ?? 0.0;
    }

    private int IndexAtPoint(Point local)
    {
        if (local.Y < 0f || local.Y > LiquidTabBarMetrics.TrackHeight)
        {
            return -1;
        }
        for (int i = 0; i < _count; i++)
        {
            if (local.X >= _lefts[i] && local.X <= _rights[i])
            {
                return i;
            }
        }
        return -1;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (_count == 0 || _barRef.Current is not { } barEl)
        {
            return;
        }

        if (_showFocusRing)
        {
            _showFocusRing = false;
            InvalidateCanvas();
        }
        var local = ToLocalPoint(e);
        int hit = IndexAtPoint(local);
        if (hit < 0 || !IsSelectable(hit))
        {
            return;
        }

        _pressPointerId = e.PointerId;
        _pressTabIndex = hit;
        _pressStartX = local.X;
        _pressStartY = local.Y;
        _pressOnSelected = hit == _selectedIndex;
        _dragging = false;

        barEl.SetPointerCapture(e.PointerId);

        if (_pressOnSelected)
        {
            _pressed = true;
            _velocity.Reset();
            _velocity.AddSample(local.X, EventTimeSeconds(e));
            SetSqueeze(1.0, LiquidTabBarMetrics.Press);
            UpdateLean();
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var local = ToLocalPoint(e);

        if (_pressPointerId == e.PointerId && _pressOnSelected)
        {
            double t = EventTimeSeconds(e);
            if (!_dragging)
            {
                double dx = Math.Abs(local.X - _pressStartX);
                double dy = Math.Abs(local.Y - _pressStartY);
                if (dx >= LiquidTabBarMetrics.DragThreshold && (e.PointerType == PointerType.Mouse || dx >= dy))
                {
                    BeginDrag(_pressStartX);
                }
            }

            if (_dragging)
            {
                _velocity.AddSample(local.X, t);
                UpdateDrag(local.X);
            }
            return;
        }

        if (e.PointerType != PointerType.Mouse)
        {
            return;
        }

        int hover = IndexAtPoint(local);
        if (hover != _hoverIndex)
        {
            _hoverIndex = hover;
            UpdateHoverTargets(hover);
            UpdateLean();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_pressPointerId != e.PointerId)
        {
            return;
        }

        _barRef.Current?.ReleasePointerCapture(e.PointerId);
        var local = ToLocalPoint(e);
        bool wasDragging = _dragging;
        bool wasSelectedPress = _pressOnSelected;
        int pressedTab = _pressTabIndex;

        _pressPointerId = -1;
        _pressTabIndex = -1;
        _pressOnSelected = false;

        if (wasDragging)
        {
            double velX = _velocity.GetVelocityX(EventTimeSeconds(e));
            int target = LandingIndex(_dragTarget, velX);
            EndDrag();
            _pressed = false;
            SetSqueeze(0.0, LiquidTabBarMetrics.Slide);
            if (target >= 0 && target != _selectedIndex)
            {
                bool isControlled = SelectedIndex.HasValue || !string.IsNullOrEmpty(SelectedValue);
                if (isControlled)
                {
                    // If the controlled parent ignores the callback, the lens still springs smoothly back.
                    MoveLensTo(_selectedIndex, animate: IsFullMotion);
                }
                SelectTab(target, _currentItems, focusTab: true, fromKeyboard: false);
            }
            else
            {
                MoveLensTo(_selectedIndex, animate: IsFullMotion);
            }
            UpdateLean();
            return;
        }

        if (wasSelectedPress)
        {
            _pressed = false;
            SetSqueeze(0.0, LiquidTabBarMetrics.Slide);
            UpdateLean();
            return;
        }

        int releaseHit = IndexAtPoint(local);
        if (pressedTab >= 0 && releaseHit == pressedTab && IsSelectable(pressedTab))
        {
            SelectTab(pressedTab, _currentItems, focusTab: true, fromKeyboard: false);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_pressPointerId != e.PointerId)
        {
            return;
        }

        _barRef.Current?.ReleasePointerCapture(e.PointerId);
        _pressPointerId = -1;
        _pressTabIndex = -1;
        _pressOnSelected = false;

        if (_dragging)
        {
            EndDrag();
        }
        if (_pressed)
        {
            _pressed = false;
            SetSqueeze(0.0, LiquidTabBarMetrics.Slide);
        }
        MoveLensTo(_selectedIndex, animate: IsFullMotion);
        UpdateLean();
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            UpdateHoverTargets(-1);
            UpdateLean();
        }
    }

    private void BeginDrag(double startX)
    {
        _dragging = true;
        _barRef.Current?.SetAttributeOverride("data-dragging", "true");
        _dragOrigin = _selectedIndex;
        _dragStartIndex = (_edgeA.Value + _edgeB.Value) * 0.5;
        _dragFrom = LiquidTabBarMetrics.IndexAt(_centers.AsSpan(0, _count), startX);
        _dragTarget = _dragStartIndex;
        UpdateLean();
        SyncTabButtonBounds();
    }

    private void UpdateDrag(double localX)
    {
        if (!_dragging || _count == 0)
        {
            return;
        }
        ReadOnlySpan<double> centers = _centers.AsSpan(0, _count);
        double raw = _dragStartIndex + LiquidTabBarMetrics.IndexAt(centers, localX) - _dragFrom;
        double target = LiquidTabBarMetrics.Resist(raw, _count, centers);
        _dragTarget = target;

        bool fullMotion = IsFullMotion;
        bool forward = target >= (_edgeA.Value + _edgeB.Value) * 0.5;
        _edgeA.AnimateTo(target, forward ? LiquidTabBarMetrics.DragTrail : LiquidTabBarMetrics.DragLead, fullMotion);
        _edgeB.AnimateTo(target, forward ? LiquidTabBarMetrics.DragLead : LiquidTabBarMetrics.DragTrail, fullMotion);

        if (fullMotion)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateCanvas();
        }
    }

    private void EndDrag()
    {
        if (!_dragging)
        {
            return;
        }
        _dragging = false;
        _barRef.Current?.SetAttributeOverride("data-dragging", "false");
        SyncTabButtonBounds();
    }

    /// <summary>
    /// Computes the landing tab after a drag release: projects the release position forward by
    /// <see cref="LiquidTabBarMetrics.FlickHorizonSeconds"/> at its horizontal velocity, picks the nearest
    /// selectable tab, and guarantees that a flick of at least <see cref="LiquidTabBarMetrics.FlickVelocity"/> px/s
    /// advances at least one tab in the flick direction when available.
    /// </summary>
    internal int LandingIndex(double position, double velocityX)
    {
        if (_count == 0)
        {
            return -1;
        }
        ReadOnlySpan<double> centers = _centers.AsSpan(0, _count);
        double pitch = LiquidTabBarMetrics.PitchAt(centers, position);
        double projected = position + (velocityX / pitch) * LiquidTabBarMetrics.FlickHorizonSeconds;
        int target = NearestSelectable((int)Math.Round(Math.Clamp(projected, 0.0, _count - 1)));
        if (target == _dragOrigin && Math.Abs(velocityX) >= LiquidTabBarMetrics.FlickVelocity)
        {
            int next = Step(_currentItems, _dragOrigin, Math.Sign(velocityX), wrap: false);
            if (next >= 0)
            {
                target = next;
            }
        }
        return target;
    }

    private int NearestSelectable(int index)
    {
        for (int d = 0; d < _count; d++)
        {
            if (index - d >= 0 && IsSelectable(index - d))
            {
                return index - d;
            }
            if (index + d < _count && IsSelectable(index + d))
            {
                return index + d;
            }
        }
        return -1;
    }

    // ---- Selection & Keyboard Navigation -----------------------------------------------------------------------------

    private void SelectTab(int index, IReadOnlyList<LiquidTabBarItem> items, bool focusTab, bool fromKeyboard)
    {
        if (items.Count == 0)
        {
            return;
        }
        int clamped = Math.Clamp(index, 0, items.Count - 1);
        if (!items[clamped].IsEnabled)
        {
            return;
        }

        bool changed = clamped != _selectedIndex;
        bool isControlled = SelectedIndex.HasValue || !string.IsNullOrEmpty(SelectedValue);
        if (!isControlled)
        {
            _selectedIndex = clamped;
        }

        if (changed)
        {
            bool fullMotion = IsFullMotion;
            if (!isControlled)
            {
                SyncOpenTargets(items, animate: fullMotion);
                MoveLensTo(_selectedIndex, animate: fullMotion);
                UpdateLean();
                SyncTabButtonAccessibility();
                ComputeLayout(_boxWidth);
                SyncTabButtonBounds();
                InvalidateSurfaceLayout();
                if (fullMotion)
                {
                    EnsureAnimationLoop();
                }
                else
                {
                    InvalidateCanvas();
                }
            }

            var item = items[clamped];
            OnSelect?.Invoke(clamped, item);
            OnSelectedValueChange?.Invoke(item.EffectiveValue);
        }

        if (focusTab && clamped >= 0 && clamped < _tabRefs.Count)
        {
            _showFocusRing = fromKeyboard;
            _focusedIndex = clamped;
            _tabRefs[clamped].Current?.Focus();
            InvalidateCanvas();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        var items = _currentItems;
        if (items.Count == 0)
        {
            return;
        }
        int current = _focusedIndex >= 0 && _focusedIndex < items.Count ? _focusedIndex : _selectedIndex;
        int? target = e.Key switch
        {
            "ArrowLeft" => Step(items, current, -1, wrap: true),
            "ArrowRight" => Step(items, current, 1, wrap: true),
            "Home" => FirstEnabled(items, 0, 1),
            "End" => FirstEnabled(items, items.Count - 1, -1),
            _ => null,
        };

        if (target is { } next)
        {
            e.PreventDefault();
            if (next >= 0)
            {
                SelectTab(next, items, focusTab: true, fromKeyboard: true);
            }
            return;
        }

        if ((e.Key == "Enter" || e.Key == " " || e.Key == "Space") && current >= 0)
        {
            e.PreventDefault();
            SelectTab(current, items, focusTab: true, fromKeyboard: true);
        }
    }

    private void HandleTabFocus(int index)
    {
        _focusedIndex = index;
        // Show focus ring when focus arrives without an active pointer press on the bar.
        if (_pressPointerId < 0)
        {
            _showFocusRing = true;
        }
        InvalidateCanvas();
    }

    private void HandleTabBlur(int index)
    {
        if (_focusedIndex == index)
        {
            _focusedIndex = -1;
            _showFocusRing = false;
            InvalidateCanvas();
        }
    }

    private bool IsSelectable(int index)
        => index >= 0 && index < _currentItems.Count && _currentItems[index].IsEnabled;

    private static int Step(IReadOnlyList<LiquidTabBarItem> items, int from, int direction, bool wrap)
    {
        int count = items.Count;
        for (int i = 1; i <= count; i++)
        {
            int idx = from + direction * i;
            if (wrap)
            {
                idx = ((idx % count) + count) % count;
            }
            else if (idx < 0 || idx >= count)
            {
                return -1;
            }
            if (items[idx].IsEnabled)
            {
                return idx;
            }
        }
        return -1;
    }

    private static int FirstEnabled(IReadOnlyList<LiquidTabBarItem> items, int from, int direction)
    {
        for (int idx = from; idx >= 0 && idx < items.Count; idx += direction)
        {
            if (items[idx].IsEnabled)
            {
                return idx;
            }
        }
        return -1;
    }
}
