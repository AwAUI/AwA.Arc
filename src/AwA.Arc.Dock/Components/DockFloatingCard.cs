using System;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Raised overlay floating card hosting a <see cref="DockFloat"/>: draggable titlebar,
/// double-click to redock, redock button, maximize/restore button, close button,
/// bottom-right resize grip, and nested dock tree content.
/// </summary>
public sealed partial class DockFloatingCard : Component
{
    private readonly Ref<Element> _cardRef = new();
    private PointerDragSession<(double StartX, double StartY)> _moveDrag;
    private PointerDragSession<(double StartW, double StartH)> _resizeDrag;
    private readonly State<int> _geomTick = new(0);
    private bool _hasPendingMove;
    private bool _hasPendingResize;
    private double _lastTitleClickMs;
    private bool _hasLastTitleClick;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Floating model represented by this card.</summary>
    public DockFloat? Float { get; set; }

    /// <summary>Owning workspace.</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Whether moving, resizing, redocking, or closing is locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when the card receives pointer interaction to bring it to the front.</summary>
    public Action<DockFloat>? OnBringToFront { get; set; }

    /// <summary>Invoked when the user requests redocking this floating card.</summary>
    public Action<DockFloat>? OnRedock { get; set; }

    /// <summary>Invoked when the user closes this floating card.</summary>
    public Action<DockFloat>? OnClose { get; set; }

    /// <summary>Invoked when a nested tab drag begins.</summary>
    public Action<DockPane, DockGroup, PointerEvent>? OnTabDragStart { get; set; }

    /// <summary>Optional ref resolver for nested groups.</summary>
    public Func<string, Ref<Element>>? ResolveGroupRef { get; set; }

    /// <summary>Additional Tailwind classes merged onto the floating card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        ClearCardOverrides();
        _moveDrag.End();
        _resizeDrag.End();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _geomTick.Value;
        var fl = Float;
        if (fl is null || fl.Root is null)
        {
            return new Div { Class = "hidden" };
        }

        var workspace = Workspace ?? fl.Workspace;
        bool maximized = fl.IsMaximized;

        var titleActions = new NodeList(3);
        if (!IsLocked)
        {
            titleActions.Add(ArcDockParts.ActionButton(
                ArcDockParts.RedockGlyph,
                "Redock " + fl.Title,
                _ =>
                {
                    if (OnRedock is not null) OnRedock(fl);
                    else workspace?.RedockFloat(fl.Id);
                },
                "arc-dock-float-redock"));

            titleActions.Add(ArcDockParts.ActionButton(
                maximized ? ArcIcons.Minimize2 : ArcIcons.Maximize2,
                maximized ? "Restore floating window" : "Maximize floating window",
                _ =>
                {
                    fl.IsMaximized = !fl.IsMaximized;
                    _geomTick.Value = _geomTick.Peek() + 1;
                },
                "arc-dock-float-maximize"));

            titleActions.Add(ArcDockParts.ActionButton(
                ArcIcons.X,
                "Close " + fl.Title,
                _ =>
                {
                    if (OnClose is not null)
                    {
                        OnClose(fl);
                    }
                    else if (workspace is not null && fl.Root is not null)
                    {
                        foreach (var pane in System.Linq.Enumerable.ToList(fl.Root.AllPanes()))
                        {
                            workspace.ClosePane(pane);
                        }
                    }
                },
                "arc-dock-float-close"));
        }

        var titleBar = new Div
        {
            Class = "flex h-8 shrink-0 items-center justify-between gap-2 border-b border-border bg-surface-muted/85 px-2.5 select-none",
            Style = IsLocked || maximized ? "" : "cursor: move; touch-action: none;",
            OnPointerDown = e => BeginMove(e, fl),
            OnPointerMove = e => UpdateMove(e, fl),
            OnPointerUp = e => EndMove(e, fl),
            OnPointerCancel = _ => CancelMove(fl),
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-1.5",
                    Children =
                    [
                        ArcDockParts.Glyph(ArcIcons.GripHorizontal, "size-3.5 shrink-0 text-muted pointer-events-none"),
                        new UIText(fl.Title) { Class = "truncate text-xs font-semibold text-foreground" },
                    ],
                },
                new Div
                {
                    Class = "flex shrink-0 items-center gap-0.5",
                    OnPointerDown = e => e.StopPropagation(),
                    Children = titleActions,
                },
            ],
        };
        titleBar.Attributes["data-slot"] = "arc-dock-float-titlebar";

        Node bodyContent = RenderRoot(fl.Root, workspace);
        var body = new Div
        {
            Class = "flex min-h-0 min-w-0 flex-1 flex-col overflow-hidden bg-surface p-1",
            Children = [bodyContent],
        };
        body.Attributes["data-slot"] = "arc-dock-float-body";

        var cardChildren = new NodeList(3) { titleBar, body };

        if (!IsLocked && !maximized)
        {
            var resizeGrip = new Div
            {
                Class = "absolute right-0 bottom-0 z-10 size-3.5 rounded-br-panel bg-transparent hover:bg-accent/40 transition-colors select-none",
                Style = "cursor: nwse-resize; touch-action: none;",
                OnPointerDown = e => BeginResize(e, fl),
                OnPointerMove = e => UpdateResize(e, fl),
                OnPointerUp = e => EndResize(e, fl),
                OnPointerCancel = _ => CancelResize(fl),
            };
            resizeGrip.Attributes["data-slot"] = "arc-dock-float-resize";
            resizeGrip.Attributes["aria-label"] = "Resize floating window";
            cardChildren.Add(resizeGrip);
        }

        int zIndex = 20 + Math.Clamp(fl.ZOrder, 0, 15);
        string posStyle = maximized
            ? FormattableString.Invariant($"left: 8px; top: 8px; right: 8px; bottom: 8px; z-index: {zIndex};")
            : FormattableString.Invariant(
                $"left: {fl.X:0.#}px; top: {fl.Y:0.#}px; width: {fl.Width:0.#}px; height: {fl.Height:0.#}px; z-index: {zIndex};");

        var card = new Div
        {
            Ref = _cardRef,
            Style = posStyle,
            OnPointerDown = _ =>
            {
                if (OnBringToFront is not null) OnBringToFront(fl);
                else workspace?.BringFloatToFront(fl);
            },
            Children = cardChildren,
        };
        card.Attributes["data-float-id"] = fl.Id;
        card.Attributes["data-maximized"] = maximized ? "true" : "false";

        return ArcDockParts.Style(
            card,
            "arc-dock-floating-card",
            "arc-dock-float-enter pointer-events-auto absolute flex flex-col overflow-hidden rounded-panel border border-border-strong bg-surface-raised shadow-floating text-foreground",
            Class,
            Rest);
    }

    private Node RenderRoot(DockNode root, DockWorkspace? workspace) => root switch
    {
        DockSplit split => new DockSplitView
        {
            Key = split.Id,
            Split = split,
            Workspace = workspace,
            FloatingMode = DockFloatingMode.Disabled,
            IsLocked = IsLocked,
            Revision = Revision,
            ResolveGroupRef = ResolveGroupRef,
            OnTabDragStart = OnTabDragStart,
        },
        DockGroup group => new DockGroupView
        {
            Key = group.Id,
            Group = group,
            Workspace = workspace,
            FloatingMode = DockFloatingMode.Disabled,
            IsLocked = IsLocked,
            Revision = Revision,
            GroupRef = ResolveGroupRef?.Invoke(group.Id),
            OnTabDragStart = OnTabDragStart,
        },
        _ => new Div { Class = "flex-1" },
    };

    private void BeginMove(PointerEvent e, DockFloat fl)
    {
        if (IsLocked || fl.IsMaximized || e.Button != PointerButtons.Left || e.CurrentTarget is not { } bar)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();

        double now = e.Timestamp.TotalMilliseconds;
        bool doubleClick = _hasLastTitleClick && now - _lastTitleClickMs <= 380;
        _hasLastTitleClick = true;
        _lastTitleClickMs = now;
        if (doubleClick)
        {
            if (OnRedock is not null) OnRedock(fl);
            else (Workspace ?? fl.Workspace)?.RedockFloat(fl.Id);
            return;
        }

        if (OnBringToFront is not null) OnBringToFront(fl);
        else (Workspace ?? fl.Workspace)?.BringFloatToFront(fl);

        _hasPendingMove = false;
        _moveDrag.Begin(bar, e, (fl.X, fl.Y));
    }

    private void UpdateMove(PointerEvent e, DockFloat fl)
    {
        if (!_moveDrag.IsActiveFor(e))
        {
            return;
        }
        var (startX, startY) = _moveDrag.State;
        double nextX = Math.Max(0, startX + (e.Position.X - _moveDrag.StartPosition.X));
        double nextY = Math.Max(0, startY + (e.Position.Y - _moveDrag.StartPosition.Y));
        fl.SetBoundsQuiet(nextX, nextY, fl.Width, fl.Height);
        _hasPendingMove = true;
        if (_cardRef.Current is { IsAttached: true } cardEl)
        {
            cardEl.SetStyleOverrides(
            [
                new("left", FormattableString.Invariant($"{nextX:0.#}px")),
                new("top", FormattableString.Invariant($"{nextY:0.#}px")),
            ]);
        }
    }

    private void EndMove(PointerEvent e, DockFloat fl)
    {
        if (!_moveDrag.EndIfMatches(e)) return;
        bool commit = _hasPendingMove;
        _hasPendingMove = false;
        ClearCardOverrides();
        if (commit)
        {
            fl.SetBounds(fl.X, fl.Y, fl.Width, fl.Height);
        }
    }

    private void CancelMove(DockFloat fl)
    {
        var (startX, startY) = _moveDrag.State;
        if (!_moveDrag.End()) return;
        bool revert = _hasPendingMove;
        _hasPendingMove = false;
        ClearCardOverrides();
        if (revert)
        {
            fl.SetBounds(startX, startY, fl.Width, fl.Height);
        }
    }

    private void BeginResize(PointerEvent e, DockFloat fl)
    {
        if (IsLocked || fl.IsMaximized || e.Button != PointerButtons.Left || e.CurrentTarget is not { } grip)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        _hasPendingResize = false;
        _resizeDrag.Begin(grip, e, (fl.Width, fl.Height));
    }

    private void UpdateResize(PointerEvent e, DockFloat fl)
    {
        if (!_resizeDrag.IsActiveFor(e))
        {
            return;
        }
        var (startW, startH) = _resizeDrag.State;
        double nextW = Math.Max(DockFloat.MinWidth, startW + (e.Position.X - _resizeDrag.StartPosition.X));
        double nextH = Math.Max(DockFloat.MinHeight, startH + (e.Position.Y - _resizeDrag.StartPosition.Y));
        fl.SetBoundsQuiet(fl.X, fl.Y, nextW, nextH);
        _hasPendingResize = true;
        if (_cardRef.Current is { IsAttached: true } cardEl)
        {
            cardEl.SetStyleOverrides(
            [
                new("width", FormattableString.Invariant($"{nextW:0.#}px")),
                new("height", FormattableString.Invariant($"{nextH:0.#}px")),
            ]);
        }
    }

    private void EndResize(PointerEvent e, DockFloat fl)
    {
        if (!_resizeDrag.EndIfMatches(e)) return;
        bool commit = _hasPendingResize;
        _hasPendingResize = false;
        ClearCardOverrides();
        if (commit)
        {
            fl.SetBounds(fl.X, fl.Y, fl.Width, fl.Height);
        }
    }

    private void CancelResize(DockFloat fl)
    {
        var (startW, startH) = _resizeDrag.State;
        if (!_resizeDrag.End()) return;
        bool revert = _hasPendingResize;
        _hasPendingResize = false;
        ClearCardOverrides();
        if (revert)
        {
            fl.SetBounds(fl.X, fl.Y, startW, startH);
        }
    }

    private void ClearCardOverrides()
    {
        if (_cardRef.Current is { } cardEl)
        {
            cardEl.SetStyleOverride("left", null);
            cardEl.SetStyleOverride("top", null);
            cardEl.SetStyleOverride("width", null);
            cardEl.SetStyleOverride("height", null);
        }
    }
}
