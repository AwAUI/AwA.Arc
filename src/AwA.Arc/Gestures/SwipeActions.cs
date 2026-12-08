using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Semantic tone of an action revealed by <see cref="SwipeActionsRow"/>.</summary>
public enum SwipeActionTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Revealed side of a <see cref="SwipeActionsRow"/>.</summary>
public enum SwipeActionSide
{
    None,
    Leading,
    Trailing,
}

/// <summary>Single contextual action revealed by swiping or opening a <see cref="SwipeActionsRow"/>.</summary>
public sealed record SwipeAction(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    SwipeActionTone Tone = SwipeActionTone.Neutral,
    bool KeepsRowOpen = false,
    Action? OnInvoke = null);

/// <summary>
/// Swipeable row supporting pointer horizontal drag to reveal leading or trailing action trays,
/// a keyboard-accessible "More actions" trigger button, and Escape dismissal.
/// </summary>
public sealed partial class SwipeActionsRow : Component
{
    private const double ActionWidthPx = 76.0;
    private const double RevealThresholdPx = 36.0;

    private readonly ControllableState<SwipeActionSide> _openSide = new();
    private readonly State<double> _dragOffset = new(0.0);
    private readonly State<bool> _dragging = new(false);
    private long _dragPointerId = -1;
    private double _dragStartX;
    private double _dragBaseOffset;

    /// <summary>Accessible row label.</summary>
    public string Label { get; set; } = "Row";

    /// <summary>Actions revealed when swiping right (leading side).</summary>
    public IReadOnlyList<SwipeAction> LeadingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Actions revealed when swiping left (trailing side).</summary>
    public IReadOnlyList<SwipeAction> TrailingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Controlled currently revealed side.</summary>
    public SwipeActionSide? OpenSide { get; set; }

    /// <summary>Initial uncontrolled open side.</summary>
    public SwipeActionSide DefaultOpenSide { get; set; } = SwipeActionSide.None;

    /// <summary>Invoked when the revealed side changes.</summary>
    public Action<SwipeActionSide>? OpenSideChanged { get; set; }

    /// <summary>Invoked when any leading or trailing action is triggered.</summary>
    public Action<SwipeAction>? OnActionInvoked { get; set; }

    /// <summary>Shows a compact overflow toggle button on the row for keyboard &amp; mouse users (default true).</summary>
    public bool ShowMoreButton { get; set; } = true;

    /// <summary>Primary row content.</summary>
    public Node? Content { get; set; }

    /// <summary>Alternative child nodes when <see cref="Content"/> is null.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the row container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _dragPointerId = -1;

    protected override Node Build()
    {
        var leading = LeadingActions ?? Array.Empty<SwipeAction>();
        var trailing = TrailingActions ?? Array.Empty<SwipeAction>();
        var openSide = _openSide.Sync(OpenSide, DefaultOpenSide, OpenSideChanged);
        bool dragging = _dragging.Value;

        double leadingTrayW = leading.Count * ActionWidthPx;
        double trailingTrayW = trailing.Count * ActionWidthPx;

        double restingOffset = openSide switch
        {
            SwipeActionSide.Leading when leading.Count > 0 => leadingTrayW,
            SwipeActionSide.Trailing when trailing.Count > 0 => -trailingTrayW,
            _ => 0.0,
        };
        double offsetX = dragging ? _dragOffset.Value : restingOffset;

        var backdropChildren = new NodeList(2);
        if (leading.Count > 0)
        {
            var btns = new NodeList(leading.Count);
            for (int i = 0; i < leading.Count; i++)
            {
                btns.Add(BuildActionButton(leading[i], "leading"));
            }
            var tray = new Div
            {
                Class = ArcParts.Cn("flex h-full items-stretch", openSide == SwipeActionSide.Leading ? "pointer-events-auto" : "pointer-events-none"),
                Children = btns,
            };
            tray.Attributes["data-slot"] = "arc-swipe-leading-tray";
            backdropChildren.Add(tray);
        }
        else
        {
            backdropChildren.Add(new Div());
        }

        if (trailing.Count > 0)
        {
            var btns = new NodeList(trailing.Count);
            for (int i = 0; i < trailing.Count; i++)
            {
                btns.Add(BuildActionButton(trailing[i], "trailing"));
            }
            var tray = new Div
            {
                Class = ArcParts.Cn("ml-auto flex h-full items-stretch", openSide == SwipeActionSide.Trailing ? "pointer-events-auto" : "pointer-events-none"),
                Children = btns,
            };
            tray.Attributes["data-slot"] = "arc-swipe-trailing-tray";
            backdropChildren.Add(tray);
        }

        var actionsLayer = new Div
        {
            Class = ArcParts.Cn(
                "absolute inset-0 flex items-stretch justify-between pointer-events-none",
                openSide != SwipeActionSide.None && !dragging ? "z-20" : "z-0"),
            Children = backdropChildren,
        };

        var surfaceChildren = new NodeList(2)
        {
            new Div
            {
                Class = "min-w-0 flex-1",
                Children = Content is not null ? [Content] : (Children ?? new NodeList()),
            },
        };

        if (ShowMoreButton && (leading.Count > 0 || trailing.Count > 0))
        {
            var targetSide = openSide != SwipeActionSide.None
                ? SwipeActionSide.None
                : (trailing.Count > 0 ? SwipeActionSide.Trailing : SwipeActionSide.Leading);
            var moreBtn = ArcParts.IconButton(
                ArcIcons.Ellipsis,
                "More actions for " + Label,
                e =>
                {
                    e.StopPropagation();
                    _openSide.Set(targetSide);
                },
                "size-7 shrink-0 rounded-control");
            moreBtn.OnPointerDown = e => e.StopPropagation();
            moreBtn.Attributes["data-slot"] = "arc-swipe-more";
            surfaceChildren.Add(moreBtn);
        }

        var foreground = new Div
        {
            TabIndex = 0,
            Class = ArcParts.Cn(
                "relative z-10 flex w-full items-center gap-3 bg-surface px-3.5 py-3 select-none outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                dragging ? "cursor-grabbing" : "transition-transform duration-200 cursor-grab"),
            Style = FormattableString.Invariant($"transform: translateX({offsetX:0.##}px);"),
            OnPointerDown = e => BeginSwipe(e, restingOffset),
            OnPointerMove = e => MoveSwipe(e, leadingTrayW, trailingTrayW),
            OnPointerUp = e => EndSwipe(e, leading.Count > 0, trailing.Count > 0),
            OnPointerCancel = e => CancelSwipe(e),
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && openSide != SwipeActionSide.None)
                {
                    e.PreventDefault();
                    _openSide.Set(SwipeActionSide.None);
                }
            },
            Children = surfaceChildren,
        };
        foreground.Attributes["data-slot"] = "arc-swipe-row-content";

        var root = new Div
        {
            Role = Role.ListItem,
            AriaLabel = Label,
            Children = [actionsLayer, foreground],
        };
        root.Attributes["data-open-side"] = openSide.ToString().ToLowerInvariant();
        root.Attributes["data-offset"] = offsetX.ToString("0.##", CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            "arc-swipe-actions-row",
            "relative w-full overflow-hidden border-b border-border-subtle last:border-b-0 bg-surface-muted",
            Class,
            Rest);
    }

    private UIButton BuildActionButton(SwipeAction action, string side)
    {
        var captured = action;
        string toneClass = action.Tone switch
        {
            SwipeActionTone.Accent => "bg-accent text-accent-foreground hover:bg-accent-strong",
            SwipeActionTone.Success => "bg-success text-accent-foreground hover:brightness-95",
            SwipeActionTone.Warning => "bg-warning text-foreground hover:brightness-95",
            SwipeActionTone.Danger => "bg-danger text-accent-foreground hover:brightness-95",
            _ => "bg-surface-muted text-foreground hover:bg-border",
        };

        var children = new NodeList(2);
        if (action.Icon is not null)
        {
            children.Add(ArcParts.Glyph(action.Icon, "size-4 shrink-0 pointer-events-none"));
        }
        children.Add(new UIText(action.Label) { Class = "text-[11px] font-medium" });

        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "flex w-[76px] shrink-0 flex-col items-center justify-center gap-1 px-2 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                toneClass),
            OnClick = e =>
            {
                e.StopPropagation();
                captured.OnInvoke?.Invoke();
                OnActionInvoked?.Invoke(captured);
                if (!captured.KeepsRowOpen)
                {
                    _openSide.Set(SwipeActionSide.None);
                }
            },
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-swipe-action";
        btn.Attributes["data-action-id"] = action.Id;
        btn.Attributes["data-side"] = side;
        return btn;
    }

    private void BeginSwipe(PointerEvent e, double baseOffset)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragBaseOffset = baseOffset;
        _dragOffset.Value = baseOffset;
        _dragging.Value = true;
    }

    private void MoveSwipe(PointerEvent e, double maxLeading, double maxTrailing)
    {
        if (_dragPointerId != e.PointerId) return;
        double dx = e.Position.X - _dragStartX;
        double raw = Math.Clamp(_dragBaseOffset + dx, -maxTrailing, maxLeading);
        _dragOffset.Value = raw;
    }

    private void EndSwipe(PointerEvent e, bool hasLeading, bool hasTrailing)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double finalOffset = _dragOffset.Peek();
        double delta = Math.Abs(finalOffset - _dragBaseOffset);
        _dragPointerId = -1;
        _dragging.Value = false;

        if (delta < 4.0)
        {
            return;
        }

        SwipeActionSide next = SwipeActionSide.None;
        if (hasLeading && finalOffset >= RevealThresholdPx) next = SwipeActionSide.Leading;
        else if (hasTrailing && finalOffset <= -RevealThresholdPx) next = SwipeActionSide.Trailing;
        _openSide.Set(next);
    }

    private void CancelSwipe(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _dragging.Value = false;
    }
}

/// <summary>Row entry for <see cref="SwipeActions"/> list container.</summary>
public sealed record SwipeActionsItem(
    string Id,
    string Label,
    Node Content,
    IReadOnlyList<SwipeAction>? LeadingActions = null,
    IReadOnlyList<SwipeAction>? TrailingActions = null);

/// <summary>
/// Coordinated list of <see cref="SwipeActionsRow"/> items ensuring at most one row is open at a time.
/// </summary>
public sealed partial class SwipeActions : Component
{
    private readonly State<(string? RowId, SwipeActionSide Side)> _openState = new(((string?)null, SwipeActionSide.None));

    /// <summary>Items rendered as coordinated swipeable rows.</summary>
    public IReadOnlyList<SwipeActionsItem> Items { get; set; } = Array.Empty<SwipeActionsItem>();

    /// <summary>Default leading actions applied to rows that do not specify custom leading actions.</summary>
    public IReadOnlyList<SwipeAction> LeadingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Default trailing actions applied to rows that do not specify custom trailing actions.</summary>
    public IReadOnlyList<SwipeAction> TrailingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Invoked when an action is invoked on any row, receiving <c>(rowId, action)</c>.</summary>
    public Action<string, SwipeAction>? OnActionInvoked { get; set; }

    /// <summary>Accessible list label.</summary>
    public string Label { get; set; } = "Swipe actions list";

    /// <summary>Additional Tailwind classes merged onto the list container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<SwipeActionsItem>();
        var (openRowId, openSide) = _openState.Value;
        var rows = new NodeList(items.Count);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            string rowId = item.Id;
            bool isOpen = string.Equals(openRowId, rowId, StringComparison.Ordinal);

            rows.Add(new SwipeActionsRow
            {
                Key = rowId,
                Label = item.Label,
                Content = item.Content,
                LeadingActions = item.LeadingActions ?? LeadingActions,
                TrailingActions = item.TrailingActions ?? TrailingActions,
                OpenSide = isOpen ? openSide : SwipeActionSide.None,
                OpenSideChanged = nextSide =>
                {
                    _openState.Value = nextSide == SwipeActionSide.None ? (null, SwipeActionSide.None) : (rowId, nextSide);
                },
                OnActionInvoked = action => OnActionInvoked?.Invoke(rowId, action),
            });
        }

        var list = new Div
        {
            Role = Role.List,
            AriaLabel = Label,
            Children = rows,
        };
        list.Attributes["data-open-row"] = openRowId ?? "";

        return ArcParts.Style(
            list,
            "arc-swipe-actions",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }
}
