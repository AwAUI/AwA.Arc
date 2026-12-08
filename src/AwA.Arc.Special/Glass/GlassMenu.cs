using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Where a popup <see cref="GlassMenu"/> opens relative to its trigger anchor.</summary>
public enum GlassMenuPlacement
{
    BottomStart,
    BottomCenter,
    BottomEnd,
    TopStart,
    TopCenter,
    TopEnd,
}

/// <summary>One command row, section header, or separator inside <see cref="GlassMenu"/>.</summary>
public sealed class GlassMenuItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public string? Shortcut { get; set; }
    public bool IsDestructive { get; set; }
    public bool IsSeparator { get; set; }
    public bool IsHeader { get; set; }
    public bool IsEnabled { get; set; } = true;
    public object? Data { get; set; }
    public Action? OnClick { get; set; }

    /// <summary>Creates a horizontal separator item between command groups.</summary>
    public static GlassMenuItem Separator() => new() { IsSeparator = true };

    /// <summary>Creates a non-interactive section header label between command groups.</summary>
    public static GlassMenuItem Header(string label) => new() { Label = label ?? "", IsHeader = true, IsEnabled = false };
}

/// <summary>
/// A command menu on frosted glass: commands sit on a translucent surface that blurs and tints what lies behind it
/// (<see cref="DrawingContext.DrawBackdrop"/>), framed by a directional 1px specular edge light and pointer-tracked
/// surface sheen. One highlight pill of brighter glass glides from row to row on a snappy spring under the pointer or
/// keyboard focus, with a soft horizontal glow inside it that follows the pointer along the active row. Supports inline
/// and anchored popup modes, separators and section headers, shortcut keycaps, destructive rows, keyboard navigation
/// (ArrowUp/ArrowDown/Home/End/Enter/Space/Escape/Tab + letter typeahead), <see cref="NoBackdrop"/>, and
/// <see cref="ReduceTransparency"/> — with zero DOM rebuilds during hover, spring glide, or sheen motion.
/// </summary>
public sealed partial class GlassMenu : Component
{
    private static readonly IReadOnlyList<GlassMenuItem> s_defaultItems =
    [
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "⌘D" },
        new GlassMenuItem { Id = "share", Label = "Share link", Icon = ArcIcons.Share2, Shortcut = "⌘S" },
        new GlassMenuItem { Id = "move", Label = "Move to folder", Icon = ArcIcons.Folder, Shortcut = "⌘M" },
        GlassMenuItem.Separator(),
        new GlassMenuItem { Id = "archive", Label = "Archive", Icon = ArcIcons.Archive, Shortcut = "⌘E" },
        new GlassMenuItem { Id = "delete", Label = "Delete item", Icon = ArcIcons.Trash2, Shortcut = "⌘⌫", IsDestructive = true },
    ];

    // Durations matching TKCode.Arc MotionPresets (Fast=160ms, Standard=240ms, Considered=480ms)
    private const double FastDuration = 0.16;
    private const double StandardDuration = 0.24;
    private const double ConsideredDuration = 0.48;

    private readonly Ref<Element> _triggerRef = new();
    private readonly Ref<Element> _menuRef = new();
    private readonly Ref<Element> _paneRef = new();
    private readonly State<bool?> _isOpen = new((bool?)null);

    private Ref<Element>[] _itemRefs = [];
    private IReadOnlyList<GlassMenuItem> _resolvedItems = s_defaultItems;
    private float[] _rowOffsets = [];
    private float[] _rowHeights = [];

    private bool _initialized;
    private bool _pointerInside;
    private bool _pendingFocusMenu;
    private bool _pendingFocusFirst;

    // Active / focused row tracking (mutated imperatively — NEVER triggers Component.Build!)
    private int _activeIndex = -1;
    private int _focusedIndex = -1;
    private bool _highlightShown;

    // Spring-gliding highlight pill Y & Height (ArcSpring.Snappy)
    private double _hyVal;
    private double _hyVel;
    private double _hyTarget;
    private double _hhVal = GlassMenuMaterial.ItemHeight;
    private double _hhVel;
    private double _hhTarget = GlassMenuMaterial.ItemHeight;

    // Highlight opacity tween (Fast 160ms in/out)
    private double _hOpacity;
    private double _hOpacityTarget;

    // Highlight inner pointer glow X (ArcSpring.Smooth) & alpha (Fast 160ms in / Standard 240ms out)
    private double _glowX;
    private double _glowVx;
    private double _glowTargetX;
    private double _glowAlpha;
    private double _glowAlphaTarget;

    // Glass pane pointer sheen position (SheenFollow: 0.35s, 0 bounce) & alpha (Standard 240ms in / Considered 480ms out)
    private double _sheenX;
    private double _sheenY;
    private double _sheenVx;
    private double _sheenVy;
    private double _sheenTargetX;
    private double _sheenTargetY;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;

    // Popup enter animation (0 -> 1 over Fast 160ms: EnterOffset=4px, EnterScale=0.97)
    private double _enterProgress = 1.0;
    private bool _enterAnimating;
    private string? _appliedEnterTransform;
    private string? _appliedEnterOpacity;

    private IDisposable? _animTimer;

    /// <summary>Command rows, section headers, and separators rendered by the menu.</summary>
    public IReadOnlyList<GlassMenuItem>? Items { get; set; }

    /// <summary>Optional string data items (converted to command rows when <see cref="Items"/> is not supplied).</summary>
    public IEnumerable<string>? ItemsSource { get; set; }

    /// <summary>True to render inline on the page; false to render an anchor trigger button with a floating popup menu.</summary>
    public bool IsInline { get; set; } = true;

    /// <summary>Controlled open state when <see cref="IsInline"/> is false.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Initial uncontrolled open state when <see cref="IsInline"/> is false (default false).</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Raised when the popup menu opens or closes.</summary>
    public Action<bool>? OnOpenChanged { get; set; }

    /// <summary>Label shown on the trigger button when <see cref="IsInline"/> is false.</summary>
    public string TriggerLabel { get; set; } = "Actions";

    /// <summary>Visual variant of the popup trigger button (default <see cref="ButtonVariant.Secondary"/>).</summary>
    public ButtonVariant TriggerVariant { get; set; } = ButtonVariant.Secondary;

    /// <summary>Where the popup opens relative to its trigger anchor.</summary>
    public GlassMenuPlacement Placement { get; set; } = GlassMenuPlacement.BottomStart;

    /// <summary>Gap in px between trigger button and floating popup menu (default 8).</summary>
    public double AnchorGap { get; set; } = GlassMenuMaterial.DefaultAnchorGap;

    /// <summary>Minimum width of the menu surface in px (default 220).</summary>
    public float MinWidth { get; set; } = GlassMenuMaterial.DefaultMinWidth;

    /// <summary>Optional fixed width of the menu surface in px.</summary>
    public float? Width { get; set; }

    /// <summary>Backdrop blur radius in px (default 22, matching <c>GlassPaneToken.BlurRadius</c>).</summary>
    public double BlurRadius { get; set; } = GlassMenuMaterial.DefaultBlurRadius;

    /// <summary>Strength of the pointer sheen and localized edge glow (0..1; 0 turns both off).</summary>
    public double SheenIntensity { get; set; } = 1.0;

    /// <summary>Optional outer corner radius override in px; defaults to 20px (<c>RadiusStep20</c>) scaled by theme.</summary>
    public double? CornerRadius { get; set; }

    /// <summary>Disables compositor backdrop blur and paints the higher-opacity translucent fallback tint.</summary>
    public bool NoBackdrop { get; set; }

    /// <summary>Renders an opaque raised surface with a plain 1px border, solid highlight, no blur, and no glow/sheen.</summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Renders subtle translucent keycap badges for shortcut hints (default true).</summary>
    public bool ShowShortcutKeycaps { get; set; } = true;

    /// <summary>Enables clicking outside an open popup menu to dismiss it (default true).</summary>
    public bool LightDismiss { get; set; } = true;

    /// <summary>Optional initial highlighted row index (null by default, matching Arc inline menus).</summary>
    public int? DefaultHighlightedIndex { get; set; }

    /// <summary>Raised when a command row is invoked via click, tap, Enter, or Space.</summary>
    public Action<GlassMenuItem>? OnItemInvoked { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the blurred backdrop shows through the glass menu.</summary>
    public bool IsFrosted => !NoBackdrop && !ReduceTransparency;

    /// <summary>True under <see cref="ReduceTransparency"/>: opaque surface with plain border.</summary>
    public bool IsSolid => ReduceTransparency;

    /// <summary>True while the menu surface is visible (always true when <see cref="IsInline"/> is true).</summary>
    public bool IsMenuOpen => IsInline || (IsOpen ?? (_isOpen.Peek() ?? DefaultOpen));

    /// <summary>Index of the currently highlighted command row, or -1 if none.</summary>
    public int HighlightedIndex => _activeIndex;

    /// <summary>The currently highlighted command row, or null.</summary>
    public GlassMenuItem? HighlightedItem =>
        _activeIndex >= 0 && _activeIndex < _resolvedItems.Count ? _resolvedItems[_activeIndex] : null;

    internal double CurrentHighlightY => _hyVal;
    internal double TargetHighlightY => _hyTarget;
    internal double CurrentHighlightOpacity => _hOpacity;
    internal double CurrentGlowAlpha => _glowAlpha;
    internal double CurrentGlowX => _glowX;
    internal double CurrentSheenAlpha => _sheenAlpha;

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _pointerInside = false;
        _enterAnimating = false;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = ResolveItems();
        _resolvedItems = items;

        // Precompute deterministic layout geometry for rows (used before first measure & as fallback)
        var offsets = new float[items.Count];
        var heights = new float[items.Count];
        float curY = GlassMenuMaterial.MenuPadding;
        for (int i = 0; i < items.Count; i++)
        {
            offsets[i] = curY;
            float h = items[i].IsSeparator
                ? GlassMenuMaterial.SeparatorHeight
                : items[i].IsHeader
                    ? GlassMenuMaterial.HeaderHeight
                    : GlassMenuMaterial.ItemHeight;
            heights[i] = h;
            curY += h;
        }
        _rowOffsets = offsets;
        _rowHeights = heights;

        if (_itemRefs.Length != items.Count)
        {
            var nextRefs = new Ref<Element>[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                nextRefs[i] = i < _itemRefs.Length ? _itemRefs[i] : new Ref<Element>();
            }
            _itemRefs = nextRefs;
        }

        if (!_initialized)
        {
            _initialized = true;
            if (DefaultHighlightedIndex is { } initIdx && IsUsableIndex(initIdx))
            {
                _activeIndex = initIdx;
                _highlightShown = true;
                _hyVal = offsets[initIdx];
                _hyTarget = offsets[initIdx];
                _hhVal = heights[initIdx];
                _hhTarget = heights[initIdx];
                _hOpacity = 1.0;
                _hOpacityTarget = 1.0;
            }
        }
        else if (_activeIndex >= items.Count || (_activeIndex >= 0 && !IsUsable(items[_activeIndex])))
        {
            _activeIndex = -1;
            _highlightShown = false;
            _hOpacity = 0.0;
            _hOpacityTarget = 0.0;
        }

        bool open = IsInline || (IsOpen ?? (_isOpen.Value ?? DefaultOpen));
        float outerRadius = GlassMenuMaterial.ResolveOuterRadius(tokens, CornerRadius);
        float innerRadius = MathF.Max(0f, outerRadius - GlassMenuMaterial.MenuPadding);

        UseEffect(() =>
        {
            if (open)
            {
                if (_pendingFocusFirst)
                {
                    _pendingFocusFirst = false;
                    _pendingFocusMenu = false;
                    MoveToEnd(first: true);
                }
                else if (_pendingFocusMenu)
                {
                    _pendingFocusMenu = false;
                    _menuRef.Current?.Focus();
                }

                if (_enterAnimating)
                {
                    ApplyEnterStyle();
                    EnsureAnim();
                }
                else
                {
                    InvalidatePane();
                }
            }
            return null;
        }, open, tokens.IsDark, tokens.MotionLevel, NoBackdrop, ReduceTransparency, BlurRadius, SheenIntensity, outerRadius, items.Count);

        var containerChildren = new NodeList(3);

        if (!IsInline)
        {
            var trigger = BuildTrigger(open);
            containerChildren.Add(trigger);
        }

        if (open)
        {
            if (!IsInline && LightDismiss)
            {
                // Transparent light-dismiss catch layer behind the floating popup surface
                var dismiss = new Div
                {
                    Class = "fixed inset-0 z-40",
                    Style = "background: transparent;",
                    OnPointerDown = _ => ClosePopup(returnFocus: false),
                };
                dismiss.Attributes["aria-hidden"] = "true";
                dismiss.Attributes["data-slot"] = "arc-glass-menu-dismiss";
                containerChildren.Add(dismiss);
            }

            var menuSurface = BuildMenuSurface(items, outerRadius, innerRadius, tokens);
            if (!IsInline)
            {
                containerChildren.Add(WrapPopupPositioner(menuSurface));
            }
            else
            {
                containerChildren.Add(menuSurface);
            }
        }

        var root = new Div
        {
            Class = "relative inline-flex flex-col items-start",
            Children = containerChildren,
        };

        var styled = ArcSpecialParts.Style(
            root,
            "arc-glass-menu",
            "relative inline-flex flex-col",
            Class,
            Rest);
        styled.Attributes["data-open"] = open ? "true" : "false";
        styled.Attributes["data-frosted"] = IsFrosted ? "true" : "false";
        styled.Attributes["data-solid"] = IsSolid ? "true" : "false";
        return styled;
    }

    private Node BuildTrigger(bool open)
    {
        string variantClasses = TriggerVariant switch
        {
            ButtonVariant.Primary =>
                "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting",
            ButtonVariant.Ghost =>
                "bg-transparent text-secondary border-transparent hover:bg-surface-muted hover:text-foreground",
            ButtonVariant.Danger =>
                "bg-surface text-danger border-border hover:border-danger hover:bg-surface-muted",
            _ =>
                "bg-surface text-foreground border-border hover:bg-surface-muted hover:shadow-resting",
        };

        var trigger = new UIButton
        {
            Ref = _triggerRef,
            Class = ArcSpecialParts.Cn(
                "relative z-50 inline-flex shrink-0 items-center justify-center gap-2 rounded-control border font-medium whitespace-nowrap outline-none select-none cursor-pointer transition-colors " +
                "min-h-[var(--arc-control-md)] px-[var(--arc-btn-px-md)] text-sm " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                variantClasses),
            OnClick = _ => TogglePopup(focusFirstItem: false),
            OnKeyDown = HandleTriggerKeyDown,
            Children =
            [
                new UIText(TriggerLabel),
                ArcSpecialParts.Glyph(ArcIcons.ChevronDown, "size-3.5 opacity-70 pointer-events-none"),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-haspopup"] = "menu";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-slot"] = "arc-glass-menu-trigger";
        return trigger;
    }

    private Node WrapPopupPositioner(Node menuSurface)
    {
        double gap = double.IsFinite(AnchorGap) ? Math.Max(0.0, AnchorGap) : GlassMenuMaterial.DefaultAnchorGap;
        string posStyle = Placement switch
        {
            GlassMenuPlacement.BottomCenter => FormattableString.Invariant($"top: 100%; left: 50%; transform: translateX(-50%); margin-top: {gap:0.##}px;"),
            GlassMenuPlacement.BottomEnd => FormattableString.Invariant($"top: 100%; right: 0; margin-top: {gap:0.##}px;"),
            GlassMenuPlacement.TopStart => FormattableString.Invariant($"bottom: 100%; left: 0; margin-bottom: {gap:0.##}px;"),
            GlassMenuPlacement.TopCenter => FormattableString.Invariant($"bottom: 100%; left: 50%; transform: translateX(-50%); margin-bottom: {gap:0.##}px;"),
            GlassMenuPlacement.TopEnd => FormattableString.Invariant($"bottom: 100%; right: 0; margin-bottom: {gap:0.##}px;"),
            _ => FormattableString.Invariant($"top: 100%; left: 0; margin-top: {gap:0.##}px;"),
        };

        var pos = new Div
        {
            Class = "absolute z-50",
            Style = posStyle,
            Children = [menuSurface],
        };
        pos.Attributes["data-slot"] = "arc-glass-menu-popup";
        return pos;
    }

    private Node BuildMenuSurface(
        IReadOnlyList<GlassMenuItem> items,
        float outerRadius,
        float innerRadius,
        ArcDesignTokens tokens)
    {
        var glassPane = new DrawingSurface(ctx =>
        {
            var t = ArcThemeManager.PeekTokens();
            Rect box = ctx.ContentBox;
            Rect menuRect = Rect.FromLTRB(
                box.Left + GlassMenuMaterial.BleedLeft,
                box.Top + GlassMenuMaterial.BleedTop,
                box.Right - GlassMenuMaterial.BleedRight,
                box.Bottom - GlassMenuMaterial.BleedBottom);
            if (menuRect.Width <= 1f || menuRect.Height <= 1f)
            {
                menuRect = box;
            }

            float resolvedRadius = GlassMenuMaterial.ResolveOuterRadius(t, CornerRadius);
            GlassMenuOptics.PaintMenu(
                ctx.DrawingContext,
                menuRect,
                resolvedRadius,
                (float)SanitizeBlurRadius(BlurRadius),
                frosted: IsFrosted,
                isSolid: IsSolid,
                sheenLocalPos: new Point((float)_sheenX, (float)_sheenY),
                sheenAlpha: (float)_sheenAlpha,
                sheenIntensity: (float)SanitizeSheenIntensity(SheenIntensity),
                highlightY: (float)_hyVal,
                highlightH: (float)_hhVal,
                highlightOpacity: (float)_hOpacity,
                glowLocalX: (float)_glowX,
                glowAlpha: (float)_glowAlpha,
                tokens: t);
        })
        {
            Ref = _paneRef,
            ClipToBounds = false,
            AlwaysRepaint = true,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant(
                $"left: -{GlassMenuMaterial.BleedLeft:0}px; top: -{GlassMenuMaterial.BleedTop:0}px; right: -{GlassMenuMaterial.BleedRight:0}px; bottom: -{GlassMenuMaterial.BleedBottom:0}px;"),
        };
        glassPane.Attributes["data-slot"] = "arc-glass-menu-pane";

        var list = new Div
        {
            Class = "relative z-10 flex flex-col",
            Style = FormattableString.Invariant($"padding: {GlassMenuMaterial.MenuPadding:0}px;"),
        };

        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var item = items[i];

            if (item.IsSeparator)
            {
                string sepStyle = ReduceTransparency
                    ? FormattableString.Invariant($"height: {GlassMenuMaterial.SeparatorLineThickness:0}px;")
                    : FormattableString.Invariant(
                        $"height: {GlassMenuMaterial.SeparatorLineThickness:0}px; background: {(tokens.IsDark ? "rgba(255,255,255,0.12)" : "rgba(0,0,0,0.11)")};");
                var sepLine = new Div
                {
                    Class = ReduceTransparency ? "w-full bg-border" : "w-full",
                    Style = sepStyle,
                };
                var sep = new Div
                {
                    Ref = _itemRefs[i],
                    Class = "flex items-center pointer-events-none",
                    Style = FormattableString.Invariant(
                        $"height: {GlassMenuMaterial.SeparatorHeight:0}px; padding: {GlassMenuMaterial.SeparatorMarginY:0}px {GlassMenuMaterial.SeparatorMarginX:0}px;"),
                    Children = [sepLine],
                };
                sep.Attributes["role"] = "separator";
                sep.Attributes["data-slot"] = "arc-glass-menu-separator";
                list.Children.Add(sep);
                continue;
            }

            if (item.IsHeader)
            {
                var header = new Div
                {
                    Ref = _itemRefs[i],
                    Class = "flex items-end pointer-events-none select-none",
                    Style = FormattableString.Invariant(
                        $"height: {GlassMenuMaterial.HeaderHeight:0}px; padding: 6px {GlassMenuMaterial.ItemPaddingX:0}px 3px {GlassMenuMaterial.ItemPaddingX:0}px;"),
                    Children =
                    [
                        new UIText(item.Label)
                        {
                            Class = "text-[11px] font-semibold tracking-wider uppercase text-muted truncate",
                        },
                    ],
                };
                header.Attributes["role"] = "presentation";
                header.Attributes["data-slot"] = "arc-glass-menu-header";
                list.Children.Add(header);
                continue;
            }

            bool isHighlighted = i == _activeIndex;
            var leftNodes = new NodeList(2);
            if (item.Icon is not null)
            {
                var iconSvg = ArcSpecialParts.Glyph(item.Icon, "size-4 shrink-0 pointer-events-none");
                iconSvg.Style = "margin-right: 10px;";
                leftNodes.Add(iconSvg);
            }
            leftNodes.Add(new UIText(item.Label)
            {
                Class = "font-normal truncate",
                Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px; line-height: 1.25;"),
            });

            var rowChildren = new NodeList(2);
            rowChildren.Add(new Div { Class = "flex items-center min-w-0 flex-1", Children = leftNodes });

            if (!string.IsNullOrEmpty(item.Shortcut))
            {
                if (ShowShortcutKeycaps)
                {
                    string keycapBg = tokens.IsDark
                        ? "rgba(255,255,255,0.08)"
                        : ReduceTransparency ? "rgba(0,0,0,0.04)" : "rgba(255,255,255,0.28)";
                    string keycapBorder = tokens.IsDark
                        ? "rgba(255,255,255,0.14)"
                        : "rgba(0,0,0,0.10)";
                    var keycap = new Div
                    {
                        Class = "inline-flex items-center justify-center shrink-0 text-secondary font-medium select-none",
                        Style = FormattableString.Invariant(
                            $"margin-left: 16px; padding: 2px 6px; border-radius: 6px; font-size: 11px; line-height: 1.2; opacity: 0.82; background: {keycapBg}; border: 1px solid {keycapBorder};"),
                        Children = [new UIText(item.Shortcut)],
                    };
                    keycap.Attributes["data-slot"] = "arc-glass-menu-shortcut";
                    rowChildren.Add(keycap);
                }
                else
                {
                    var shortcutText = new UIText(item.Shortcut)
                    {
                        Class = "text-muted shrink-0",
                        Style = FormattableString.Invariant($"margin-left: 16px; font-size: {tokens.TypeXS:0.##}px; line-height: 1.2;"),
                    };
                    shortcutText.Attributes["data-slot"] = "arc-glass-menu-shortcut";
                    rowChildren.Add(shortcutText);
                }
            }

            string rowColorClass = item.IsDestructive
                ? "text-danger"
                : isHighlighted
                    ? "text-foreground"
                    : "text-secondary";

            var btnStyle = new StringBuilder();
            btnStyle.Append(FormattableString.Invariant(
                $"height: {GlassMenuMaterial.ItemHeight:0}px; padding: 0 {GlassMenuMaterial.ItemPaddingX:0}px; border-radius: {innerRadius:0.##}px; background: transparent;"));
            if (!item.IsEnabled)
            {
                btnStyle.Append(" opacity: 0.45;");
            }

            var btn = new UIButton
            {
                Ref = _itemRefs[i],
                Disabled = !item.IsEnabled,
                Style = btnStyle.ToString(),
                Class = ArcSpecialParts.Cn(
                    "flex w-full items-center justify-between text-left outline-none select-none",
                    item.IsEnabled ? "cursor-pointer" : "cursor-not-allowed",
                    rowColorClass),
                OnPointerEnter = e => HandleRowPointerEnter(idx, e),
                OnPointerMove = e => HandleRowPointerMove(idx, e),
                OnFocus = _ => HandleRowFocus(idx),
                OnBlur = _ => HandleRowBlur(idx),
                OnClick = _ => InvokeItem(idx),
                Children = rowChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "menuitem";
            btn.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
            btn.Attributes["data-destructive"] = item.IsDestructive ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-glass-menu-item";
            list.Children.Add(btn);
        }

        var surfaceStyle = new StringBuilder();
        float minW = float.IsFinite(MinWidth) && MinWidth > 0f ? MinWidth : GlassMenuMaterial.DefaultMinWidth;
        if (Width is { } fixedW && float.IsFinite(fixedW) && fixedW > 0f)
        {
            surfaceStyle.Append(FormattableString.Invariant($"width: {fixedW:0.##}px;"));
        }
        else
        {
            surfaceStyle.Append(FormattableString.Invariant($"min-width: {minW:0.##}px;"));
        }
        surfaceStyle.Append(FormattableString.Invariant($" border-radius: {outerRadius:0.##}px; transform-origin: 50% 0%;"));

        var menuSurface = new Div
        {
            Ref = _menuRef,
            TabIndex = 0,
            Style = surfaceStyle.ToString(),
            Class = "relative select-none outline-none text-foreground",
            OnPointerEnter = HandleMenuPointerEnter,
            OnPointerMove = HandleMenuPointerMove,
            OnPointerLeave = HandleMenuPointerLeave,
            OnFocusOut = HandleMenuFocusOut,
            OnKeyDown = HandleMenuKeyDown,
            Children = [glassPane, list],
        };
        menuSurface.Attributes["role"] = "menu";
        menuSurface.Attributes["data-slot"] = "arc-glass-menu-surface";
        return menuSurface;
    }

    // ---- Pointer Handling ----

    private void HandleMenuPointerEnter(PointerEvent e)
    {
        _pointerInside = true;
        UpdatePaneSheen(e.Position);
    }

    private void HandleMenuPointerMove(PointerEvent e)
    {
        _pointerInside = true;
        UpdatePaneSheen(e.Position);

        if (_menuRef.Current is not { } menuEl)
        {
            return;
        }
        var menuRect = GetBounds(menuEl);
        if (menuRect.Width <= 0f || menuRect.Height <= 0f)
        {
            return;
        }

        float localX = e.Position.X - menuRect.Left;
        float localY = e.Position.Y - menuRect.Top;
        int hitIdx = HitTestRow(localY);
        if (hitIdx >= 0 && IsUsableIndex(hitIdx))
        {
            SetActive(hitIdx, animate: true);
            SetGlowTarget(localX);
        }
        else
        {
            // Over menu padding, separator, header, or disabled row:
            // highlight stays on the last row until pointer leaves, while inner glow fades out.
            SetGlowTarget(null);
        }
        EnsureAnim();
    }

    private void HandleMenuPointerLeave(PointerEvent _)
    {
        _pointerInside = false;
        ClearPaneSheen();
        SetGlowTarget(null);

        if (_focusedIndex >= 0 && IsUsableIndex(_focusedIndex))
        {
            // Keyboard still owns focus on a row: glide highlight back to the focused row.
            SetActive(_focusedIndex, animate: true);
        }
        else
        {
            SetActive(-1, animate: true);
        }
        EnsureAnim();
    }

    private void HandleRowPointerEnter(int idx, PointerEvent e)
    {
        _pointerInside = true;
        UpdatePaneSheen(e.Position);
        if (IsUsableIndex(idx))
        {
            SetActive(idx, animate: true);
            if (_menuRef.Current is { } menuEl)
            {
                var r = GetBounds(menuEl);
                SetGlowTarget(e.Position.X - r.Left);
            }
            EnsureAnim();
        }
    }

    private void HandleRowPointerMove(int idx, PointerEvent e)
    {
        if (!IsUsableIndex(idx))
        {
            return;
        }
        if (_activeIndex != idx)
        {
            SetActive(idx, animate: true);
        }
        if (_menuRef.Current is { } menuEl)
        {
            var r = GetBounds(menuEl);
            SetGlowTarget(e.Position.X - r.Left);
        }
        EnsureAnim();
    }

    private void HandleRowFocus(int idx)
    {
        if (!IsUsableIndex(idx))
        {
            return;
        }
        _focusedIndex = idx;
        SetActive(idx, animate: true);
        EnsureAnim();
    }

    private void HandleRowBlur(int idx)
    {
        if (_focusedIndex == idx)
        {
            _focusedIndex = -1;
        }
    }

    private void HandleMenuFocusOut(FocusEvent _)
    {
        // If focus left the entire menu and the pointer is outside, hide highlight.
        var focused = Root?.FocusManager.FocusedElement;
        bool focusStillInside = focused is not null && _menuRef.Current is { } menuEl && IsDescendantOrSelf(menuEl, focused);
        if (!focusStillInside)
        {
            _focusedIndex = -1;
            if (!_pointerInside)
            {
                SetActive(-1, animate: true);
                EnsureAnim();
            }
        }
    }

    // ---- Keyboard Navigation ----

    private void HandleTriggerKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            if (!IsMenuOpen)
            {
                e.PreventDefault();
                OpenPopup(focusFirstItem: true);
            }
        }
        else if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            if (!IsMenuOpen)
            {
                e.PreventDefault();
                OpenPopup(focusFirstItem: true);
            }
        }
        else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && IsMenuOpen)
        {
            e.PreventDefault();
            ClosePopup(returnFocus: true);
        }
    }

    private void HandleMenuKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                Move(1);
                return;
            case "ArrowUp":
                e.PreventDefault();
                Move(-1);
                return;
            case "Home":
                e.PreventDefault();
                MoveToEnd(first: true);
                return;
            case "End":
                e.PreventDefault();
                MoveToEnd(first: false);
                return;
            case "Enter":
            case " ":
                if (_activeIndex >= 0 && IsUsableIndex(_activeIndex))
                {
                    e.PreventDefault();
                    InvokeItem(_activeIndex);
                }
                return;
            case "Escape":
                if (!IsInline && IsMenuOpen)
                {
                    e.PreventDefault();
                    ClosePopup(returnFocus: true);
                }
                return;
            case "Tab":
                if (!IsInline && IsMenuOpen)
                {
                    ClosePopup(returnFocus: false);
                }
                return;
        }

        // Single-character typeahead: jump to the next usable item starting with that letter (wrapping).
        string? typed = !string.IsNullOrEmpty(e.Text) ? e.Text : e.Key;
        if (!string.IsNullOrWhiteSpace(typed) && typed.Length == 1 && !char.IsControl(typed[0]))
        {
            if (TryTypeahead(typed[0]))
            {
                e.PreventDefault();
            }
        }
    }

    private void Move(int direction)
    {
        var usable = CollectUsableIndices();
        if (usable.Count == 0)
        {
            return;
        }

        int pos = _activeIndex >= 0 ? usable.IndexOf(_activeIndex) : -1;
        int nextPos = pos < 0
            ? (direction > 0 ? 0 : usable.Count - 1)
            : (pos + direction + usable.Count) % usable.Count;
        FocusRow(usable[nextPos]);
    }

    private void MoveToEnd(bool first)
    {
        var usable = CollectUsableIndices();
        if (usable.Count == 0)
        {
            return;
        }
        FocusRow(first ? usable[0] : usable[^1]);
    }

    private bool TryTypeahead(char letter)
    {
        var usable = CollectUsableIndices();
        if (usable.Count == 0)
        {
            return false;
        }
        char upper = char.ToUpperInvariant(letter);
        int startPos = _activeIndex >= 0 ? usable.IndexOf(_activeIndex) : -1;
        for (int step = 1; step <= usable.Count; step++)
        {
            int idx = usable[(startPos + step + usable.Count) % usable.Count];
            string label = _resolvedItems[idx].Label;
            if (!string.IsNullOrEmpty(label) && char.ToUpperInvariant(label[0]) == upper)
            {
                FocusRow(idx);
                return true;
            }
        }
        return false;
    }

    private void FocusRow(int idx)
    {
        if (!IsUsableIndex(idx))
        {
            return;
        }
        _focusedIndex = idx;
        SetActive(idx, animate: true);
        if (idx < _itemRefs.Length && _itemRefs[idx].Current is { } el)
        {
            el.Focus();
        }
        EnsureAnim();
    }

    private void InvokeItem(int idx)
    {
        if (!IsUsableIndex(idx))
        {
            return;
        }
        var item = _resolvedItems[idx];
        item.OnClick?.Invoke();
        OnItemInvoked?.Invoke(item);
        if (!IsInline && IsMenuOpen)
        {
            ClosePopup(returnFocus: true);
        }
    }

    // ---- Popup Open / Close ----

    /// <summary>Opens the menu when <see cref="IsInline"/> is false.</summary>
    public void OpenPopup(bool focusFirstItem = false)
    {
        if (IsInline || IsMenuOpen)
        {
            return;
        }
        _pendingFocusFirst = focusFirstItem;
        _pendingFocusMenu = !focusFirstItem;
        _pointerInside = false;
        _focusedIndex = -1;
        SetActive(-1, animate: false);

        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (full)
        {
            _enterProgress = 0.0;
            _enterAnimating = true;
        }
        else
        {
            _enterProgress = 1.0;
            _enterAnimating = false;
        }

        if (IsOpen is null)
        {
            _isOpen.Value = true;
        }
        OnOpenChanged?.Invoke(true);
    }

    /// <summary>Closes the popup menu when <see cref="IsInline"/> is false.</summary>
    public void ClosePopup(bool returnFocus = true)
    {
        if (IsInline || !IsMenuOpen)
        {
            return;
        }
        _pointerInside = false;
        _focusedIndex = -1;
        _enterAnimating = false;
        _enterProgress = 1.0;
        _sheenAlpha = 0.0;
        _sheenAlphaTarget = 0.0;
        _glowAlpha = 0.0;
        _glowAlphaTarget = 0.0;
        SetActive(-1, animate: false);

        if (returnFocus)
        {
            _triggerRef.Current?.Focus();
        }
        if (IsOpen is null)
        {
            _isOpen.Value = false;
        }
        OnOpenChanged?.Invoke(false);
    }

    /// <summary>Toggles the popup menu open/closed when <see cref="IsInline"/> is false.</summary>
    public void TogglePopup(bool focusFirstItem = false)
    {
        if (IsMenuOpen)
        {
            ClosePopup(returnFocus: true);
        }
        else
        {
            OpenPopup(focusFirstItem);
        }
    }

    // ---- Highlight & Optical State (Zero DOM Rebuilds) ----

    private void SetActive(int idx, bool animate)
    {
        int oldIdx = _activeIndex;
        if (oldIdx != idx)
        {
            _activeIndex = idx;
            UpdateRowHighlightVisual(oldIdx, highlighted: false);
            UpdateRowHighlightVisual(idx, highlighted: true);
        }

        var level = ArcThemeManager.Peek().MotionLevel;
        if (idx < 0 || !IsUsableIndex(idx))
        {
            if (!_highlightShown)
            {
                return;
            }
            _highlightShown = false;
            SetGlowTarget(null);
            if (level == ArcMotionLevel.Off || !animate)
            {
                _hOpacity = 0.0;
                _hOpacityTarget = 0.0;
            }
            else
            {
                _hOpacityTarget = 0.0;
            }
            InvalidatePane();
            return;
        }

        var (rowY, rowH) = GetRowMetrics(idx);
        if (_highlightShown && animate && level == ArcMotionLevel.Full && _hOpacity > 0.05)
        {
            _hyTarget = rowY;
            _hhTarget = rowH;
        }
        else
        {
            _hyVal = rowY;
            _hyTarget = rowY;
            _hyVel = 0.0;
            _hhVal = rowH;
            _hhTarget = rowH;
            _hhVel = 0.0;
        }

        _highlightShown = true;
        if (level == ArcMotionLevel.Off || !animate)
        {
            _hOpacity = 1.0;
            _hOpacityTarget = 1.0;
        }
        else
        {
            _hOpacityTarget = 1.0;
        }
        InvalidatePane();
    }

    private void UpdateRowHighlightVisual(int idx, bool highlighted)
    {
        if (idx < 0 || idx >= _itemRefs.Length || idx >= _resolvedItems.Count)
        {
            return;
        }
        var el = _itemRefs[idx].Current;
        if (el is null)
        {
            return;
        }
        var item = _resolvedItems[idx];
        if (item.IsSeparator || item.IsHeader)
        {
            return;
        }

        el.SetAttributeOverride("data-highlighted", highlighted ? "true" : "false");
        if (!item.IsDestructive && item.IsEnabled)
        {
            var tokens = ArcThemeManager.PeekTokens();
            el.SetStyleOverride("color", ArcSpecialParts.CssColor(highlighted ? tokens.Foreground : tokens.TextSecondary));
        }
    }

    private void SetGlowTarget(double? localX)
    {
        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (localX is { } x && full && !ReduceTransparency)
        {
            if (_glowAlpha <= 0.001)
            {
                _glowX = x;
                _glowVx = 0.0;
            }
            _glowTargetX = x;
            _glowAlphaTarget = 1.0;
            return;
        }

        if (_glowAlphaTarget > 0.0 || _glowAlpha > 0.0)
        {
            if (full)
            {
                _glowAlphaTarget = 0.0;
            }
            else
            {
                _glowAlpha = 0.0;
                _glowAlphaTarget = 0.0;
            }
        }
    }

    private void UpdatePaneSheen(Point pointerPos)
    {
        if (_menuRef.Current is not { } menuEl)
        {
            return;
        }
        var rect = GetBounds(menuEl);
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        double intensity = SanitizeSheenIntensity(SheenIntensity);
        if (full && intensity > 0.0 && !ReduceTransparency)
        {
            double lx = Math.Clamp(pointerPos.X - rect.Left, 0.0, rect.Width);
            double ly = Math.Clamp(pointerPos.Y - rect.Top, 0.0, rect.Height);
            if (_sheenAlpha <= 0.001)
            {
                _sheenX = lx;
                _sheenY = ly;
                _sheenVx = 0.0;
                _sheenVy = 0.0;
            }
            _sheenTargetX = lx;
            _sheenTargetY = ly;
            _sheenAlphaTarget = 1.0;
        }
        else
        {
            _sheenAlpha = 0.0;
            _sheenAlphaTarget = 0.0;
        }
        EnsureAnim();
    }

    private void ClearPaneSheen()
    {
        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (full)
        {
            _sheenAlphaTarget = 0.0;
        }
        else
        {
            _sheenAlpha = 0.0;
            _sheenAlphaTarget = 0.0;
        }
    }

    // ---- Animation Loop (Single Frame Clock, Zero DOM Rebuilds) ----

    private void EnsureAnim()
    {
        var level = ArcThemeManager.Peek().MotionLevel;
        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _hyVal = _hyTarget;
            _hyVel = 0.0;
            _hhVal = _hhTarget;
            _hhVel = 0.0;
            _hOpacity = _hOpacityTarget;
            _glowX = _glowTargetX;
            _glowVx = 0.0;
            _glowAlpha = 0.0;
            _glowAlphaTarget = 0.0;
            _sheenX = _sheenTargetX;
            _sheenY = _sheenTargetY;
            _sheenVx = 0.0;
            _sheenVy = 0.0;
            _sheenAlpha = 0.0;
            _sheenAlphaTarget = 0.0;
            _enterProgress = 1.0;
            _enterAnimating = false;
            ApplyEnterStyle();
            InvalidatePane();
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        if (!NeedsStep())
        {
            ApplyEnterStyle();
            InvalidatePane();
            return;
        }

        ScheduleTick();
    }

    private bool NeedsStep()
    {
        return Math.Abs(_hyVal - _hyTarget) >= 0.05
            || Math.Abs(_hyVel) >= 0.05
            || Math.Abs(_hhVal - _hhTarget) >= 0.05
            || Math.Abs(_hhVel) >= 0.05
            || Math.Abs(_hOpacity - _hOpacityTarget) >= 0.002
            || Math.Abs(_glowX - _glowTargetX) >= 0.1
            || Math.Abs(_glowVx) >= 0.1
            || Math.Abs(_glowAlpha - _glowAlphaTarget) >= 0.002
            || Math.Abs(_sheenX - _sheenTargetX) >= 0.1
            || Math.Abs(_sheenY - _sheenTargetY) >= 0.1
            || Math.Abs(_sheenVx) >= 0.1
            || Math.Abs(_sheenVy) >= 0.1
            || Math.Abs(_sheenAlpha - _sheenAlphaTarget) >= 0.002
            || _enterAnimating;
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
            bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

            // 1. Highlight pill Y & Height on ArcSpring.Snappy (Full motion only)
            bool hyMoving = false;
            bool hhMoving = false;
            if (full)
            {
                hyMoving = ArcSpecialParts.StepSpring(ref _hyVal, ref _hyVel, _hyTarget, dt, in ArcMotionPresets.Snappy);
                hhMoving = ArcSpecialParts.StepSpring(ref _hhVal, ref _hhVel, _hhTarget, dt, in ArcMotionPresets.Snappy);
                if (!hyMoving) { _hyVal = _hyTarget; _hyVel = 0.0; }
                if (!hhMoving) { _hhVal = _hhTarget; _hhVel = 0.0; }
            }
            else
            {
                _hyVal = _hyTarget;
                _hyVel = 0.0;
                _hhVal = _hhTarget;
                _hhVel = 0.0;
            }

            // 2. Highlight opacity fade (Fast 160ms)
            bool hoMoving = StepLinear(ref _hOpacity, _hOpacityTarget, dt, FastDuration);

            // 3. Highlight inner pointer glow X (ArcSpring.Smooth) & alpha (Fast in / Standard out)
            bool gxMoving = false;
            bool gaMoving = false;
            if (full && !ReduceTransparency)
            {
                gxMoving = ArcSpecialParts.StepSpring(ref _glowX, ref _glowVx, _glowTargetX, dt, in ArcMotionPresets.Smooth);
                if (!gxMoving) { _glowX = _glowTargetX; _glowVx = 0.0; }
                double gDur = _glowAlphaTarget > _glowAlpha ? FastDuration : StandardDuration;
                gaMoving = StepLinear(ref _glowAlpha, _glowAlphaTarget, dt, gDur);
            }
            else
            {
                _glowX = _glowTargetX;
                _glowVx = 0.0;
                _glowAlpha = 0.0;
                _glowAlphaTarget = 0.0;
            }

            // 4. Pane pointer sheen position (SheenFollow) & alpha (Standard in / Considered out)
            bool sxMoving = false;
            bool syMoving = false;
            bool saMoving = false;
            if (full && !ReduceTransparency)
            {
                sxMoving = ArcSpecialParts.StepSpring(ref _sheenX, ref _sheenVx, _sheenTargetX, dt, in GlassOpticalPainter.SheenFollow);
                syMoving = ArcSpecialParts.StepSpring(ref _sheenY, ref _sheenVy, _sheenTargetY, dt, in GlassOpticalPainter.SheenFollow);
                if (!sxMoving) { _sheenX = _sheenTargetX; _sheenVx = 0.0; }
                if (!syMoving) { _sheenY = _sheenTargetY; _sheenVy = 0.0; }
                double sDur = _sheenAlphaTarget > _sheenAlpha ? StandardDuration : ConsideredDuration;
                saMoving = StepLinear(ref _sheenAlpha, _sheenAlphaTarget, dt, sDur);
            }
            else
            {
                _sheenAlpha = 0.0;
                _sheenAlphaTarget = 0.0;
            }

            // 5. Popup enter motion (EnterOffset=4px, EnterScale=0.97 -> settled)
            bool enterMoving = false;
            if (_enterAnimating)
            {
                _enterProgress = Math.Min(1.0, _enterProgress + dt / FastDuration);
                if (_enterProgress >= 0.999)
                {
                    _enterProgress = 1.0;
                    _enterAnimating = false;
                }
                else
                {
                    enterMoving = true;
                }
                ApplyEnterStyle();
            }

            InvalidatePane();

            if (hyMoving || hhMoving || hoMoving || gxMoving || gaMoving || sxMoving || syMoving || saMoving || enterMoving)
            {
                ScheduleTick();
            }
        });
    }

    private void ApplyEnterStyle()
    {
        if (_menuRef.Current is not { } menuEl)
        {
            return;
        }
        if (!_enterAnimating || _enterProgress >= 0.999)
        {
            if (_appliedEnterTransform is not null)
            {
                _appliedEnterTransform = null;
                menuEl.SetStyleOverride("transform", null);
            }
            if (_appliedEnterOpacity is not null)
            {
                _appliedEnterOpacity = null;
                menuEl.SetStyleOverride("opacity", null);
            }
            return;
        }

        // Smooth ease-out cubic for popup entry (EnterOffset = 4px, EnterScale = 0.97)
        double t = 1.0 - Math.Pow(1.0 - _enterProgress, 3.0);
        double offsetY = (1.0 - t) * (IsTopPlacement() ? 4.0 : -4.0);
        double scale = 0.97 + 0.03 * t;
        string transform = FormattableString.Invariant($"translateY({offsetY:0.##}px) scale({scale:0.###})");
        string opacity = FormattableString.Invariant($"{t:0.###}");

        if (!string.Equals(_appliedEnterTransform, transform, StringComparison.Ordinal))
        {
            _appliedEnterTransform = transform;
            menuEl.SetStyleOverride("transform", transform);
        }
        if (!string.Equals(_appliedEnterOpacity, opacity, StringComparison.Ordinal))
        {
            _appliedEnterOpacity = opacity;
            menuEl.SetStyleOverride("opacity", opacity);
        }
    }

    private bool IsTopPlacement() =>
        Placement is GlassMenuPlacement.TopStart or GlassMenuPlacement.TopCenter or GlassMenuPlacement.TopEnd;

    private void InvalidatePane() => (_paneRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- Helpers ----

    private IReadOnlyList<GlassMenuItem> ResolveItems()
    {
        if (Items is { Count: > 0 } custom)
        {
            return custom;
        }
        if (ItemsSource is not null)
        {
            var list = new List<GlassMenuItem>();
            foreach (string label in ItemsSource)
            {
                list.Add(new GlassMenuItem
                {
                    Id = label,
                    Label = label,
                    Data = label,
                });
            }
            if (list.Count > 0)
            {
                return list;
            }
        }
        return s_defaultItems;
    }

    private (double Y, double Height) GetRowMetrics(int idx)
    {
        if (idx >= 0 && idx < _itemRefs.Length && _itemRefs[idx].Current is { } itemEl && _menuRef.Current is { } menuEl)
        {
            var mRect = GetBounds(menuEl);
            var iRect = GetBounds(itemEl);
            if (mRect.Height > 0f && iRect.Height > 0f)
            {
                return (iRect.Top - mRect.Top, iRect.Height);
            }
        }
        if (idx >= 0 && idx < _rowOffsets.Length && idx < _rowHeights.Length)
        {
            return (_rowOffsets[idx], _rowHeights[idx]);
        }
        return (GlassMenuMaterial.MenuPadding, GlassMenuMaterial.ItemHeight);
    }

    private int HitTestRow(float localY)
    {
        if (_menuRef.Current is { } menuEl)
        {
            var mRect = GetBounds(menuEl);
            if (mRect.Height > 0f)
            {
                for (int i = 0; i < _itemRefs.Length; i++)
                {
                    if (_itemRefs[i].Current is not { } itemEl)
                    {
                        continue;
                    }
                    var iRect = GetBounds(itemEl);
                    if (iRect.Height <= 0f)
                    {
                        continue;
                    }
                    float top = iRect.Top - mRect.Top;
                    if (localY >= top && localY < top + iRect.Height)
                    {
                        return i;
                    }
                }
            }
        }

        for (int i = 0; i < _rowOffsets.Length; i++)
        {
            if (localY >= _rowOffsets[i] && localY < _rowOffsets[i] + _rowHeights[i])
            {
                return i;
            }
        }
        return -1;
    }

    private List<int> CollectUsableIndices()
    {
        var list = new List<int>(_resolvedItems.Count);
        for (int i = 0; i < _resolvedItems.Count; i++)
        {
            if (IsUsable(_resolvedItems[i]))
            {
                list.Add(i);
            }
        }
        return list;
    }

    private bool IsUsableIndex(int idx) => idx >= 0 && idx < _resolvedItems.Count && IsUsable(_resolvedItems[idx]);

    private static bool IsUsable(GlassMenuItem item) => !item.IsSeparator && !item.IsHeader && item.IsEnabled;

    private static Rect GetBounds(Element el)
    {
        var rect = el.BoundingRect;
        return rect.IsFinite && rect.Width > 0f ? rect : el.GetBoundingClientRect();
    }

    private static bool IsDescendantOrSelf(Element ancestor, Element candidate)
    {
        for (Element? cur = candidate; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor))
            {
                return true;
            }
        }
        return false;
    }

    private static bool StepLinear(ref double value, double target, double dt, double duration)
    {
        double diff = target - value;
        if (Math.Abs(diff) < 0.002)
        {
            value = target;
            return false;
        }
        double step = dt / Math.Max(0.01, duration);
        value = diff > 0
            ? Math.Min(target, value + step)
            : Math.Max(target, value - step);
        if (Math.Abs(target - value) < 0.002)
        {
            value = target;
            return false;
        }
        return true;
    }

    private static double SanitizeBlurRadius(double v) => double.IsFinite(v) ? Math.Max(0.0, v) : GlassMenuMaterial.DefaultBlurRadius;
    private static double SanitizeSheenIntensity(double v) => double.IsFinite(v) ? Math.Clamp(v, 0.0, 1.0) : 1.0;
}
