using System;
using System.Collections.Generic;
using AwAUI.Css.Values;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Reusable zero-rebuild gliding highlight pill for vertical menus, selects, comboboxes, and popovers.
/// Renders one persistent <c>span[data-slot=arc-list-highlight]</c> behind list rows and updates its
/// geometry imperatively via <see cref="Element.SetStyleOverrides"/> with zero VDOM rebuilds.
/// </summary>
internal sealed class ArcListHighlight
{
    private readonly Ref<Element> _containerRef = new();
    private readonly Ref<Element> _gliderRef = new();
    private readonly KeyValuePair<string, string>[] _styleBuf = new KeyValuePair<string, string>[4];
    private float _left;
    private float _top;
    private float _width;
    private float _height;
    private bool _visible;
    private bool _glide;
    private bool _danger;

    public Ref<Element> ContainerRef => _containerRef;

    /// <summary>Creates the persistent glider span node placed as the first child of the relative list container.</summary>
    public Span BuildGlider(string radiusClass = "rounded-[14px]")
    {
        var glider = new Span
        {
            Key = "__arc-list-highlight",
            Ref = _gliderRef,
            Class = ArcParts.Cn("pointer-events-none absolute top-0 left-0 z-0 opacity-0", radiusClass),
            Style = _visible
                ? FormattableString.Invariant(
                    $"transform: translate({_left:0.##}px, {_top:0.##}px); width: {_width:0.##}px; height: {_height:0.##}px; opacity: 1;")
                : null,
        };
        glider.Attributes["aria-hidden"] = "true";
        glider.Attributes["data-slot"] = "arc-list-highlight";
        if (_visible && _glide) glider.Attributes["data-glide"] = "true";
        if (_danger) glider.Attributes["data-danger"] = "true";
        return glider;
    }

    public void MoveTo(Element? itemEl, bool danger = false, bool isScrollable = false, bool allowGlide = true)
    {
        if (_containerRef.Current is not { IsAttached: true } containerEl || itemEl is not { IsAttached: true })
        {
            return;
        }

        var containerRect = containerEl.BoundingRect;
        var itemRect = itemEl.BoundingRect;
        if (!containerRect.IsFinite || !itemRect.IsFinite || itemRect.Width <= 0f || itemRect.Height <= 0f)
        {
            return;
        }

        float borderLeft = containerEl.ComputedStyle is { } cs && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs.BorderLeftWidth : 0f;
        float borderTop = containerEl.ComputedStyle is { } cs2 && cs2.BorderTopStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs2.BorderTopWidth : 0f;

        float scrollX = isScrollable ? (float)containerEl.ScrollController.OffsetX : 0f;
        float scrollY = isScrollable ? (float)containerEl.ScrollController.OffsetY : 0f;

        float left = itemRect.Left - containerRect.Left - borderLeft + scrollX;
        float top = itemRect.Top - containerRect.Top - borderTop + scrollY;
        float width = itemRect.Width;
        float height = itemRect.Height;

        bool wasVisible = _visible;
        bool nextGlide = allowGlide && wasVisible;
        if (!wasVisible ||
            _danger != danger ||
            _glide != nextGlide ||
            Math.Abs(_left - left) > 0.5f ||
            Math.Abs(_top - top) > 0.5f ||
            Math.Abs(_width - width) > 0.5f ||
            Math.Abs(_height - height) > 0.5f)
        {
            _left = left;
            _top = top;
            _width = width;
            _height = height;
            _visible = true;
            _glide = nextGlide;
            _danger = danger;
            ApplyImperatively();
        }
    }

    public void Hide()
    {
        if (!_visible) return;
        _visible = false;
        _glide = false;
        _danger = false;
        ApplyImperatively();
    }

    public void Reset()
    {
        _left = 0f;
        _top = 0f;
        _width = 0f;
        _height = 0f;
        _visible = false;
        _glide = false;
        _danger = false;
        if (_gliderRef.Current is { IsAttached: true } el)
        {
            el.SetAttributeOverride("data-glide", null);
            el.SetAttributeOverride("data-danger", null);
            _styleBuf[0] = new("transform", "translate(0px, 0px)");
            _styleBuf[1] = new("width", "0px");
            _styleBuf[2] = new("height", "0px");
            _styleBuf[3] = new("opacity", "0");
            el.SetStyleOverrides(_styleBuf);
        }
    }

    private void ApplyImperatively()
    {
        if (_gliderRef.Current is not { IsAttached: true } el) return;
        el.SetAttributeOverride("data-glide", _visible && _glide ? "true" : null);
        el.SetAttributeOverride("data-danger", _danger ? "true" : null);
        _styleBuf[0] = new("transform", FormattableString.Invariant($"translate({_left:0.##}px, {_top:0.##}px)"));
        _styleBuf[1] = new("width", FormattableString.Invariant($"{_width:0.##}px"));
        _styleBuf[2] = new("height", FormattableString.Invariant($"{_height:0.##}px"));
        _styleBuf[3] = new("opacity", _visible ? "1" : "0");
        el.SetStyleOverrides(_styleBuf);
    }
}
