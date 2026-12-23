using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink
/// (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.
/// </summary>
public sealed partial class ButtonGroup : Component
{
    private static readonly Cva<Orientation> AttachedVariants = new(
        "relative isolate inline-flex w-fit items-stretch overflow-hidden rounded-control border border-border bg-surface shadow-resting [&>*]:relative [&>*]:z-10 [&>*]:focus-visible:z-20",
        new Dictionary<Orientation, string>
        {
            [Orientation.Horizontal] = "flex-row",
            [Orientation.Vertical] = "flex-col",
        });

    private static readonly Cva<Orientation> DetachedVariants = new(
        "inline-flex w-fit gap-2",
        new Dictionary<Orientation, string>
        {
            [Orientation.Horizontal] = "flex-row items-center",
            [Orientation.Vertical] = "flex-col items-stretch",
        });

    private Ref<Element> _groupRef => field ??= new();
    private Ref<Element> _gliderRef => field ??= new();
    private float _lastLeft;
    private float _lastTop;
    private float _lastWidth;
    private float _lastHeight;
    private bool _visible;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public Orientation Orientation { get; set; } = Orientation.Horizontal;
    public bool Attached { get; set; } = true;
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        string baseClass = Attached
            ? AttachedVariants.Of(Orientation)
            : DetachedVariants.Of(Orientation);

        var children = new NodeList();
        if (Attached)
        {
            var glider = new Span
            {
                Key = "__arc-button-group-highlight",
                Ref = _gliderRef,
                Class = "pointer-events-none absolute top-0 left-0 z-0 rounded-[14px] bg-surface-muted",
                Style = FormattableString.Invariant(
                    $"transform: translate({_lastLeft:0.##}px, {_lastTop:0.##}px); width: {_lastWidth:0.##}px; height: {_lastHeight:0.##}px; opacity: {(_visible ? "1" : "0")};"),
            };
            glider.Attributes["aria-hidden"] = "true";
            glider.Attributes["data-slot"] = "arc-button-group-highlight";
            children.Add(glider);
        }

        if (Children is not null)
        {
            children.AddRange(Children);
        }

        var group = ArcParts.Style(
            new Div
            {
                Ref = _groupRef,
                OnPointerMove = Attached ? HandlePointerMove : null,
                OnPointerLeave = Attached ? HandlePointerLeave : null,
                Children = children,
            },
            "arc-button-group",
            baseClass,
            Class,
            Rest);

        if (group.Role == Role.None)
        {
            group.Role = Role.Group;
        }
        group.Attributes["data-orientation"] ??= Orientation == Orientation.Vertical ? "vertical" : "horizontal";
        group.Attributes["data-attached"] = Attached ? "true" : "false";
        return group;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_groupRef.Current is not { IsAttached: true } groupEl || e.Target is null) return;

        Element? segment = FindSegmentChild(groupEl, e.Target);
        if (segment is null)
        {
            HideHighlight();
            return;
        }

        var groupRect = groupEl.BoundingRect;
        var segRect = segment.BoundingRect;
        if (!groupRect.IsFinite || !segRect.IsFinite || segRect.Width <= 0f || segRect.Height <= 0f)
        {
            return;
        }

        float borderLeft = groupEl.ComputedStyle is { } cs && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs.BorderLeftWidth : 0f;
        float borderTop = groupEl.ComputedStyle is { } cs2 && cs2.BorderTopStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
            ? cs2.BorderTopWidth : 0f;

        const float inset = 3f;
        float left = segRect.Left - groupRect.Left - borderLeft + inset;
        float top = segRect.Top - groupRect.Top - borderTop + inset;
        float width = Math.Max(0f, segRect.Width - inset * 2f);
        float height = Math.Max(0f, segRect.Height - inset * 2f);

        if (!_visible ||
            Math.Abs(_lastLeft - left) > 0.5f ||
            Math.Abs(_lastTop - top) > 0.5f ||
            Math.Abs(_lastWidth - width) > 0.5f ||
            Math.Abs(_lastHeight - height) > 0.5f)
        {
            _lastLeft = left;
            _lastTop = top;
            _lastWidth = width;
            _lastHeight = height;
            _visible = true;

            _gliderRef.Current?.SetStyleOverrides([
                new("transform", FormattableString.Invariant($"translate({left:0.##}px, {top:0.##}px)")),
                new("width", FormattableString.Invariant($"{width:0.##}px")),
                new("height", FormattableString.Invariant($"{height:0.##}px")),
                new("opacity", "1"),
            ]);
        }
    }

    private void HandlePointerLeave(PointerEvent _) => HideHighlight();

    private void HideHighlight()
    {
        if (_visible)
        {
            _visible = false;
            _gliderRef.Current?.SetStyleOverride("opacity", "0");
        }
    }

    private static Element? FindSegmentChild(Element group, Element target)
    {
        Element? cur = target;
        while (cur is not null && !ReferenceEquals(cur, group))
        {
            if (ReferenceEquals(cur.Parent, group) &&
                !string.Equals(cur.GetAttribute("data-slot"), "arc-button-group-highlight", StringComparison.Ordinal))
            {
                return cur;
            }
            cur = cur.Parent;
        }
        return null;
    }
}
