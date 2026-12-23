using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Surface style of a <see cref="FloatingButtonGroup"/> toolbar tray.</summary>
public enum FloatingButtonGroupVariant
{
    /// <summary>Quiet translucent surface that stays legible on muted backgrounds (default).</summary>
    Muted,

    /// <summary>Elevated overlay tray with floating shadow and hairline border.</summary>
    Floating,
}

/// <summary>Descriptor for a button or separator inside <see cref="FloatingButtonGroup"/>.</summary>
public sealed record FloatingButtonItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    Action? OnSelect = null,
    bool? IsIconOnly = null,
    bool Disabled = false,
    bool Pressed = false,
    string? Shortcut = null,
    bool IsSeparator = false)
{
    public static FloatingButtonItem Separator(string? id = null)
        => new(id ?? "__sep", "", IsSeparator: true);
}

/// <summary>
/// Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight
/// (<c>Morph</c> spring position &amp; size, <c>0.965x</c> deepen on press while buttons stay still),
/// automatic <see cref="Tooltip"/> hints for icon-only/shortcut items, and horizontal or vertical layout.
/// </summary>
public sealed partial class FloatingButtonGroup : Component
{
    private Ref<Element> _trayRef => field ??= new();
    private Ref<Element> _highlightRef => field ??= new();
    private Dictionary<string, Ref<Element>>? _itemRefs;
    private float _hlLeft;
    private float _hlTop;
    private float _hlWidth;
    private float _hlHeight;
    private bool _hlVisible;
    private bool _hlGlide;
    private bool _pressing;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public IReadOnlyList<FloatingButtonItem> Items { get; set; } = Array.Empty<FloatingButtonItem>();
    public string Label { get; set; } = "Actions";
    public FloatingButtonGroupVariant Variant { get; set; } = FloatingButtonGroupVariant.Muted;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public Orientation Orientation { get; set; } = Orientation.Horizontal;
    public bool IsIconOnly { get; set; }
    public Side? TooltipPlacement { get; set; }
    public Action<FloatingButtonItem>? OnAction { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _itemRefs?.Clear();
        _itemRefs = null;
    }

    private Ref<Element> GetItemRef(string key)
    {
        _itemRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_itemRefs.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            _itemRefs[key] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _buildCount++;
        var items = Items ?? Array.Empty<FloatingButtonItem>();
        bool vertical = Orientation == Orientation.Vertical;
        bool small = Size == ControlSize.Small;
        bool pressing = _pressing;
        Side tooltipSide = TooltipPlacement ?? (vertical ? Side.Right : Side.Top);

        string buttonHeight = small ? "h-[30px]" : "h-[36px]";
        string iconSize = small ? "size-3.5 shrink-0 pointer-events-none" : "size-4 shrink-0 pointer-events-none";

        var trayChildren = new NodeList();
        {
            double scale = pressing ? 0.965 : (_hlVisible ? 1.0 : 0.94);
            var glider = new Span
            {
                Key = "__arc-floating-highlight",
                Ref = _highlightRef,
                Class = "pointer-events-none absolute top-0 left-0 z-0 rounded-[12px]",
                Style = FormattableString.Invariant(
                    $"transform: translate({_hlLeft:0.##}px, {_hlTop:0.##}px) scale({scale:0.###}); width: {_hlWidth:0.##}px; height: {_hlHeight:0.##}px; opacity: {(_hlVisible ? "1" : "0")};"),
            };
            glider.Attributes["aria-hidden"] = "true";
            glider.Attributes["data-slot"] = "arc-floating-highlight";
            if (_hlVisible && _hlGlide) glider.Attributes["data-glide"] = "true";
            if (pressing) glider.Attributes["data-pressing"] = "true";
            trayChildren.Add(glider);
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.IsSeparator)
            {
                var sep = new Div
                {
                    Key = "sep-" + i.ToString(CultureInfo.InvariantCulture),
                    Role = Role.Separator,
                    Class = vertical
                        ? "my-1 h-px w-full bg-border"
                        : "mx-1 h-4 w-px bg-border self-center",
                };
                sep.Attributes["data-slot"] = "arc-floating-separator";
                trayChildren.Add(sep);
                continue;
            }

            string key = item.Id.Length > 0 ? item.Id : i.ToString(CultureInfo.InvariantCulture);
            var itemRef = GetItemRef(key);
            bool iconOnly = item.IsIconOnly ?? IsIconOnly;

            var btnChildren = new NodeList();
            if (item.Icon is not null)
            {
                btnChildren.Add(ArcParts.Glyph(item.Icon, iconSize));
            }
            if (!iconOnly && !string.IsNullOrEmpty(item.Label))
            {
                btnChildren.Add(new UIText(item.Label));
            }

            string widthPad = iconOnly
                ? (small ? "w-[30px] px-0" : "w-[36px] px-0")
                : (small ? "px-2.5 text-xs gap-1.5" : "px-3 text-[13px] gap-2");

            var btn = new UIButton
            {
                Key = key,
                Ref = itemRef,
                Disabled = item.Disabled,
                Class = ArcParts.Cn(
                    "relative z-10 inline-flex shrink-0 items-center justify-center rounded-[12px] border-0 font-medium whitespace-nowrap transition-colors outline-none select-none cursor-pointer " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40",
                    buttonHeight,
                    widthPad,
                    item.Pressed
                        ? "bg-control-on-subtle text-foreground"
                        : "bg-transparent text-secondary hover:text-foreground"),
                OnPointerEnter = _ =>
                {
                    if (!item.Disabled) MoveHighlightTo(itemRef.Current);
                },
                OnFocusIn = _ =>
                {
                    if (!item.Disabled) MoveHighlightTo(itemRef.Current);
                },
                OnPointerDown = e =>
                {
                    if (!item.Disabled && !e.DefaultPrevented)
                    {
                        MoveHighlightTo(itemRef.Current);
                        SetPressing(true);
                    }
                },
                OnPointerUp = _ => SetPressing(false),
                OnPointerCancel = _ => SetPressing(false),
                OnClick = e =>
                {
                    if (item.Disabled || e.DefaultPrevented) return;
                    item.OnSelect?.Invoke();
                    OnAction?.Invoke(item);
                },
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-floating-item";
            btn.Attributes["aria-label"] = item.Label;
            if (item.Pressed)
            {
                btn.Attributes["aria-pressed"] = "true";
                btn.Attributes["data-pressed"] = "true";
            }

            if (iconOnly || !string.IsNullOrEmpty(item.Shortcut))
            {
                string tip = !string.IsNullOrEmpty(item.Shortcut)
                    ? $"{item.Label}  {item.Shortcut}"
                    : item.Label;

                trayChildren.Add(new Tooltip
                {
                    Key = "tip-" + key,
                    Content = tip,
                    Side = tooltipSide,
                    Children = [btn],
                });
            }
            else
            {
                trayChildren.Add(btn);
            }
        }

        string surfaceClass = Variant == FloatingButtonGroupVariant.Floating
            ? "border border-border bg-surface-raised shadow-floating"
            : "border border-transparent bg-foreground/[0.045]";

        var tray = ArcParts.Style(
            new Div
            {
                Ref = _trayRef,
                Role = Role.Toolbar,
                OnPointerLeave = _ =>
                {
                    SetPressing(false);
                    HideHighlight();
                },
                OnFocusOut = e =>
                {
                    if (_trayRef.Current?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                    {
                        SetPressing(false);
                        HideHighlight();
                    }
                },
                Children = trayChildren,
            },
            "arc-floating-button-group",
            ArcParts.Cn(
                "relative isolate inline-flex w-fit items-center gap-0.5 rounded-[16px] p-1",
                vertical ? "flex-col items-stretch" : "flex-row",
                surfaceClass),
            Class,
            Rest);

        tray.Attributes["aria-label"] ??= Label;
        tray.Attributes["aria-orientation"] = vertical ? "vertical" : "horizontal";
        tray.Attributes["data-variant"] = Variant == FloatingButtonGroupVariant.Floating ? "floating" : "muted";
        tray.Attributes["data-orientation"] = vertical ? "vertical" : "horizontal";
        return tray;
    }

    private void MoveHighlightTo(Element? itemEl)
    {
        if (_trayRef.Current is not { IsAttached: true } trayEl || itemEl is not { IsAttached: true })
        {
            return;
        }

        var trayRect = trayEl.BoundingRect;
        var itemRect = itemEl.BoundingRect;
        if (!trayRect.IsFinite || !itemRect.IsFinite || itemRect.Width <= 0f || itemRect.Height <= 0f)
        {
            return;
        }

        float borderLeft = trayEl.ComputedStyle is { } cs && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs.BorderLeftWidth : 0f;
        float borderTop = trayEl.ComputedStyle is { } cs2 && cs2.BorderTopStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs2.BorderTopWidth : 0f;

        float left = itemRect.Left - trayRect.Left - borderLeft;
        float top = itemRect.Top - trayRect.Top - borderTop;
        float width = itemRect.Width;
        float height = itemRect.Height;

        bool wasVisible = _hlVisible;
        if (!wasVisible ||
            Math.Abs(_hlLeft - left) > 0.5f ||
            Math.Abs(_hlTop - top) > 0.5f ||
            Math.Abs(_hlWidth - width) > 0.5f ||
            Math.Abs(_hlHeight - height) > 0.5f)
        {
            _hlLeft = left;
            _hlTop = top;
            _hlWidth = width;
            _hlHeight = height;
            _hlVisible = true;
            _hlGlide = wasVisible;
            ApplyHighlightImperatively();
        }
    }

    private void SetPressing(bool pressing)
    {
        if (_pressing == pressing) return;
        _pressing = pressing;
        if (pressing && _hlVisible)
        {
            _hlGlide = true;
        }
        ApplyHighlightImperatively();
    }

    private void HideHighlight()
    {
        if (!_hlVisible && !_pressing) return;
        _hlVisible = false;
        _hlGlide = false;
        _pressing = false;
        ApplyHighlightImperatively();
    }

    private void ApplyHighlightImperatively()
    {
        if (_highlightRef.Current is not { IsAttached: true } el) return;
        double scale = _pressing ? 0.965 : (_hlVisible ? 1.0 : 0.94);
        el.SetAttributeOverride("data-glide", _hlVisible && _hlGlide ? "true" : null);
        el.SetAttributeOverride("data-pressing", _pressing ? "true" : null);
        el.SetStyleOverrides([
            new("transform", FormattableString.Invariant($"translate({_hlLeft:0.##}px, {_hlTop:0.##}px) scale({scale:0.###})")),
            new("width", FormattableString.Invariant($"{_hlWidth:0.##}px")),
            new("height", FormattableString.Invariant($"{_hlHeight:0.##}px")),
            new("opacity", _hlVisible ? "1" : "0"),
        ]);
    }
}
