using System;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Sliding flyout drawer for an expanded <see cref="DockAutoHideEntry"/>, featuring a pane header,
/// pin-back button, close button, resizable inner edge grip, and active pane content.
/// </summary>
public sealed partial class DockAutoHideFlyout : Component
{
    private readonly Ref<Element> _cardRef = new();
    private PointerDragSession<double> _resizeDrag;
    private readonly State<int> _resizeTick = new(0);
    private bool _hasPendingResize;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Currently expanded auto-hide entry, or null when collapsed.</summary>
    public DockAutoHideEntry? Entry { get; set; }

    /// <summary>Whether resizing and pinning actions are locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when the user clicks the Pin button to dock the pane back.</summary>
    public Action<DockPane>? OnPinBack { get; set; }

    /// <summary>Invoked when the user clicks Close.</summary>
    public Action<DockPane>? OnClose { get; set; }

    /// <summary>Invoked when the user dismisses the flyout (click outside or close drawer).</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Additional Tailwind classes merged onto the flyout card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        ClearCardOverrides();
        _resizeDrag.End();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _resizeTick.Value;
        var entry = Entry;
        if (entry is null)
        {
            return new Div { Class = "hidden" };
        }

        var pane = entry.Pane;
        bool horizontalDrawer = entry.Edge is DockEdge.Left or DockEdge.Right;
        double extent = Math.Clamp(entry.Extent, 180, 720);

        var headerActions = new NodeList(2);
        if (!IsLocked)
        {
            headerActions.Add(ArcDockParts.ActionButton(
                ArcIcons.Pin,
                "Pin " + pane.Title,
                _ => OnPinBack?.Invoke(pane),
                "arc-dock-flyout-pin"));
        }
        if (pane.CanClose && !IsLocked)
        {
            headerActions.Add(ArcDockParts.ActionButton(
                ArcIcons.X,
                "Close " + pane.Title,
                _ => OnClose?.Invoke(pane),
                "arc-dock-flyout-close"));
        }

        var titleGroup = new NodeList(2);
        if (pane.Icon is not null)
        {
            titleGroup.Add(ArcDockParts.Glyph(pane.Icon, "size-3.5 shrink-0 text-secondary pointer-events-none"));
        }
        titleGroup.Add(new UIText(pane.Title)
        {
            Class = "truncate text-xs font-semibold text-foreground",
        });

        var header = new Div
        {
            Class = "flex h-8 shrink-0 items-center justify-between gap-2 border-b border-border bg-surface-muted/70 px-2.5",
            Children =
            [
                new Div { Class = "flex min-w-0 items-center gap-1.5", Children = titleGroup },
                new Div { Class = "flex shrink-0 items-center gap-0.5", Children = headerActions },
            ],
        };
        header.Attributes["data-slot"] = "arc-dock-flyout-header";

        Node? content = pane.ResolveContent();
        var body = new Div
        {
            Class = "flex min-h-0 min-w-0 flex-1 flex-col overflow-auto bg-surface p-3",
            Children = content is not null
                ? [content]
                : [new UIText(pane.Title) { Class = "text-xs text-muted" }],
        };
        body.Attributes["data-slot"] = "arc-dock-flyout-body";

        string gripPosClass = entry.Edge switch
        {
            DockEdge.Left => "top-0 right-0 bottom-0 w-1.5",
            DockEdge.Right => "top-0 left-0 bottom-0 w-1.5",
            DockEdge.Top => "left-0 right-0 bottom-0 h-1.5",
            _ => "left-0 right-0 top-0 h-1.5",
        };

        var grip = new Div
        {
            Class = ArcDockParts.Cn(
                "absolute z-10 bg-transparent hover:bg-accent/60 transition-colors select-none",
                gripPosClass),
            Style = "touch-action: none; " + (IsLocked ? "" : horizontalDrawer ? "cursor: col-resize;" : "cursor: row-resize;"),
            OnPointerDown = e => BeginResize(e, entry),
            OnPointerMove = e => UpdateResize(e, entry),
            OnPointerUp = e => EndResize(e),
            OnPointerCancel = _ => CancelResize(entry),
        };
        grip.Attributes["data-slot"] = "arc-dock-flyout-grip";

        string positionClass = entry.Edge switch
        {
            DockEdge.Left => "top-0 bottom-0 left-0 border-r arc-dock-flyout-left",
            DockEdge.Right => "top-0 bottom-0 right-0 border-l arc-dock-flyout-right",
            DockEdge.Top => "top-0 left-0 right-0 border-b arc-dock-flyout-top",
            _ => "bottom-0 left-0 right-0 border-t arc-dock-flyout-bottom",
        };

        string sizeStyle = horizontalDrawer
            ? FormattableString.Invariant($"width: {extent:0.#}px; max-width: 70%;")
            : FormattableString.Invariant($"height: {extent:0.#}px; max-height: 70%;");

        var card = ArcDockParts.Style(
            new Div
            {
                Ref = _cardRef,
                Style = sizeStyle,
                OnPointerDown = e => e.StopPropagation(),
                Children = [header, body, grip],
            },
            "arc-dock-flyout",
            ArcDockParts.Cn(
                "pointer-events-auto absolute z-30 flex flex-col overflow-hidden border-border-strong bg-surface-raised shadow-floating text-foreground",
                positionClass),
            Class,
            Rest);
        card.Attributes["data-edge"] = entry.Edge.ToString().ToLowerInvariant();
        card.Attributes["data-pane-id"] = pane.Id;

        // Scrim click-to-dismiss wrapper
        var scrim = new Div
        {
            Class = "absolute inset-0 z-25 bg-transparent",
            OnPointerDown = _ => OnDismiss?.Invoke(),
            Children = [card],
        };
        scrim.Attributes["data-slot"] = "arc-dock-flyout-layer";
        return scrim;
    }

    private void BeginResize(PointerEvent e, DockAutoHideEntry entry)
    {
        if (IsLocked || e.Button != PointerButtons.Left || e.CurrentTarget is not { } grip)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        _hasPendingResize = false;
        _resizeDrag.Begin(grip, e, entry.Extent);
    }

    private void UpdateResize(PointerEvent e, DockAutoHideEntry entry)
    {
        if (!_resizeDrag.IsActiveFor(e))
        {
            return;
        }
        double delta = entry.Edge switch
        {
            DockEdge.Left => e.Position.X - _resizeDrag.StartPosition.X,
            DockEdge.Right => _resizeDrag.StartPosition.X - e.Position.X,
            DockEdge.Top => e.Position.Y - _resizeDrag.StartPosition.Y,
            _ => _resizeDrag.StartPosition.Y - e.Position.Y,
        };
        entry.Extent = _resizeDrag.State + delta;
        _hasPendingResize = true;
        if (_cardRef.Current is { IsAttached: true } cardEl)
        {
            bool horizontalDrawer = entry.Edge is DockEdge.Left or DockEdge.Right;
            double clamped = Math.Clamp(entry.Extent, 180, 720);
            cardEl.SetStyleOverride(
                horizontalDrawer ? "width" : "height",
                FormattableString.Invariant($"{clamped:0.#}px"));
        }
    }

    private void EndResize(PointerEvent e)
    {
        if (!_resizeDrag.EndIfMatches(e)) return;
        bool commit = _hasPendingResize;
        _hasPendingResize = false;
        ClearCardOverrides();
        if (commit)
        {
            _resizeTick.Value = _resizeTick.Peek() + 1;
        }
    }

    private void CancelResize(DockAutoHideEntry entry)
    {
        double startExtent = _resizeDrag.State;
        if (!_resizeDrag.End()) return;
        bool revert = _hasPendingResize;
        _hasPendingResize = false;
        ClearCardOverrides();
        if (revert)
        {
            entry.Extent = startExtent;
            _resizeTick.Value = _resizeTick.Peek() + 1;
        }
    }

    private void ClearCardOverrides()
    {
        if (_cardRef.Current is { } cardEl)
        {
            cardEl.SetStyleOverride("width", null);
            cardEl.SetStyleOverride("height", null);
        }
    }
}
