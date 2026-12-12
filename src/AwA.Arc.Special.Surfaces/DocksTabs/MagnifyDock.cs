using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// One app launcher entry (or divider separator when <see cref="IsSeparator"/> is true)
/// inside <see cref="MagnifyDock"/>.
/// </summary>
public sealed class MagnifyDockItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public Color? AccentColor { get; set; }
    public Color? ForegroundColor { get; set; }
    public bool IsRunning { get; set; }
    public bool IsSeparator { get; set; }
    public Node? Content { get; set; }

    /// <summary>Creates a vertical divider separator between dock icon groups.</summary>
    public static MagnifyDockItem Separator(string id = "") => new() { Id = id, IsSeparator = true };
}

/// <summary>
/// A macOS-inspired desktop app dock whose icons swell in a smooth spring-damped raised-cosine bell wave
/// under the pointer or keyboard focus (matching <c>TKCode.Arc.MagnifyDock</c> and <c>MagnifyDockModel</c>),
/// with a dynamically expanding frosted-glass shelf (<see cref="DrawingContext.DrawBackdrop"/> + 1px specular rim),
/// bottom-anchored icon scaling &amp; reflow, spring-animated 3-hop launch bounce, floating tooltip pill,
/// running-app indicator dots, divider separators, and roving-tabindex keyboard navigation — all animated
/// with ZERO per-frame DOM rebuilds via <see cref="DrawingSurface"/> and imperative <see cref="Element.SetStyleOverride"/>.
/// </summary>
public sealed partial class MagnifyDock : Component
{
    private const double LabelFadeSeconds = 0.12;
    private const double LabelSpace = 44.0;
    private const double SheenFadeInSeconds = 0.22;
    private const double SheenFadeOutSeconds = 0.28;

    private static readonly IReadOnlyList<MagnifyDockItem> s_defaultItems =
    [
        new MagnifyDockItem { Id = "files", Label = "Files", Glyph = ArcIcons.Folder, IsRunning = true },
        new MagnifyDockItem { Id = "mail", Label = "Mail", Glyph = ArcIcons.Mail },
        new MagnifyDockItem { Id = "calendar", Label = "Calendar", Glyph = ArcIcons.Calendar },
        new MagnifyDockItem { Id = "notes", Label = "Notes", Glyph = ArcIcons.PenLine },
        new MagnifyDockItem { Id = "music", Label = "Music", Glyph = ArcIcons.Music },
        new MagnifyDockItem { Id = "photos", Label = "Photos", Glyph = ArcIcons.Image },
        new MagnifyDockItem { Id = "terminal", Label = "Terminal", Glyph = ArcIcons.Terminal, IsRunning = true },
        new MagnifyDockItem { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings },
    ];

    private readonly MagnifyDockModel _model = new();
    private readonly Ref<Element> _dockRef = new();
    private readonly Ref<Element> _shelfSurfaceRef = new();
    private readonly HashSet<string> _launchedIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _lastPropRunning = new(StringComparer.Ordinal);

    private IReadOnlyList<MagnifyDockItem> _activeItems = s_defaultItems;
    private bool _usingDefaultItems = true;
    private Ref<Element>[] _itemRefs = [];
    private Ref<Element>[] _tooltipRefs = [];
    private string?[] _appliedItemTransforms = [];
    private string?[] _appliedTooltipTransforms = [];
    private string?[] _appliedTooltipOpacities = [];
    private bool[] _appliedTooltipVisible = [];

    private double _rowOrigin;
    private double _rowLeft;
    private float _dockWidth;
    private float _dockHeight;
    private float _effectiveShelfPadding = 8f;
    private float _effectiveIconBottom = 10f;

    private double _pointerAlong = double.NaN;
    private int _pointerIndex = -1;
    private int _keyboardFocusedIndex = -1;
    private int _tabStopIndex = -1;
    private int _pressedIndex = -1;
    private int _labelIndex = -1;
    private double _labelOpacity;

    private double _sheenX = 0.5;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;

    private TimeSpan _lastTickTime;
    private IDisposable? _animTimer;

    /// <summary>Dock entries (icons and optional divider separators). Uses the 8-app default dock when null or empty.</summary>
    public IReadOnlyList<MagnifyDockItem>? Items { get; set; }

    /// <summary>Side length of an icon at rest, in px (default 48).</summary>
    public float ItemSize { get; set; } = 48f;

    /// <summary>Horizontal space between icons, in px (default 8).</summary>
    public float Gap { get; set; } = 8f;

    /// <summary>Padding between the frosted shelf edge and the icons, in px (default 8).</summary>
    public float ShelfPadding { get; set; } = 8f;

    /// <summary>Peak scale directly under the lens (default 1.8; 1 disables magnification).</summary>
    public double Magnification { get; set; } = 1.8;

    /// <summary>Distance from the lens centre over which icons grow, in px (default 150).</summary>
    public double Reach { get; set; } = 150.0;

    /// <summary>Whether launching an icon marks it running with a dot beneath it (default true).</summary>
    public bool MarksLaunched { get; set; } = true;

    /// <summary>When true, disables compositor backdrop blur and paints a translucent fallback shelf.</summary>
    public bool NoBackdrop { get; set; }

    /// <summary>When true, renders an opaque raised shelf with a plain border and no glass sheen.</summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Accessible toolbar name for the dock (default "Dock").</summary>
    public string Label { get; set; } = "Dock";

    /// <summary>Raised when an icon is launched by click, tap, Enter, Space, or <see cref="Launch"/>.</summary>
    public Action<MagnifyDockItem, int>? OnItemLaunched { get; set; }

    /// <summary>Additional CSS classes merged onto the root dock element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal MagnifyDockModel Model => _model;
    internal int LabelIndex => _labelIndex;
    internal double LabelOpacity => _labelOpacity;
    internal double RowLeft => _rowLeft;

    internal double GetItemScale(int index) => index >= 0 && index < _model.Count ? _model.Scale(index) : 1.0;
    internal double GetItemLift(int index) => index >= 0 && index < _model.Count ? _model.Lift(index) : 0.0;

    internal bool IsItemRunningAt(int index)
    {
        if (index < 0 || index >= _activeItems.Count) return false;
        var item = _activeItems[index];
        if (item.IsSeparator) return false;
        return item.IsRunning || (MarksLaunched && _launchedIds.Contains(ItemKey(item, index)));
    }

    /// <summary>
    /// Launches icon <paramref name="index"/>: triggers its 3-hop bounce under Full motion,
    /// marks it running when <see cref="MarksLaunched"/> is true, and invokes <see cref="OnItemLaunched"/>.
    /// </summary>
    public void Launch(int index)
    {
        if (index < 0 || index >= _activeItems.Count) return;
        var item = _activeItems[index];
        if (item.IsSeparator) return;

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            _model.Launch(index);
            Wake();
        }

        if (MarksLaunched)
        {
            string key = ItemKey(item, index);
            _launchedIds.Add(key);
            if (!_usingDefaultItems)
            {
                item.IsRunning = true;
                _lastPropRunning[key] = true;
            }
            if (index < _itemRefs.Length && _itemRefs[index].Current is { } el)
            {
                el.SetAttributeOverride("data-running", "true");
            }
            InvalidateShelf();
        }

        OnItemLaunched?.Invoke(item, index);
    }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _pressedIndex = -1;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool isFullMotion = tokens.MotionLevel == ArcMotionLevel.Full;

        bool usingDefault = Items is not { Count: > 0 };
        var items = usingDefault ? s_defaultItems : Items!;
        _activeItems = items;
        _usingDefaultItems = usingDefault;

        float baseSize = float.IsFinite(ItemSize) ? Math.Clamp(ItemSize, 24f, 96f) : 48f;
        float gap = float.IsFinite(Gap) ? Math.Clamp(Gap, 0f, 32f) : 8f;
        float shelfPadding = float.IsFinite(ShelfPadding) ? Math.Clamp(ShelfPadding, 2f, 24f) : 8f;
        double maxMag = double.IsFinite(Magnification) ? Math.Clamp(Magnification, 1.0, 2.5) : 1.8;
        double reach = double.IsFinite(Reach) ? Math.Max(1.0, Reach) : 150.0;

        _effectiveShelfPadding = shelfPadding;
        _effectiveIconBottom = shelfPadding + 2f;
        _model.ItemSize = baseSize;
        _model.Gap = gap;
        _model.Reach = reach;
        _model.Magnification = isFullMotion ? maxMag : 1.0;
        _model.Springs = isFullMotion;
        _model.Configure(items.Count, i => items[i].IsSeparator);

        if (!isFullMotion)
        {
            _model.Settle();
        }

        // Sync external running-state resets (e.g., "Quit all" turning IsRunning from true -> false)
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.IsSeparator) continue;
            string key = ItemKey(item, i);
            if (_lastPropRunning.TryGetValue(key, out bool wasRunning) && wasRunning && !item.IsRunning)
            {
                _launchedIds.Remove(key);
            }
            _lastPropRunning[key] = item.IsRunning;
        }

        EnsureSlotArrays(items.Count);

        // Ensure valid roving tab stop on first non-separator icon
        if (_tabStopIndex < 0 || _tabStopIndex >= items.Count || items[_tabStopIndex].IsSeparator)
        {
            _tabStopIndex = FindFirstIconIndex(items);
        }

        // Reserve room for the widest magnified row and its floating label pill so the page never shifts
        double maxRowWidth = _model.MaxWidth();
        float dockW = (float)Math.Ceiling(maxRowWidth + shelfPadding * 2.0);
        float dockH = (float)Math.Ceiling(baseSize * Math.Max(1.0, _model.Magnification) + shelfPadding + _effectiveIconBottom + LabelSpace);
        _dockWidth = MathF.Max(1f, dockW);
        _dockHeight = MathF.Max(1f, dockH);
        _rowOrigin = (_dockWidth - _model.RestWidth) * 0.5;
        _rowLeft = _model.Layout();

        // Sync poses & repaint shelf after mount or prop/theme changes
        UseEffect(() =>
        {
            ApplyPoses();
            return null;
        }, items.Count, baseSize, gap, shelfPadding, maxMag, reach, NoBackdrop, ReduceTransparency, tokens.IsDark, tokens.MotionLevel);

        float bleed = MagnifyDockShelfPainter.SurfaceBleed;
        var shelfSurface = new DrawingSurface(ctx =>
        {
            var liveTokens = ArcThemeManager.PeekTokens();
            MagnifyDockShelfPainter.PaintShelf(
                ctx.DrawingContext,
                ctx.ContentBox,
                _dockWidth,
                _dockHeight,
                _model,
                _rowLeft,
                _effectiveShelfPadding,
                (float)_sheenX,
                (float)_sheenAlpha,
                frosted: !NoBackdrop && !ReduceTransparency,
                reduceTransparency: ReduceTransparency,
                isRunning: IsItemRunningAt,
                tokens: liveTokens);
        })
        {
            Ref = _shelfSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant(
                $"left: -{bleed:0}px; top: -{bleed:0}px; right: -{bleed:0}px; bottom: -{bleed:0}px;"),
        };
        shelfSurface.Attributes["data-slot"] = "arc-magnify-dock-shelf";

        var itemsLayer = new Div
        {
            Class = "pointer-events-none absolute inset-0 z-10",
            Style = "overflow: visible;",
        };
        itemsLayer.Attributes["data-slot"] = "arc-magnify-dock-items";

        var tooltipsLayer = new Div
        {
            Class = "pointer-events-none absolute inset-0 z-20",
            Style = "overflow: visible;",
        };
        tooltipsLayer.Attributes["data-slot"] = "arc-magnify-dock-labels";

        float tileRadius = MathF.Round(baseSize * 0.25f);
        float glyphSize = MathF.Round(baseSize * 0.50f);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.IsSeparator)
            {
                _appliedItemTransforms[i] = null;
                _appliedTooltipTransforms[i] = null;
                _appliedTooltipOpacities[i] = null;
                _appliedTooltipVisible[i] = false;
                continue;
            }

            int idx = i;
            double restLeft = _rowOrigin + _model.RestCenter(i) - baseSize * 0.5;
            double dx = _model.Center(i) - _model.RestCenter(i);
            double sc = _model.Scale(i);
            double lift = _model.Lift(i);
            string? initialTransform = FormatItemTransform(dx, sc, lift);
            _appliedItemTransforms[i] = initialTransform;

            Color? tileAccent = item.AccentColor ?? (usingDefault ? DefaultItemColor(tokens, i) : null);
            string tileBgCss;
            string tileBorderCss;
            string tileShadowCss;
            Color glyphColor;

            if (tileAccent is { } accent)
            {
                Color topCol = ArcSpecialParts.LerpColor(accent, new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.14f : 0.20f);
                Color botCol = ArcSpecialParts.LerpColor(accent, new Color(0.03f, 0.04f, 0.08f, 1f), tokens.IsDark ? 0.24f : 0.16f);
                tileBgCss = FormattableString.Invariant(
                    $"linear-gradient(160deg, {ArcSpecialParts.CssColor(topCol, 0.98f)} 0%, {ArcSpecialParts.CssColor(accent, 0.98f)} 48%, {ArcSpecialParts.CssColor(botCol, 0.99f)} 100%)");
                tileBorderCss = "1px solid rgba(255,255,255,0.24)";
                tileShadowCss = tokens.IsDark
                    ? "inset 0 1px 0.5px rgba(255,255,255,0.28), 0 4px 10px rgba(0,0,0,0.34)"
                    : "inset 0 1px 0.5px rgba(255,255,255,0.42), 0 4px 10px rgba(0,0,0,0.16)";
                glyphColor = item.ForegroundColor ?? ContrastInkForTile(accent);
            }
            else
            {
                tileBgCss = ArcSpecialParts.CssColor(tokens.SurfaceMuted);
                tileBorderCss = FormattableString.Invariant($"1px solid {ArcSpecialParts.CssColor(tokens.Border, tokens.IsDark ? 0.55f : 0.72f)}");
                tileShadowCss = tokens.IsDark
                    ? "inset 0 1px 0 rgba(255,255,255,0.06), 0 1px 3px rgba(0,0,0,0.24)"
                    : "inset 0 1px 0 rgba(255,255,255,0.70), 0 1px 2px rgba(0,0,0,0.05)";
                glyphColor = item.ForegroundColor ?? tokens.Foreground;
            }

            string transformDecl = initialTransform is not null ? $" transform: {initialTransform};" : "";
            string tileStyle = FormattableString.Invariant(
                $"position: absolute; left: {restLeft:0.##}px; bottom: {_effectiveIconBottom:0.##}px; width: {baseSize:0.##}px; height: {baseSize:0.##}px; border-radius: {tileRadius:0.##}px; background: {tileBgCss}; border: {tileBorderCss}; box-shadow: {tileShadowCss}; color: {ArcSpecialParts.CssColor(glyphColor)}; transform-origin: 50% 100%;{transformDecl}");

            Node iconInner = item.Content ?? new AwAUI.UI.Svg(item.Glyph ?? ArcIcons.Sparkles)
            {
                Style = FormattableString.Invariant($"width: {glyphSize:0.##}px; height: {glyphSize:0.##}px;"),
                Class = "shrink-0 pointer-events-none",
            };

            var tile = new UIButton
            {
                Ref = _itemRefs[i],
                Style = tileStyle,
                Class = "pointer-events-auto flex items-center justify-center p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                OnPointerDown = _ => SetPressed(idx, true),
                OnPointerUp = _ => SetPressed(idx, false),
                OnPointerCancel = _ => SetPressed(idx, false),
                OnPointerLeave = _ =>
                {
                    if (_pressedIndex == idx) SetPressed(idx, false);
                },
                OnClick = _ => Launch(idx),
                OnFocus = _ => HandleItemFocus(idx),
                OnBlur = _ => HandleItemBlur(idx),
                OnKeyDown = e => HandleItemKeyDown(e, idx),
                Children = [iconInner],
            };
            tile.Attributes["type"] = "button";
            tile.Attributes["aria-label"] = item.Label;
            tile.Attributes["tabindex"] = i == _tabStopIndex ? "0" : "-1";
            tile.Attributes["data-slot"] = "arc-magnify-dock-item";
            tile.Attributes["data-item-index"] = i.ToString(CultureInfo.InvariantCulture);
            tile.Attributes["data-running"] = IsItemRunningAt(i) ? "true" : "false";
            itemsLayer.Children.Add(tile);

            // Pre-mounted floating label pill (repositioned imperatively via transform + opacity with zero DOM rebuilds)
            bool tipVisible = i == _labelIndex && _labelOpacity > 0.01 && !string.IsNullOrEmpty(item.Label);
            string? tipTf = tipVisible ? _appliedTooltipTransforms[i] : null;
            bool tipShownNow = tipVisible && tipTf is not null;
            string tipOpacityStr = tipShownNow
                ? FormattableString.Invariant($"{Math.Clamp(_labelOpacity, 0.0, 1.0):0.###}")
                : "0";
            _appliedTooltipOpacities[i] = tipOpacityStr;
            _appliedTooltipVisible[i] = tipShownNow;

            string tipStyle = tipShownNow
                ? FormattableString.Invariant(
                    $"padding: 4px 10px; border-radius: {tokens.RadiusPill:0}px; font-size: {tokens.TypeXS:0}px; line-height: 1.35; box-shadow: {tokens.ShadowFloating}; transform: {tipTf}; opacity: {tipOpacityStr}; visibility: visible;")
                : FormattableString.Invariant(
                    $"padding: 4px 10px; border-radius: {tokens.RadiusPill:0}px; font-size: {tokens.TypeXS:0}px; line-height: 1.35; box-shadow: {tokens.ShadowFloating}; opacity: 0; visibility: hidden;");

            var pill = new Div
            {
                Ref = _tooltipRefs[i],
                Class = "pointer-events-none absolute left-0 top-0 whitespace-nowrap bg-foreground text-background font-medium",
                Style = tipStyle,
                Children = [new UIText(item.Label)],
            };
            pill.Attributes["data-slot"] = "arc-magnify-dock-tooltip";
            pill.Attributes["data-item-index"] = i.ToString(CultureInfo.InvariantCulture);
            pill.Attributes["data-visible"] = tipShownNow ? "true" : "false";
            pill.Attributes["aria-hidden"] = "true";
            tooltipsLayer.Children.Add(pill);
        }

        var dock = new Div
        {
            Ref = _dockRef,
            Role = Role.Toolbar,
            Style = FormattableString.Invariant(
                $"width: {_dockWidth:0.##}px; height: {_dockHeight:0.##}px; overflow: visible;"),
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            Children = [shelfSurface, itemsLayer, tooltipsLayer],
        };
        dock.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(dock, "arc-magnify-dock", "relative inline-block select-none", Class, Rest);
    }

    private void EnsureSlotArrays(int count)
    {
        if (_itemRefs.Length == count) return;
        var itemRefs = new Ref<Element>[count];
        var tipRefs = new Ref<Element>[count];
        for (int i = 0; i < count; i++)
        {
            itemRefs[i] = i < _itemRefs.Length ? _itemRefs[i] : new Ref<Element>();
            tipRefs[i] = i < _tooltipRefs.Length ? _tooltipRefs[i] : new Ref<Element>();
        }
        _itemRefs = itemRefs;
        _tooltipRefs = tipRefs;
        _appliedItemTransforms = new string?[count];
        _appliedTooltipTransforms = new string?[count];
        _appliedTooltipOpacities = new string?[count];
        _appliedTooltipVisible = new bool[count];
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch || _model.Count == 0 || _dockRef.Current is not { } dockEl)
        {
            return;
        }

        var rect = dockEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = dockEl.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        double localX = e.Position.X - rect.Left;
        double localY = e.Position.Y - rect.Top;
        double along = localX - _rowOrigin;

        // Only the band the icons can grow into activates the lens; the label room above stays calm.
        double topBand = _dockHeight - _effectiveIconBottom - _model.ItemSize * Math.Max(1.0, _model.Magnification) - _effectiveShelfPadding;
        if (localY < topBand)
        {
            _sheenAlphaTarget = 0.0;
            SetPointer(double.NaN, -1);
            return;
        }

        double shelfLeft = _rowOrigin + _rowLeft - _effectiveShelfPadding;
        double shelfW = Math.Max(1.0, _model.Width + _effectiveShelfPadding * 2.0);
        _sheenX = Math.Clamp((localX - shelfLeft) / shelfW, 0.0, 1.0);
        _sheenAlphaTarget = 1.0;

        SetPointer(along, HitIcon(along, localY));
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        _sheenAlphaTarget = 0.0;
        SetPointer(double.NaN, -1);
    }

    private int HitIcon(double along, double localY)
    {
        double bottom = _dockHeight - _effectiveIconBottom;
        double halfGap = _model.Gap * 0.5;
        for (int i = 0; i < _model.Count; i++)
        {
            if (_model.IsSeparator(i)) continue;
            double size = _model.ItemSize * _model.Scale(i);
            if (Math.Abs(along - _model.Center(i)) <= size * 0.5 + halfGap
                && localY >= bottom - size - _model.Lift(i) - 4.0
                && localY <= bottom + _effectiveIconBottom)
            {
                return i;
            }
        }
        return -1;
    }

    private void SetPointer(double along, int index)
    {
        _pointerAlong = along;
        _pointerIndex = index;
        UpdateLens();
        Wake();
    }

    private void HandleItemFocus(int index)
    {
        if (index < 0 || index >= _itemRefs.Length) return;
        var el = _itemRefs[index].Current;
        bool isKeyboard = el is not null && el.States.HasFlag(PseudoStates.FocusVisible);
        int prev = _keyboardFocusedIndex;
        _keyboardFocusedIndex = isKeyboard ? index : -1;
        UpdateFocusRing(prev, _keyboardFocusedIndex);
        UpdateTabStop(index);
        UpdateLens();
        Wake();
    }

    private void HandleItemBlur(int index)
    {
        if (_keyboardFocusedIndex == index)
        {
            int prev = _keyboardFocusedIndex;
            _keyboardFocusedIndex = -1;
            UpdateFocusRing(prev, -1);
            UpdateLens();
            Wake();
        }
    }

    private void UpdateFocusRing(int prevIndex, int nextIndex)
    {
        if (prevIndex == nextIndex) return;
        if (prevIndex >= 0 && prevIndex < _itemRefs.Length && _itemRefs[prevIndex].Current is { } oldEl)
        {
            oldEl.SetStyleOverrides([
                new("outline", ""),
                new("outline-offset", ""),
            ]);
        }
        if (nextIndex >= 0 && nextIndex < _itemRefs.Length && _itemRefs[nextIndex].Current is { } newEl)
        {
            var tokens = ArcThemeManager.PeekTokens();
            string ringCol = ArcSpecialParts.CssColor(tokens.FocusRing, 0.92f);
            newEl.SetStyleOverrides([
                new("outline", $"2px solid {ringCol}"),
                new("outline-offset", "2px"),
            ]);
        }
    }

    private void HandleItemKeyDown(KeyEvent e, int current)
    {
        if (e.DefaultPrevented || _activeItems.Count == 0) return;

        int? next = null;
        if (e.Key == "ArrowLeft" || e.PhysicalKey == PhysicalKey.ArrowLeft)
        {
            next = FindAdjacentIcon(_activeItems, current, -1);
        }
        else if (e.Key == "ArrowRight" || e.PhysicalKey == PhysicalKey.ArrowRight)
        {
            next = FindAdjacentIcon(_activeItems, current, +1);
        }
        else if (e.Key == "Home" || e.PhysicalKey == PhysicalKey.Home)
        {
            next = FindFirstIconIndex(_activeItems);
        }
        else if (e.Key == "End" || e.PhysicalKey == PhysicalKey.End)
        {
            next = FindLastIconIndex(_activeItems);
        }
        else if (e.Key is "Enter" or " " or "Space" || e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            e.PreventDefault();
            Launch(current);
            return;
        }

        if (next is { } target && target >= 0 && target < _itemRefs.Length && _itemRefs[target].Current is { } targetEl)
        {
            e.PreventDefault();
            int prev = _keyboardFocusedIndex;
            UpdateTabStop(target);
            _keyboardFocusedIndex = target;
            UpdateFocusRing(prev, target);
            targetEl.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
            UpdateLens();
            Wake();
        }
    }

    private void UpdateTabStop(int nextIndex)
    {
        if (nextIndex == _tabStopIndex || nextIndex < 0 || nextIndex >= _itemRefs.Length) return;
        if (_tabStopIndex >= 0 && _tabStopIndex < _itemRefs.Length && _itemRefs[_tabStopIndex].Current is { } oldEl)
        {
            oldEl.SetAttributeOverride("tabindex", "-1");
        }
        _tabStopIndex = nextIndex;
        if (_itemRefs[nextIndex].Current is { } newEl)
        {
            newEl.SetAttributeOverride("tabindex", "0");
        }
    }

    private void SetPressed(int index, bool pressed)
    {
        if (index < 0 || index >= _itemRefs.Length) return;
        if (pressed)
        {
            _pressedIndex = index;
            _itemRefs[index].Current?.SetStyleOverride("opacity", "0.8");
        }
        else
        {
            if (_pressedIndex == index) _pressedIndex = -1;
            _itemRefs[index].Current?.SetStyleOverride("opacity", null);
        }
    }

    /// <summary>The lens follows the pointer; without one it rests on the keyboard-focused icon.</summary>
    private void UpdateLens()
    {
        bool keyboard = _keyboardFocusedIndex >= 0
            && _keyboardFocusedIndex < _model.Count
            && !_model.IsSeparator(_keyboardFocusedIndex);

        if (double.IsNaN(_pointerAlong))
        {
            _model.Lens = keyboard ? _model.RestCenter(_keyboardFocusedIndex) : double.NaN;
        }
        else
        {
            _model.Lens = _pointerAlong;
        }

        _labelIndex = _pointerIndex >= 0 ? _pointerIndex : (keyboard ? _keyboardFocusedIndex : -1);
    }

    private void Wake()
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        bool full = motion == ArcMotionLevel.Full;
        _model.Magnification = full ? Math.Clamp(double.IsFinite(Magnification) ? Magnification : 1.8, 1.0, 2.5) : 1.0;
        _model.Springs = full;

        if (motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _model.Settle();
            _labelOpacity = _labelIndex >= 0 ? 1.0 : 0.0;
            _sheenAlpha = full ? _sheenAlphaTarget : 0.0;
            ApplyPoses();
            return;
        }

        ApplyPoses();
        if (_animTimer is not null) return;
        _lastTickTime = Root.Clock.Now;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;

            var now = Root?.Clock?.Now ?? (_lastTickTime + TimeSpan.FromMilliseconds(16));
            double rawDt = (now - _lastTickTime).TotalSeconds;
            double dt = rawDt > 0.0 ? Math.Clamp(rawDt, 1.0 / 240.0, 0.05) : (1.0 / 60.0);
            _lastTickTime = now;

            var motion = ArcThemeManager.Peek().MotionLevel;
            bool full = motion == ArcMotionLevel.Full;
            _model.Magnification = full ? Math.Clamp(double.IsFinite(Magnification) ? Magnification : 1.8, 1.0, 2.5) : 1.0;
            _model.Springs = full;

            bool modelMoving = _model.Step(dt);

            double labelTarget = _labelIndex >= 0 ? 1.0 : 0.0;
            bool labelMoving = false;
            if (motion == ArcMotionLevel.Off)
            {
                _labelOpacity = labelTarget;
            }
            else if (Math.Abs(_labelOpacity - labelTarget) > 0.001)
            {
                double delta = dt / LabelFadeSeconds;
                _labelOpacity = labelTarget > _labelOpacity
                    ? Math.Min(labelTarget, _labelOpacity + delta)
                    : Math.Max(labelTarget, _labelOpacity - delta);
                labelMoving = Math.Abs(_labelOpacity - labelTarget) > 0.001;
                if (!labelMoving) _labelOpacity = labelTarget;
            }

            double sheenTarget = full && !ReduceTransparency ? _sheenAlphaTarget : 0.0;
            bool sheenMoving = false;
            if (!full || ReduceTransparency)
            {
                _sheenAlpha = 0.0;
            }
            else if (Math.Abs(_sheenAlpha - sheenTarget) > 0.002)
            {
                double dur = sheenTarget > _sheenAlpha ? SheenFadeInSeconds : SheenFadeOutSeconds;
                double step = dt / dur;
                _sheenAlpha = sheenTarget > _sheenAlpha
                    ? Math.Min(sheenTarget, _sheenAlpha + step)
                    : Math.Max(sheenTarget, _sheenAlpha - step);
                sheenMoving = Math.Abs(_sheenAlpha - sheenTarget) > 0.002;
                if (!sheenMoving) _sheenAlpha = sheenTarget;
            }

            ApplyPoses();

            if (modelMoving || labelMoving || sheenMoving)
            {
                ScheduleTick();
            }
        });
    }

    private void ApplyPoses()
    {
        if (_model.Count == 0) return;

        _rowLeft = _model.Layout();

        // 1. Update each icon button's composite transform with ZERO DOM rebuilds
        int count = Math.Min(_model.Count, _itemRefs.Length);
        for (int i = 0; i < count; i++)
        {
            if (_model.IsSeparator(i)) continue;
            if (_itemRefs[i].Current is not { } itemEl) continue;

            double dx = _model.Center(i) - _model.RestCenter(i);
            double scale = _model.Scale(i);
            double lift = _model.Lift(i);
            string? tf = FormatItemTransform(dx, scale, lift);

            if (!string.Equals(_appliedItemTransforms[i], tf, StringComparison.Ordinal))
            {
                _appliedItemTransforms[i] = tf;
                itemEl.SetStyleOverride("transform", tf);
            }
        }

        // 2. Update floating hover / focus tooltip pill with ZERO DOM rebuilds
        int activeLabel = _labelIndex;
        double labelOpacity = _labelOpacity;

        for (int i = 0; i < count; i++)
        {
            if (_model.IsSeparator(i)) continue;
            if (_tooltipRefs[i].Current is not { } pillEl) continue;

            string labelText = i < _activeItems.Count ? _activeItems[i].Label : "";
            bool shouldShow = i == activeLabel && labelOpacity > 0.01 && !string.IsNullOrEmpty(labelText);

            if (shouldShow)
            {
                double centerX = _rowOrigin + _model.Center(i);
                double iconTop = _dockHeight - _effectiveIconBottom - _model.ItemSize * _model.Scale(i) - _model.Lift(i);
                double gapAbove = 8.0 + (1.0 - labelOpacity) * 4.0;

                var pillRect = pillEl.BoundingRect;
                double pillW = pillRect.IsFinite && pillRect.Width > 1f
                    ? pillRect.Width
                    : Math.Max(44.0, labelText.Length * 7.2 + 20.0);
                double pillH = pillRect.IsFinite && pillRect.Height > 1f
                    ? pillRect.Height
                    : 24.0;

                double px = centerX - pillW * 0.5;
                double py = iconTop - gapAbove - pillH;

                string tf = FormattableString.Invariant($"translate({px:0.##}px, {py:0.##}px)");
                string op = FormattableString.Invariant($"{Math.Clamp(labelOpacity, 0.0, 1.0):0.###}");

                if (!_appliedTooltipVisible[i]
                    || !string.Equals(_appliedTooltipTransforms[i], tf, StringComparison.Ordinal)
                    || !string.Equals(_appliedTooltipOpacities[i], op, StringComparison.Ordinal))
                {
                    _appliedTooltipVisible[i] = true;
                    _appliedTooltipTransforms[i] = tf;
                    _appliedTooltipOpacities[i] = op;
                    pillEl.SetStyleOverrides([
                        new("transform", tf),
                        new("opacity", op),
                        new("visibility", "visible"),
                    ]);
                    pillEl.SetAttributeOverride("data-visible", "true");
                }
            }
            else if (_appliedTooltipVisible[i])
            {
                _appliedTooltipVisible[i] = false;
                _appliedTooltipOpacities[i] = "0";
                pillEl.SetStyleOverrides([
                    new("opacity", "0"),
                    new("visibility", "hidden"),
                ]);
                pillEl.SetAttributeOverride("data-visible", "false");
            }
        }

        // 3. Repaint frosted-glass shelf, divider rules, and running indicator dots
        InvalidateShelf();
    }

    private void InvalidateShelf() => (_shelfSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static string? FormatItemTransform(double dx, double scale, double lift)
    {
        if (Math.Abs(dx) < 0.005 && Math.Abs(scale - 1.0) < 0.0005 && Math.Abs(lift) < 0.005)
        {
            return null;
        }
        return FormattableString.Invariant($"translate({dx:0.##}px, {-lift:0.##}px) scale({scale:0.####})");
    }

    private static Color DefaultItemColor(ArcDesignTokens tokens, int index) => (index % 5) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        3 => tokens.Series4,
        _ => tokens.Accent,
    };

    private static Color ContrastInkForTile(Color tileBg)
    {
        // Relative sRGB luminance check so glyphs always stay crisp on both vibrant series tiles and light neutral tiles
        static float Linearize(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        float lum = 0.2126f * Linearize(tileBg.R) + 0.7152f * Linearize(tileBg.G) + 0.0722f * Linearize(tileBg.B);
        return lum > 0.48f
            ? new Color(0.08f, 0.09f, 0.12f, 0.96f)
            : new Color(1f, 1f, 1f, 0.98f);
    }

    private static string ItemKey(MagnifyDockItem item, int index)
        => !string.IsNullOrEmpty(item.Id) ? item.Id : index.ToString(CultureInfo.InvariantCulture);

    private static int FindFirstIconIndex(IReadOnlyList<MagnifyDockItem> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (!items[i].IsSeparator) return i;
        }
        return -1;
    }

    private static int FindLastIconIndex(IReadOnlyList<MagnifyDockItem> items)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (!items[i].IsSeparator) return i;
        }
        return -1;
    }

    private static int FindAdjacentIcon(IReadOnlyList<MagnifyDockItem> items, int current, int step)
    {
        int n = items.Count;
        if (n == 0) return -1;
        int idx = current < 0 ? (step > 0 ? -1 : n) : current;
        for (int tried = 0; tried < n; tried++)
        {
            idx = ((idx + step) % n + n) % n;
            if (!items[idx].IsSeparator) return idx;
        }
        return -1;
    }
}
