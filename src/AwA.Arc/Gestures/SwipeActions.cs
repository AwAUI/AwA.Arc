using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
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
    Action? OnInvoke = null)
{
    /// <summary>
    /// When true, the action runs immediately and the row springs back to rest instead of sliding away and collapsing
    /// (matches <c>TKCode.Arc.SwipeAction.KeepsRow</c>).
    /// </summary>
    public bool KeepsRow { get; init; }
}

/// <summary>Event data raised when a <see cref="SwipeAction"/> is committed on a <see cref="SwipeActionsRow"/>.</summary>
public sealed record SwipeActionInvokedEventArgs(
    SwipeAction Action,
    SwipeActionSide Side,
    SwipeActionsRow Row,
    string? RowId);

/// <summary>
/// Row entry for <see cref="SwipeActions"/> list container.
/// </summary>
public sealed record SwipeActionsItem(
    string Id,
    string Label,
    Node Content,
    IReadOnlyList<SwipeAction>? LeadingActions = null,
    IReadOnlyList<SwipeAction>? TrailingActions = null)
{
    /// <summary>Per-row full-swipe override; null inherits from the parent <see cref="SwipeActions"/>.</summary>
    public bool? IsFullSwipeEnabled { get; init; }

    /// <summary>Optional left inset (px) for the row's bottom hairline separator.</summary>
    public double? SeparatorInset { get; init; }
}

/// <summary>
/// iOS-Mail / Arc swipeable row with exact 1:1 <c>TKCode.Arc</c> physics:
/// directional horizontal drag locking (8 px slop with vertical scroll pass-through),
/// proportional action layer expansion and icon/label reveal on <see cref="DrawingSurface"/>,
/// 0.55 rubber-band stretch, full-swipe commit threshold with 20 px hysteresis and cover-stretch animation,
/// velocity-preserving spring settle (<see cref="ArcSpring.Smooth"/> / <see cref="ArcSpring.Snappy"/> / <see cref="ArcSpring.Morph"/>),
/// slide-away + height collapse + fade + 1400 ms auto-restore, coordinated <see cref="SwipeActionsGroup"/> single-open
/// sibling closure, and a keyboard-accessible More actions menu — all animated imperatively with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SwipeActionsRow : Component
{
    /// <summary>Default accessible label format for the More actions button; <c>{0}</c> is the row's <see cref="Label"/>.</summary>
    public const string DefaultMoreActionsFormat = "More actions for {0}";

    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<bool> _menuOpen = new(false);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _hostRef = new();
    private readonly Ref<Element> _actionsSurfaceRef = new();
    private readonly Ref<Element> _trayOverlayRef = new();
    private readonly Ref<Element> _leadingTrayRef = new();
    private readonly Ref<Element> _trailingTrayRef = new();
    private readonly Ref<Element> _moreBtnRef = new();

    private readonly SwipeActionsRenderer _renderer = new();
    private readonly SwipeActionsDragTracker _dragTracker = new(SwipeActionsMath.Slop);
    private readonly Action<DrawingSurfacePaintContext> _drawDelegate;

    private SpringChannel _xSpring;
    private SpringChannel _coverSpring;
    private SpringChannel _presenceSpring = new(1.0);
    private TweenChannel _fadeTween = new(1.0);

    private double _offset;
    private double _coverProgress;
    private double _presence = 1.0;
    private double _fade = 1.0;
    private (SwipeActionSide Side, int Index)? _covering;

    private bool _initializedFromDefault;
    private bool _isDragging;
    private bool _armed;
    private bool _leaving;
    private bool _pressWhileOpen;
    private bool _pointerCaptured;
    private long _dragPointerId = -1;
    private double _dragOrigin;
    private double _dragBase;
    private double _naturalHeight = SwipeActionsMath.MinRowHeight;
    private double _rowWidth = 360.0;
    private int _leaveToken;
    private SwipeActionSide _currentOpenSide = SwipeActionSide.None;
    private SwipeActionSide? _lastControlledOpenSide;
    private (SwipeAction Action, SwipeActionSide Side)? _pendingInvoke;

    private IDisposable? _frameTimer;
    private IDisposable? _restoreTimer;
    private Action? _frameTickAction;
    private bool _dismissAttached;
    private SwipeActionsGroup? _registeredGroup;
    private SwipeActions.ListScope? _scope;

    // Cached last imperative values to avoid redundant style/attribute writes
    private string? _lastTransform;
    private string? _lastHeightOverride;
    private string? _lastOpacityOverride;
    private int _buildCount;

    public SwipeActionsRow()
    {
        _drawDelegate = PaintActions;
    }

    #region Public Properties

    /// <summary>Optional row identifier used by <see cref="SwipeActionsGroup"/> and <see cref="SwipeActions"/>.</summary>
    public string? RowId { get; set; }

    /// <summary>Accessible row label (used in the More actions button's accessible name).</summary>
    public string Label { get; set; } = "Row";

    /// <summary>Actions revealed when swiping right (leading edge); index 0 is outermost and commits on full swipe.</summary>
    public IReadOnlyList<SwipeAction> LeadingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Actions revealed when swiping left (trailing edge); last index is outermost and commits on full swipe.</summary>
    public IReadOnlyList<SwipeAction> TrailingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Controlled currently revealed side.</summary>
    public SwipeActionSide? OpenSide { get; set; }

    /// <summary>Initial uncontrolled open side.</summary>
    public SwipeActionSide DefaultOpenSide { get; set; } = SwipeActionSide.None;

    /// <summary>Invoked when the revealed side changes.</summary>
    public Action<SwipeActionSide>? OpenSideChanged { get; set; }

    /// <summary>Invoked when any leading or trailing action is triggered.</summary>
    public Action<SwipeAction>? OnActionInvoked { get; set; }

    /// <summary>Rich event callback raised with action, side, row, and row id.</summary>
    public Action<SwipeActionInvokedEventArgs>? ActionInvoked { get; set; }

    /// <summary>Lets a long swipe commit the outermost action without a tap; null follows the parent list (default true).</summary>
    public bool? IsFullSwipeEnabled { get; set; }

    /// <summary>Left inset of the bottom hairline separator in px (Arc default: 16).</summary>
    public double SeparatorInset { get; set; } = SwipeActionsMath.DefaultSeparatorInset;

    /// <summary>Width of one revealed action at rest (Arc default: 76 px).</summary>
    public double ActionExtent { get; set; } = SwipeActionsMath.DefaultActionExtent;

    /// <summary>Shows a 32x32 More actions button on the row for keyboard &amp; mouse users (default true).</summary>
    public bool ShowMoreButton { get; set; } = true;

    /// <summary>
    /// When true, clicking the More actions button opens the floating Arc More actions dropdown menu (1:1 TKCode.Arc);
    /// when false (default for backwards compatibility), clicking it toggles the swipe tray open and ArrowDown/ArrowUp opens the menu.
    /// Null inherits from parent <see cref="SwipeActions"/>.
    /// </summary>
    public bool? MoreButtonOpensMenu { get; set; }

    /// <summary>
    /// When true, removing actions (<see cref="SwipeAction.KeepsRow"/> == false) defer invoking <see cref="OnActionInvoked"/>
    /// until the slide-away + collapse + fade animation completes (1:1 TKCode.Arc). Null inherits from parent <see cref="SwipeActions"/>.
    /// </summary>
    public bool? DeferInvokeUntilCollapsed { get; set; }

    /// <summary>Format string for the More actions button accessible name; <c>{0}</c> is <see cref="Label"/>.</summary>
    public string? MoreActionsFormat { get; set; }

    /// <summary>Optional external group coordinator; automatically inherited when placed inside <see cref="SwipeActions"/>.</summary>
    public SwipeActionsGroup? Group { get; set; }

    /// <summary>Primary row content.</summary>
    public Node? Content { get; set; }

    /// <summary>Alternative child nodes when <see cref="Content"/> is null.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the row container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    #endregion

    #region Live Inspection Properties (Zero-Rebuild Diagnostics & Public Control)

    /// <summary>Current horizontal content offset in px (positive = leading revealed, negative = trailing revealed).</summary>
    public double CurrentOffset => _offset;

    /// <summary>Current revealed side (or heading there).</summary>
    public SwipeActionSide CurrentOpenSide => _currentOpenSide;

    /// <summary>Current full-swipe cover stretch progress (0..1).</summary>
    public double CoverProgress => _coverProgress;

    /// <summary>True when a full swipe has crossed the commit threshold (subject to 20 px hysteresis).</summary>
    public bool IsFullSwipeArmed => _armed;

    /// <summary>True while a horizontal drag gesture is active on this row.</summary>
    public bool IsDragging => _isDragging;

    /// <summary>True while the row is sliding away / collapsing after a removing action.</summary>
    public bool IsLeaving => _leaving;

    /// <summary>Current height presence factor (1 = normal, 0 = collapsed).</summary>
    public double Presence => _presence;

    /// <summary>Current opacity fade factor (1 = visible, 0 = faded out).</summary>
    public double FadeOpacity => _fade;

    /// <summary>True while any spring or tween animation channel is running on this row.</summary>
    public bool IsAnimating => _xSpring.Active || _coverSpring.Active || _presenceSpring.Active || _fadeTween.Active;

    /// <summary>True when the More actions dropdown menu is currently open.</summary>
    public bool IsMoreMenuOpen => _menuOpen.Peek();

    internal string EffectiveRowId => RowId ?? Key?.ToString() ?? Label;
    internal Element? MoreButtonElement => _moreBtnRef.Current;
    internal int BuildCount => _buildCount;

    #endregion

    #region Public Methods (TKCode.Arc Parity)

    /// <summary>Springs the row open to <paramref name="side"/> (or closes it when <see cref="SwipeActionSide.None"/>).</summary>
    public void Open(SwipeActionSide side)
    {
        if (_leaving)
        {
            return;
        }
        var actions = ActionsOf(side);
        if (side == SwipeActionSide.None || actions.Count == 0)
        {
            Settle(0.0);
            return;
        }
        double target = SwipeActionsMath.Direction(side) * SwipeActionsMath.OpenWidth(actions.Count, ActionExtent);
        Settle(target);
    }

    /// <summary>Springs the row back to its closed resting position.</summary>
    public void Close()
    {
        if (_menuOpen.Peek())
        {
            _menuOpen.Value = false;
        }
        if (!_leaving && (Math.Abs(_offset) > 0.01 || _currentOpenSide != SwipeActionSide.None))
        {
            Settle(0.0);
        }
        else if (_currentOpenSide != SwipeActionSide.None)
        {
            SetOpenSideInternal(SwipeActionSide.None, notifyControlled: true);
        }
    }

    /// <summary>Programmatically commits <paramref name="action"/> as if tapped or chosen from the More actions menu.</summary>
    public void Run(SwipeAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var leading = EffectiveLeading;
        for (int i = 0; i < leading.Count; i++)
        {
            if (ReferenceEquals(leading[i], action) || string.Equals(leading[i].Id, action.Id, StringComparison.Ordinal))
            {
                Commit(SwipeActionSide.Leading, i, 0.0);
                return;
            }
        }
        var trailing = EffectiveTrailing;
        for (int i = 0; i < trailing.Count; i++)
        {
            if (ReferenceEquals(trailing[i], action) || string.Equals(trailing[i].Id, action.Id, StringComparison.Ordinal))
            {
                Commit(SwipeActionSide.Trailing, i, 0.0);
                return;
            }
        }
    }

    /// <summary>Opens the row's accessible More actions menu.</summary>
    public void OpenMenu()
    {
        if (_leaving || !HasActions)
        {
            return;
        }
        EffectiveGroup?.NotifyRowOpened(this);
        _menuOpen.Value = true;
    }

    /// <summary>Closes the row's accessible More actions menu.</summary>
    public void CloseMenu()
    {
        if (_menuOpen.Peek())
        {
            _menuOpen.Value = false;
            if (_currentOpenSide == SwipeActionSide.None)
            {
                EffectiveGroup?.NotifyRowClosed(this);
            }
        }
    }

    #endregion

    #region Effective Configuration

    private bool UsesOwnActions =>
        _scope is null ||
        (LeadingActions is { Count: > 0 }) ||
        (TrailingActions is { Count: > 0 });

    private IReadOnlyList<SwipeAction> EffectiveLeading
        => UsesOwnActions
            ? (LeadingActions ?? Array.Empty<SwipeAction>())
            : (_scope?.LeadingActions ?? Array.Empty<SwipeAction>());

    private IReadOnlyList<SwipeAction> EffectiveTrailing
        => UsesOwnActions
            ? (TrailingActions ?? Array.Empty<SwipeAction>())
            : (_scope?.TrailingActions ?? Array.Empty<SwipeAction>());

    internal IReadOnlyList<SwipeAction> ActionsOf(SwipeActionSide side) => side switch
    {
        SwipeActionSide.Leading => EffectiveLeading,
        SwipeActionSide.Trailing => EffectiveTrailing,
        _ => Array.Empty<SwipeAction>(),
    };

    private bool HasActions => EffectiveLeading.Count + EffectiveTrailing.Count > 0;

    private bool EffectiveFullSwipe => IsFullSwipeEnabled ?? _scope?.IsFullSwipeEnabled ?? true;

    private bool EffectiveMoreOpensMenu => MoreButtonOpensMenu ?? _scope?.MoreButtonOpensMenu ?? false;

    private bool EffectiveDeferInvoke => DeferInvokeUntilCollapsed ?? _scope?.DeferInvokeUntilCollapsed ?? false;

    private SwipeActionsGroup? EffectiveGroup => Group ?? _scope?.Group;

    private double RowWidth
    {
        get
        {
            if (_rootRef.Current is { IsAttached: true } el)
            {
                float w = el.GetBoundingClientRect().Width;
                if (w > 1f)
                {
                    _rowWidth = w;
                }
            }
            return _rowWidth > 1.0 ? _rowWidth : 360.0;
        }
    }

    private string FormatMoreLabel()
    {
        if (string.IsNullOrEmpty(Label))
        {
            return "More actions";
        }
        string fmt = MoreActionsFormat ?? _scope?.MoreActionsFormat ?? DefaultMoreActionsFormat;
        return string.Format(CultureInfo.CurrentCulture, fmt, Label);
    }

    #endregion

    #region Lifecycle & Build

    protected override void OnMount()
    {
        SyncGroupRegistration();
        MeasureRowBox();
        if (_currentOpenSide != SwipeActionSide.None)
        {
            EffectiveGroup?.NotifyRowOpened(this);
            AttachDismiss();
        }
        ApplyVisualState();
    }

    protected override void OnUnmount()
    {
        _dragPointerId = -1;
        _isDragging = false;
        _pointerCaptured = false;
        StopTimers();
        DetachDismiss();
        _registeredGroup?.Unregister(this);
        _registeredGroup = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        TryUse<SwipeActions.ListScope>(out _scope);
        SyncGroupRegistration();

        var leading = EffectiveLeading;
        var trailing = EffectiveTrailing;
        var syncedSide = OpenSide ?? DefaultOpenSide;

        // Initialize resting offset immediately on first build so resting-open rows render open on frame 1
        if (!_initializedFromDefault)
        {
            _initializedFromDefault = true;
            _currentOpenSide = syncedSide;
            _lastControlledOpenSide = OpenSide;
            double initialOffset = RestingOffsetFor(syncedSide, leading.Count, trailing.Count);
            _offset = initialOffset;
            _xSpring.Jump(initialOffset);
        }
        else if (OpenSide.HasValue && OpenSide != _lastControlledOpenSide)
        {
            _lastControlledOpenSide = OpenSide;
            if (!_isDragging && !_leaving && OpenSide.Value != _currentOpenSide)
            {
                double target = RestingOffsetFor(OpenSide.Value, leading.Count, trailing.Count);
                _currentOpenSide = OpenSide.Value;
                if (IsMounted)
                {
                    Settle(target);
                }
                else
                {
                    _offset = target;
                    _xSpring.Jump(target);
                }
            }
        }

        // 1. Visual action layers painted on a single DrawingSurface underneath the foreground content
        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _actionsSurfaceRef,
            ClipToBounds = true,
            Class = "absolute inset-0 z-0 size-full select-none",
            OnPointerDown = OnActionsSurfacePointerDown,
            OnPointerUp = OnActionsSurfacePointerUp,
        };
        surface.Attributes["data-slot"] = "arc-swipe-actions-layer";
        surface.Attributes["aria-hidden"] = "true";

        // 2. Transparent hit-target buttons for revealed actions (preserves ParityTrack2Tests & direct tap hit targets)
        var trayChildren = new NodeList(2);
        if (leading.Count > 0)
        {
            var btns = new NodeList(leading.Count);
            for (int i = 0; i < leading.Count; i++)
            {
                btns.Add(BuildActionHitTarget(leading[i], SwipeActionSide.Leading, i));
            }
            var leadingTray = new Div
            {
                Ref = _leadingTrayRef,
                Class = ArcParts.Cn(
                    "flex h-full items-stretch",
                    _currentOpenSide == SwipeActionSide.Leading && !_isDragging ? "pointer-events-auto" : "pointer-events-none"),
                Children = btns,
            };
            leadingTray.Attributes["data-slot"] = "arc-swipe-leading-tray";
            leadingTray.Attributes["aria-hidden"] = "true";
            trayChildren.Add(leadingTray);
        }
        else
        {
            trayChildren.Add(new Div());
        }

        if (trailing.Count > 0)
        {
            var btns = new NodeList(trailing.Count);
            for (int i = 0; i < trailing.Count; i++)
            {
                btns.Add(BuildActionHitTarget(trailing[i], SwipeActionSide.Trailing, i));
            }
            var trailingTray = new Div
            {
                Ref = _trailingTrayRef,
                Class = ArcParts.Cn(
                    "ml-auto flex h-full items-stretch",
                    _currentOpenSide == SwipeActionSide.Trailing && !_isDragging ? "pointer-events-auto" : "pointer-events-none"),
                Children = btns,
            };
            trailingTray.Attributes["data-slot"] = "arc-swipe-trailing-tray";
            trailingTray.Attributes["aria-hidden"] = "true";
            trayChildren.Add(trailingTray);
        }

        var trayOverlay = new Div
        {
            Ref = _trayOverlayRef,
            Class = ArcParts.Cn(
                "absolute inset-0 flex items-stretch justify-between pointer-events-none",
                _currentOpenSide != SwipeActionSide.None && !_isDragging ? "z-20" : "z-0"),
            Children = trayChildren,
        };
        trayOverlay.Attributes["aria-hidden"] = "true";

        // 3. Foreground content body (PART_Body + PART_MoreButton + PART_Separator inside PART_ContentHost)
        var bodyChildren = new NodeList(2)
        {
            new Div
            {
                Class = "min-w-0 flex-1",
                Children = Content is not null ? [Content] : (Children ?? new NodeList()),
            },
        };

        if (ShowMoreButton && HasActions)
        {
            bodyChildren.Add(BuildMoreControl(leading, trailing));
        }

        var body = new Div
        {
            Class = "flex min-h-[64px] w-full items-center gap-2 bg-surface py-3 pl-4 pr-2 text-foreground",
            Children = bodyChildren,
        };
        body.Attributes["data-slot"] = "arc-swipe-row-body";

        var separator = new Div
        {
            Class = "pointer-events-none absolute right-0 bottom-0 h-px bg-border",
            Style = FormattableString.Invariant($"left: {Math.Max(0.0, SeparatorInset):0.##}px;"),
        };
        separator.Attributes["data-slot"] = "arc-swipe-separator";
        separator.Attributes["aria-hidden"] = "true";

        var contentHost = new Div
        {
            Ref = _hostRef,
            TabIndex = 0,
            Class = "relative z-10 w-full select-none bg-surface outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring cursor-grab",
            Style = Math.Abs(_offset) > 0.01
                ? FormattableString.Invariant($"transform: translateX({_offset:0.##}px);")
                : null,
            OnPointerDown = OnHostPointerDown,
            OnPointerMove = OnHostPointerMove,
            OnPointerUp = OnHostPointerUp,
            OnPointerCancel = OnHostPointerCancel,
            OnKeyDown = OnHostKeyDown,
            Children = [body, separator],
        };
        contentHost.Attributes["data-slot"] = "arc-swipe-row-content";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.ListItem,
            AriaLabel = Label,
            Children = [surface, trayOverlay, contentHost],
        };
        root.Attributes["data-open-side"] = _currentOpenSide.ToString().ToLowerInvariant();
        root.Attributes["data-offset"] = _offset.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["data-dragging"] = _isDragging ? "true" : "false";
        root.Attributes["data-armed"] = _armed ? "true" : "false";
        root.Attributes["data-leaving"] = _leaving ? "true" : "false";
        root.Attributes["data-has-actions"] = HasActions ? "true" : "false";

        return ArcParts.Style(
            root,
            "arc-swipe-actions-row",
            "relative w-full overflow-hidden bg-surface",
            Class,
            Rest);
    }

    private Node BuildMoreControl(IReadOnlyList<SwipeAction> leading, IReadOnlyList<SwipeAction> trailing)
    {
        bool menuOpen = _menuOpen.Value;
        string moreLabel = FormatMoreLabel();

        bool opensMenuOnClick = EffectiveMoreOpensMenu;

        var moreBtn = new UIButton
        {
            Ref = _moreBtnRef,
            AriaLabel = moreLabel,
            Class = ArcParts.Cn(
                "flex size-8 shrink-0 items-center justify-center rounded-[12px] outline-none select-none cursor-pointer transition-colors " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-1 focus-visible:ring-offset-surface",
                menuOpen
                    ? "bg-surface-muted text-foreground"
                    : "bg-transparent text-muted hover:bg-surface-muted hover:text-foreground"),
            OnKeyDown = OnMoreKeyDown,
            OnClick = e =>
            {
                e.StopPropagation();
                if (_leaving)
                {
                    e.PreventDefault();
                    return;
                }
                if (!opensMenuOnClick)
                {
                    var target = _currentOpenSide != SwipeActionSide.None
                        ? SwipeActionSide.None
                        : (trailing.Count > 0 ? SwipeActionSide.Trailing : SwipeActionSide.Leading);
                    Open(target);
                }
            },
            Children = [ArcParts.Glyph(ArcIcons.Ellipsis, "size-[18px] shrink-0 pointer-events-none")],
        };
        moreBtn.Attributes["type"] = "button";
        moreBtn.Attributes["data-slot"] = "arc-swipe-more";
        moreBtn.Attributes["aria-haspopup"] = "menu";
        moreBtn.Attributes["aria-expanded"] = menuOpen ? "true" : "false";

        // Build menu items in the exact TKCode.Arc order: Leading actions, then Trailing actions
        var menuItems = new List<ArcMenuItem>(leading.Count + trailing.Count);
        for (int i = 0; i < leading.Count; i++)
        {
            int idx = i;
            var act = leading[i];
            menuItems.Add(new ArcMenuItem(
                Id: "leading-" + act.Id + "-" + idx.ToString(CultureInfo.InvariantCulture),
                Label: act.Label,
                Icon: act.Icon,
                Danger: act.Tone == SwipeActionTone.Danger,
                OnClick: () => OnMenuActionSelected(SwipeActionSide.Leading, idx)));
        }
        for (int i = 0; i < trailing.Count; i++)
        {
            int idx = i;
            var act = trailing[i];
            menuItems.Add(new ArcMenuItem(
                Id: "trailing-" + act.Id + "-" + idx.ToString(CultureInfo.InvariantCulture),
                Label: act.Label,
                Icon: act.Icon,
                Danger: act.Tone == SwipeActionTone.Danger,
                OnClick: () => OnMenuActionSelected(SwipeActionSide.Trailing, idx)));
        }

        Node anchorOrTrigger = opensMenuOnClick
            ? new PopoverPrimitive.Trigger
            {
                AsChild = true,
                Children = [moreBtn],
            }
            : new PopoverPrimitive.Anchor
            {
                AsChild = true,
                Children = [moreBtn],
            };

        return new PopoverPrimitive.Root
        {
            Open = menuOpen,
            OnOpenChange = next =>
            {
                _menuOpen.Value = next;
                if (next)
                {
                    EffectiveGroup?.NotifyRowOpened(this);
                }
                else if (_currentOpenSide == SwipeActionSide.None)
                {
                    EffectiveGroup?.NotifyRowClosed(this);
                }
            },
            Children =
            [
                anchorOrTrigger,
                new ArcMenuSurface
                {
                    Items = menuItems,
                    Side = Side.Bottom,
                    Align = PopperAlign.End,
                    SideOffset = (float)SwipeActionsMath.MenuGap,
                    Class = "min-w-[176px]",
                },
            ],
        };
    }

    private UIButton BuildActionHitTarget(SwipeAction action, SwipeActionSide side, int index)
    {
        var capturedSide = side;
        int capturedIndex = index;
        var btn = new UIButton
        {
            TabIndex = -1,
            Class = "h-full shrink-0 border-0 p-0 m-0 outline-none cursor-pointer",
            Style = FormattableString.Invariant($"width: {ActionExtent:0.##}px; background-color: transparent; border: none; border-radius: 0px; opacity: 0;"),
            OnClick = e =>
            {
                e.StopPropagation();
                Commit(capturedSide, capturedIndex, 0.0);
            },
            Children = new NodeList(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-swipe-action";
        btn.Attributes["data-action-id"] = action.Id;
        btn.Attributes["data-side"] = side == SwipeActionSide.Leading ? "leading" : "trailing";
        btn.Attributes["aria-hidden"] = "true";
        return btn;
    }

    private void SyncGroupRegistration()
    {
        var next = EffectiveGroup;
        if (!ReferenceEquals(_registeredGroup, next))
        {
            _registeredGroup?.Unregister(this);
            _registeredGroup = next;
            _registeredGroup?.Register(this);
        }
    }

    private double RestingOffsetFor(SwipeActionSide side, int leadingCount, int trailingCount) => side switch
    {
        SwipeActionSide.Leading when leadingCount > 0 => SwipeActionsMath.OpenWidth(leadingCount, ActionExtent),
        SwipeActionSide.Trailing when trailingCount > 0 => -SwipeActionsMath.OpenWidth(trailingCount, ActionExtent),
        _ => 0.0,
    };

    #endregion

    #region Painting (DrawingSurface)

    private void PaintActions(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width > 1f)
        {
            _rowWidth = box.Width;
        }
        if (box.Height > 1f && !_leaving)
        {
            _naturalHeight = box.Height;
        }

        var dc = ctx.DrawingContext;
        dc.Save();
        if (box.X != 0f || box.Y != 0f)
        {
            dc.Translate(box.X, box.Y);
        }

        _renderer.Render(dc, ctx.TextEngine, new Size(box.Width, box.Height), new SwipeActionsRenderer.PaintState
        {
            Tokens = ArcThemeManager.Tokens,
            LeadingActions = EffectiveLeading,
            TrailingActions = EffectiveTrailing,
            Offset = _offset,
            Covering = _covering,
            CoverProgress = _coverProgress,
            ActionExtent = ActionExtent,
        });

        dc.Restore();
    }

    #endregion

    #region Pointer Gesture & Drag Tracking

    private TimeSpan NowTime() => Root?.Clock?.Now ?? TimeSpan.Zero;

    private (SwipeActionSide Side, int Index)? _surfacePressedAction;

    private void OnActionsSurfacePointerDown(PointerEvent e)
    {
        if (_leaving || (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left))
        {
            return;
        }
        _surfacePressedAction = HitTestSurfacePoint(e.Position);
        if (_surfacePressedAction is not null)
        {
            e.StopPropagation();
        }
    }

    private void OnActionsSurfacePointerUp(PointerEvent e)
    {
        var pressed = _surfacePressedAction;
        _surfacePressedAction = null;
        if (pressed is { } target && HitTestSurfacePoint(e.Position) == target)
        {
            e.StopPropagation();
            Commit(target.Side, target.Index, 0.0);
        }
    }

    private (SwipeActionSide Side, int Index)? HitTestSurfacePoint(Point viewportPoint)
    {
        if (_actionsSurfaceRef.Current is not { IsAttached: true } surface || Math.Abs(_offset) < 0.5)
        {
            return null;
        }
        var box = surface.GetBoundingClientRect();
        var local = new Point(viewportPoint.X - box.X, viewportPoint.Y - box.Y);
        var side = SwipeActionsMath.SideOf(_offset);
        var actions = ActionsOf(side);
        int? coverRank = _covering is { } c && c.Side == side && c.Index < actions.Count
            ? SwipeActionsMath.RankOfAction(side, c.Index, actions.Count)
            : null;
        int idx = SwipeActionsMath.HitTestRank(
            local,
            side,
            actions.Count,
            _offset,
            coverRank,
            _coverProgress,
            box.Width,
            box.Height,
            ActionExtent);
        return idx >= 0 ? (side, idx) : null;
    }

    private void OnHostPointerDown(PointerEvent e)
    {
        if (_leaving)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (!HasActions)
        {
            return;
        }

        // Presses on the More button still allow starting a swipe past the 8px slop; a plain click opens its menu / toggles tray
        bool pressedOnMore = e.Target is not null && _moreBtnRef.Current is { } moreEl && moreEl.IsInclusiveAncestorOf(e.Target);

        MeasureRowBox();

        // Catch the row mid-flight: the drag continues seamlessly from its live offset
        _xSpring.Stop();
        _dragOrigin = _offset;
        _pressWhileOpen = !pressedOnMore && Math.Abs(_offset) > 0.5;
        _dragPointerId = e.PointerId;
        _pointerCaptured = false;
        _dragTracker.Begin(e.Position, NowTime());
    }

    private void OnHostPointerMove(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId || _leaving)
        {
            return;
        }

        var transition = _dragTracker.Move(e.Position, NowTime());
        switch (transition)
        {
            case SwipeDragTransition.Started:
                _dragBase = _dragTracker.OffsetX;
                _isDragging = true;
                _pressWhileOpen = false;
                if (_menuOpen.Peek())
                {
                    _menuOpen.Value = false;
                }
                if (_hostRef.Current is { IsAttached: true } hostEl)
                {
                    hostEl.SetPointerCapture(e.PointerId);
                    _pointerCaptured = true;
                    hostEl.SetStyleOverride("cursor", "grabbing");
                }
                EffectiveGroup?.NotifyRowOpened(this);
                UpdateTrayInteractivity();
                ApplyDraggedOffset();
                e.PreventDefault();
                break;

            case SwipeDragTransition.Moved:
                ApplyDraggedOffset();
                e.PreventDefault();
                break;

            case SwipeDragTransition.Rejected:
                // Cross-axis (vertical) movement: hand back to parent scroll container
                _dragPointerId = -1;
                _pressWhileOpen = false;
                break;
        }
    }

    private void OnHostPointerUp(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId)
        {
            return;
        }

        ReleaseCaptureIfNeeded(e.PointerId);
        bool wasDragging = _dragTracker.End(e.Position, NowTime());
        _dragPointerId = -1;
        _isDragging = false;
        _hostRef.Current?.SetStyleOverride("cursor", null);

        if (wasDragging)
        {
            e.PreventDefault();
            Release(_dragTracker.ReleaseVelocityX);
        }
        else if (_pressWhileOpen)
        {
            // A tap on an open row closes it instead of acting on content underneath
            _pressWhileOpen = false;
            e.PreventDefault();
            Settle(0.0);
        }

        _pressWhileOpen = false;
        UpdateTrayInteractivity();
    }

    private void OnHostPointerCancel(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId)
        {
            return;
        }
        ReleaseCaptureIfNeeded(e.PointerId);
        bool wasDragging = _isDragging;
        _dragTracker.Cancel();
        _dragPointerId = -1;
        _isDragging = false;
        _pressWhileOpen = false;
        _hostRef.Current?.SetStyleOverride("cursor", null);
        if (wasDragging)
        {
            Release(0.0);
        }
        UpdateTrayInteractivity();
    }

    private void ReleaseCaptureIfNeeded(long pointerId)
    {
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            _hostRef.Current?.ReleasePointerCapture(pointerId);
        }
    }

    private void ApplyDraggedOffset()
    {
        double raw = _dragOrigin + (_dragTracker.OffsetX - _dragBase);
        double constrained = SwipeActionsMath.ConstrainOffset(
            raw,
            EffectiveLeading.Count,
            EffectiveTrailing.Count,
            RowWidth,
            EffectiveFullSwipe,
            ActionExtent);
        _offset = constrained;
        _xSpring.Jump(constrained);
        UpdateArm(constrained);
        ApplyVisualState();
    }

    private void UpdateArm(double value)
    {
        bool next = SwipeActionsMath.EvaluateArm(
            value,
            _armed,
            EffectiveLeading.Count,
            EffectiveTrailing.Count,
            RowWidth,
            EffectiveFullSwipe,
            ActionExtent);
        if (next == _armed)
        {
            return;
        }
        _armed = next;
        if (next)
        {
            var side = SwipeActionsMath.SideOf(value);
            _covering = (side, SwipeActionsMath.OutermostIndex(side, ActionsOf(side).Count));
        }
        StretchCoverTo(next ? 1.0 : 0.0);
    }

    private void Release(double velocity)
    {
        var decision = SwipeActionsMath.ResolveRelease(
            _offset,
            velocity,
            _armed,
            EffectiveLeading.Count,
            EffectiveTrailing.Count,
            RowWidth,
            EffectiveFullSwipe,
            ActionExtent);

        if (decision.Commit)
        {
            Commit(decision.Side, decision.ActionIndex, decision.LaunchVelocity);
            return;
        }

        Settle(decision.TargetOffset, velocity);
    }

    #endregion

    #region Spring Physics & Commit / Collapse / Restore

    private void StretchCoverTo(double target)
    {
        var level = ArcThemeManager.Peek().MotionLevel;
        if (level != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _coverProgress = target;
            _coverSpring.Jump(target);
            (_actionsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        _coverSpring.AnimateTo(target, ArcMotionPresets.Morph, _coverSpring.Velocity, Root.Clock.Now);
        EnsureLoop();
    }

    private void Settle(double target, double velocity = 0.0)
    {
        if (_armed || (target != 0.0 && _coverProgress > 0.001))
        {
            StretchCoverTo(0.0);
        }
        _armed = false;

        double launch = SwipeActionsMath.ClampLaunchVelocity(_offset, target, velocity);
        var targetSide = SwipeActionsMath.SideOf(target);
        var level = ArcThemeManager.Peek().MotionLevel;

        if (level != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _offset = target;
            _xSpring.Jump(target);
            if (target == 0.0)
            {
                _coverProgress = 0.0;
                _coverSpring.Jump(0.0);
                _covering = null;
            }
            SetOpenSideInternal(targetSide, notifyControlled: true);
            ApplyVisualState();
            return;
        }

        var spec = target == 0.0 ? ArcMotionPresets.Smooth : ArcMotionPresets.Snappy;
        _xSpring.AnimateTo(target, spec, launch, Root.Clock.Now);
        SetOpenSideInternal(targetSide, notifyControlled: true);
        EnsureLoop();
        ApplyVisualState();
    }

    internal void Commit(SwipeActionSide side, int index, double velocity)
    {
        var actions = ActionsOf(side);
        if (index < 0 || index >= actions.Count || _leaving)
        {
            return;
        }

        var action = actions[index];
        int direction = SwipeActionsMath.Direction(side);
        _armed = false;
        _covering = (side, index);
        StretchCoverTo(1.0);

        bool keepsRow = action.KeepsRow || action.KeepsRowOpen;
        if (keepsRow)
        {
            FireAction(action, side);
            if (!action.KeepsRowOpen)
            {
                Settle(0.0, velocity);
            }
            else
            {
                StretchCoverTo(0.0);
                _covering = null;
                ApplyVisualState();
            }
            return;
        }

        // Removing action: slide off-screen, collapse height after 120ms, fade after 340ms
        MeasureRowBox();
        _leaving = true;
        EffectiveGroup?.NotifyRowLeavingChanged();
        SetOpenSideInternal(SwipeActionSide.None, notifyControlled: true);

        double slideTarget = direction * (RowWidth + 2.0);
        double slideLaunch = Math.Sign(velocity) == direction ? velocity : 0.0;
        var level = ArcThemeManager.Peek().MotionLevel;
        var clock = Root?.Clock;

        if (level == ArcMotionLevel.Off || clock is null)
        {
            _offset = slideTarget;
            _xSpring.Jump(slideTarget);
            _coverProgress = 1.0;
            _coverSpring.Jump(1.0);
            _presence = 0.0;
            _presenceSpring.Jump(0.0);
            _fade = 0.0;
            _fadeTween.Jump(0.0);
            ApplyVisualState();
            FireAction(action, side);
            ScheduleRestoreIfNotRemoved();
            return;
        }

        var now = clock.Now;
        if (level == ArcMotionLevel.Full)
        {
            _xSpring.AnimateTo(slideTarget, ArcMotionPresets.Smooth, slideLaunch, now);
            _presenceSpring.AnimateTo(0.0, ArcMotionPresets.Smooth, 0.0, now, TimeSpan.FromMilliseconds(SwipeActionsMath.CollapseDelayMs));
            _fadeTween.AnimateTo(0.0, ArcMotionPresets.Instant, now, TimeSpan.FromMilliseconds(SwipeActionsMath.FadeDelayMs));
        }
        else // Reduced motion: fade only, no height collapse
        {
            _fadeTween.AnimateTo(0.0, TimeSpan.FromMilliseconds(SwipeActionsMath.ReducedFadeMs), now);
        }

        if (EffectiveDeferInvoke)
        {
            _pendingInvoke = (action, side);
        }
        else
        {
            FireAction(action, side);
        }

        ScheduleRestoreIfNotRemoved();
        EnsureLoop();
        ApplyVisualState();
    }

    private void FireAction(SwipeAction action, SwipeActionSide side)
    {
        action.OnInvoke?.Invoke();
        OnActionInvoked?.Invoke(action);
        var args = new SwipeActionInvokedEventArgs(action, side, this, EffectiveRowId);
        ActionInvoked?.Invoke(args);
        _scope?.NotifyActionInvoked(EffectiveRowId, action, args);
    }

    private void ScheduleRestoreIfNotRemoved()
    {
        int token = ++_leaveToken;
        _restoreTimer?.Dispose();
        _restoreTimer = null;
        if (Root?.Clock is { } clock)
        {
            _restoreTimer = clock.Schedule(TimeSpan.FromMilliseconds(SwipeActionsMath.RestoreDelayMs), () => Restore(token));
        }
    }

    private void Restore(int token)
    {
        _restoreTimer = null;
        if (!IsMounted || !_leaving || token != _leaveToken)
        {
            return;
        }
        _leaving = false;
        _pendingInvoke = null;
        EffectiveGroup?.NotifyRowLeavingChanged();

        var clock = Root?.Clock;
        var level = ArcThemeManager.Peek().MotionLevel;
        if (clock is not null && level == ArcMotionLevel.Full)
        {
            var now = clock.Now;
            _presenceSpring.AnimateTo(1.0, ArcMotionPresets.Smooth, 0.0, now);
            _fadeTween.AnimateTo(1.0, ArcMotionPresets.Standard, now);
            Settle(0.0);
        }
        else
        {
            _presence = 1.0;
            _presenceSpring.Jump(1.0);
            _fade = 1.0;
            _fadeTween.Jump(1.0);
            _offset = 0.0;
            _xSpring.Jump(0.0);
            _coverProgress = 0.0;
            _coverSpring.Jump(0.0);
            _covering = null;
            ApplyVisualState();
        }
    }

    private void EnsureLoop()
    {
        if (_frameTimer is not null || Root?.Clock is null || !IsMounted)
        {
            return;
        }
        _frameTickAction ??= StepAnimations;
        _frameTimer = Root.Clock.Schedule(FrameStep, _frameTickAction);
    }

    private void StepAnimations()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        var now = clock.Now;
        bool xSettled = false;
        if (_xSpring.Active)
        {
            xSettled = _xSpring.Step(now, restDelta: 0.25, restSpeed: 1.0);
            _offset = _xSpring.Value;
        }
        if (_coverSpring.Active)
        {
            _coverSpring.Step(now, restDelta: 0.002, restSpeed: 0.01);
            _coverProgress = Math.Clamp(_coverSpring.Value, 0.0, 1.0);
        }
        if (_presenceSpring.Active)
        {
            _presenceSpring.Step(now, restDelta: 0.002, restSpeed: 0.01);
            _presence = Math.Clamp(_presenceSpring.Value, 0.0, 1.0);
        }
        if (_fadeTween.Active)
        {
            _fadeTween.Step(now);
            _fade = Math.Clamp(_fadeTween.Value, 0.0, 1.0);
        }

        if (xSettled && Math.Abs(_offset) < 0.01 && !_leaving)
        {
            _coverProgress = 0.0;
            _coverSpring.Jump(0.0);
            _covering = null;
        }

        ApplyVisualState();

        // When a deferred removing action finishes collapsing & fading, emit the action callback now
        if (_pendingInvoke is { } pending && !_presenceSpring.Active && !_fadeTween.Active)
        {
            _pendingInvoke = null;
            FireAction(pending.Action, pending.Side);
            if (!IsMounted)
            {
                return;
            }
        }

        if (IsAnimating)
        {
            EnsureLoop();
        }
    }

    private void StopTimers()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _restoreTimer?.Dispose();
        _restoreTimer = null;
        _xSpring.Stop();
        _coverSpring.Stop();
        _presenceSpring.Stop();
        _fadeTween.Stop();
    }

    private void MeasureRowBox()
    {
        if (_rootRef.Current is { IsAttached: true } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 1f) _rowWidth = box.Width;
            if (box.Height > 1f && !_leaving && _presence >= 0.999) _naturalHeight = box.Height;
        }
    }

    #endregion

    #region Imperative Visual Sync (Zero DOM Rebuilds)

    private void ApplyVisualState()
    {
        if (_hostRef.Current is { IsAttached: true } hostEl)
        {
            string? tf = Math.Abs(_offset) > 0.01
                ? FormattableString.Invariant($"translateX({_offset:0.##}px)")
                : null;
            if (!string.Equals(_lastTransform, tf, StringComparison.Ordinal))
            {
                _lastTransform = tf;
                hostEl.SetStyleOverride("transform", tf);
            }
        }

        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            string? hOverride = _presence < 0.999
                ? FormattableString.Invariant($"{Math.Max(0.0, _naturalHeight * _presence):0.##}px")
                : null;
            if (!string.Equals(_lastHeightOverride, hOverride, StringComparison.Ordinal))
            {
                _lastHeightOverride = hOverride;
                rootEl.SetStyleOverride("height", hOverride);
            }

            string? opOverride = _fade < 0.999
                ? _fade.ToString("0.###", CultureInfo.InvariantCulture)
                : null;
            if (!string.Equals(_lastOpacityOverride, opOverride, StringComparison.Ordinal))
            {
                _lastOpacityOverride = opOverride;
                rootEl.SetStyleOverride("opacity", opOverride);
            }

            rootEl.SetAttributeOverride("data-open-side", _currentOpenSide.ToString().ToLowerInvariant());
            rootEl.SetAttributeOverride("data-offset", _offset.ToString("0.##", CultureInfo.InvariantCulture));
            rootEl.SetAttributeOverride("data-dragging", _isDragging ? "true" : "false");
            rootEl.SetAttributeOverride("data-armed", _armed ? "true" : "false");
            rootEl.SetAttributeOverride("data-leaving", _leaving ? "true" : "false");
        }

        UpdateTrayInteractivity();
        (_actionsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void UpdateTrayInteractivity()
    {
        bool openNotDragging = _currentOpenSide != SwipeActionSide.None && !_isDragging && !_leaving;
        if (_trayOverlayRef.Current is { IsAttached: true } overlayEl)
        {
            overlayEl.SetStyleOverride("z-index", openNotDragging ? "20" : "0");
        }
        if (_leadingTrayRef.Current is { IsAttached: true } leadingEl)
        {
            leadingEl.SetStyleOverride("pointer-events", openNotDragging && _currentOpenSide == SwipeActionSide.Leading ? "auto" : "none");
        }
        if (_trailingTrayRef.Current is { IsAttached: true } trailingEl)
        {
            trailingEl.SetStyleOverride("pointer-events", openNotDragging && _currentOpenSide == SwipeActionSide.Trailing ? "auto" : "none");
        }
    }

    #endregion

    #region Coordination, Keyboard & Outside Dismiss

    private void SetOpenSideInternal(SwipeActionSide side, bool notifyControlled)
    {
        if (_currentOpenSide == side)
        {
            return;
        }
        _currentOpenSide = side;
        if (notifyControlled)
        {
            OpenSideChanged?.Invoke(side);
        }

        if (side == SwipeActionSide.None)
        {
            if (!_menuOpen.Peek())
            {
                EffectiveGroup?.NotifyRowClosed(this);
            }
            DetachDismiss();
        }
        else
        {
            EffectiveGroup?.NotifyRowOpened(this);
            AttachDismiss();
        }
        UpdateTrayInteractivity();
    }

    /// <summary>Called by <see cref="SwipeActionsGroup"/> when a sibling row opens.</summary>
    internal void CloseForOthers()
    {
        if (_menuOpen.Peek())
        {
            _menuOpen.Value = false;
        }
        if (!_leaving && !_isDragging && (Math.Abs(_offset) > 0.01 || _currentOpenSide != SwipeActionSide.None))
        {
            Settle(0.0);
        }
    }

    private void AttachDismiss()
    {
        if (_dismissAttached || Root is null)
        {
            return;
        }
        _dismissAttached = true;
        Root.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        Root.Input.PreviewKeyDown += OnRootPreviewKeyDown;
    }

    private void DetachDismiss()
    {
        if (!_dismissAttached || Root is null)
        {
            _dismissAttached = false;
            return;
        }
        _dismissAttached = false;
        Root.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
        Root.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (_currentOpenSide == SwipeActionSide.None)
        {
            return;
        }
        if (e.Target is not null && _rootRef.Current is { } rootEl && rootEl.IsInclusiveAncestorOf(e.Target))
        {
            return;
        }
        Close();
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _currentOpenSide != SwipeActionSide.None && !_menuOpen.Peek())
        {
            e.PreventDefault();
            Close();
        }
    }

    private void OnHostKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _currentOpenSide != SwipeActionSide.None)
        {
            e.PreventDefault();
            Close();
        }
    }

    private void OnMoreKeyDown(KeyEvent e)
    {
        if (e.Key is "ArrowDown" or "ArrowUp")
        {
            e.PreventDefault();
            if (!_menuOpen.Peek())
            {
                OpenMenu();
            }
        }
        else if (e.Key == "Escape")
        {
            if (_menuOpen.Peek())
            {
                e.PreventDefault();
                CloseMenu();
            }
            else if (_currentOpenSide != SwipeActionSide.None)
            {
                e.PreventDefault();
                Close();
            }
        }
    }

    private void OnMenuActionSelected(SwipeActionSide side, int index)
    {
        var actions = ActionsOf(side);
        if (index < 0 || index >= actions.Count)
        {
            return;
        }
        bool keeps = actions[index].KeepsRow || actions[index].KeepsRowOpen;
        Element? nextFocus = keeps ? null : EffectiveGroup?.NeighbourFocusTarget(this);
        Commit(side, index, 0.0);
        nextFocus?.Focus();
    }

    #endregion

    #region Internal Spring / Tween Channels

    private struct SpringChannel
    {
        private SpringSpec _spec;
        private double _x0;
        private double _v0;
        private TimeSpan _startTime;

        public SpringChannel(double initial)
        {
            Value = initial;
            Target = initial;
        }

        public double Value { get; private set; }
        public double Velocity { get; private set; }
        public double Target { get; private set; }
        public bool Active { get; private set; }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            Active = false;
        }

        public void Stop()
        {
            Velocity = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, double initialVelocity, TimeSpan now, TimeSpan delay = default)
        {
            if (Math.Abs(Value - target) < 1e-4 && Math.Abs(initialVelocity) < 1e-3)
            {
                Jump(target);
                return;
            }
            _spec = spec;
            Target = target;
            _x0 = Value - target;
            _v0 = initialVelocity;
            _startTime = now + delay;
            Velocity = initialVelocity;
            Active = true;
        }

        public bool Step(TimeSpan now, double restDelta, double restSpeed)
        {
            if (!Active)
            {
                return false;
            }
            double elapsed = (now - _startTime).TotalSeconds;
            if (elapsed <= 0.0)
            {
                return false;
            }
            var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, elapsed);
            if ((Math.Abs(dx) < restDelta && Math.Abs(v) < restSpeed) || elapsed > 8.0)
            {
                Jump(Target);
                return true;
            }
            Value = Target + dx;
            Velocity = v;
            return false;
        }
    }

    private struct TweenChannel
    {
        private double _from;
        private double _to;
        private double _durationSeconds;
        private TimeSpan _startTime;

        public TweenChannel(double initial)
        {
            Value = initial;
            _from = initial;
            _to = initial;
        }

        public double Value { get; private set; }
        public bool Active { get; private set; }

        public void Jump(double value)
        {
            Value = value;
            _from = value;
            _to = value;
            Active = false;
        }

        public void Stop() => Active = false;

        public void AnimateTo(double target, TimeSpan duration, TimeSpan now, TimeSpan delay = default)
        {
            if (duration <= TimeSpan.Zero || Math.Abs(Value - target) < 1e-4)
            {
                Jump(target);
                return;
            }
            _from = Value;
            _to = target;
            _durationSeconds = duration.TotalSeconds;
            _startTime = now + delay;
            Active = true;
        }

        public bool Step(TimeSpan now)
        {
            if (!Active)
            {
                return false;
            }
            double elapsed = (now - _startTime).TotalSeconds;
            if (elapsed <= 0.0)
            {
                return false;
            }
            if (elapsed >= _durationSeconds)
            {
                Jump(_to);
                return true;
            }
            double t = elapsed / _durationSeconds;
            // Cubic ease-out matching Arc standard/enter curve
            double inv = 1.0 - t;
            double eased = 1.0 - inv * inv * inv;
            Value = _from + (_to - _from) * eased;
            return false;
        }
    }

    #endregion
}

/// <summary>
/// Coordinated list of <see cref="SwipeActionsRow"/> items ensuring at most one row stays open at a time,
/// sharing default <see cref="LeadingActions"/> / <see cref="TrailingActions"/> and fading its frame when all rows leave.
/// Supports both data-driven <see cref="Items"/> and inline <see cref="SwipeActionsRow"/> <see cref="Children"/>.
/// </summary>
public sealed partial class SwipeActions : Component
{
    private readonly SwipeActionsGroup _ownGroup = new();
    private readonly Ref<Element> _listRef = new();
    private readonly Ref<Element> _frameRef = new();
    private readonly Ref<Element> _outlineRef = new();
    private SwipeActionsGroup? _subscribedGroup;

    internal sealed class ListScope
    {
        private readonly SwipeActions _owner;

        public ListScope(SwipeActions owner, SwipeActionsGroup group)
        {
            _owner = owner;
            Group = group;
        }

        public SwipeActionsGroup Group { get; }
        public IReadOnlyList<SwipeAction> LeadingActions => _owner.LeadingActions ?? Array.Empty<SwipeAction>();
        public IReadOnlyList<SwipeAction> TrailingActions => _owner.TrailingActions ?? Array.Empty<SwipeAction>();
        public bool IsFullSwipeEnabled => _owner.IsFullSwipeEnabled;
        public bool MoreButtonOpensMenu => _owner.MoreButtonOpensMenu;
        public bool DeferInvokeUntilCollapsed => _owner.DeferInvokeUntilCollapsed;
        public string MoreActionsFormat => _owner.MoreActionsFormat;

        public void NotifyActionInvoked(string rowId, SwipeAction action, SwipeActionInvokedEventArgs args)
        {
            _owner.OnActionInvoked?.Invoke(rowId, action);
            _owner.ActionInvoked?.Invoke(args);
        }
    }

    /// <summary>Items rendered as coordinated swipeable rows.</summary>
    public IReadOnlyList<SwipeActionsItem> Items { get; set; } = Array.Empty<SwipeActionsItem>();

    /// <summary>Optional inline <see cref="SwipeActionsRow"/> children when not using <see cref="Items"/>.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Default leading actions applied to rows that do not declare their own.</summary>
    public IReadOnlyList<SwipeAction> LeadingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Default trailing actions applied to rows that do not declare their own.</summary>
    public IReadOnlyList<SwipeAction> TrailingActions { get; set; } = Array.Empty<SwipeAction>();

    /// <summary>Allows a long swipe to commit the outermost action on rows that do not override it (default true).</summary>
    public bool IsFullSwipeEnabled { get; set; } = true;

    /// <summary>Accessible name format for each row's More actions button (<c>{0}</c> is the row label).</summary>
    public string MoreActionsFormat { get; set; } = SwipeActionsRow.DefaultMoreActionsFormat;

    /// <summary>
    /// When true, clicking a row's More actions button opens the Arc floating dropdown menu (1:1 TKCode.Arc);
    /// when false (default), clicking it toggles the row's swipe tray open.
    /// </summary>
    public bool MoreButtonOpensMenu { get; set; }

    /// <summary>
    /// When true, removing actions defer invoking callbacks until the row's slide-away and collapse animation finishes.
    /// </summary>
    public bool DeferInvokeUntilCollapsed { get; set; }

    /// <summary>When true, hides the list frame completely when there are zero rows (matches TKCode.Arc <c>:empty</c>).</summary>
    public bool HideWhenEmpty { get; set; }

    /// <summary>Optional external <see cref="SwipeActionsGroup"/> to coordinate rows across multiple lists.</summary>
    public SwipeActionsGroup? Group { get; set; }

    /// <summary>Invoked when an action is invoked on any row, receiving <c>(rowId, action)</c>.</summary>
    public Action<string, SwipeAction>? OnActionInvoked { get; set; }

    /// <summary>Rich event callback invoked when an action runs on any row.</summary>
    public Action<SwipeActionInvokedEventArgs>? ActionInvoked { get; set; }

    /// <summary>Accessible list label (Arc: required, e.g. "Inbox").</summary>
    public string Label { get; set; } = "Swipe actions list";

    /// <summary>Additional Tailwind classes merged onto the list container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The active <see cref="SwipeActionsGroup"/> coordinator for this list.</summary>
    public SwipeActionsGroup ActiveGroup => Group ?? _ownGroup;

    /// <summary>The row currently open, or null.</summary>
    public SwipeActionsRow? OpenRow => ActiveGroup.OpenRow;

    /// <summary>Closes whichever row is currently open.</summary>
    public void CloseRows() => ActiveGroup.CloseRows();

    protected override void OnMount()
    {
        SyncGroupSubscription();
        SyncOpenRowAttribute();
        SyncAllLeavingStyle();
    }

    protected override void OnUnmount()
    {
        if (_subscribedGroup is not null)
        {
            _subscribedGroup.OpenRowChanged -= OnGroupOpenRowChanged;
            _subscribedGroup.LeavingChanged -= OnGroupLeavingChanged;
            _subscribedGroup = null;
        }
    }

    protected override Node Build()
    {
        SyncGroupSubscription();
        var group = ActiveGroup;
        var items = Items ?? Array.Empty<SwipeActionsItem>();
        bool hasInlineChildren = Children is { Count: > 0 };
        bool isEmpty = items.Count == 0 && !hasInlineChildren;

        NodeList rowNodes;
        if (hasInlineChildren && items.Count == 0)
        {
            rowNodes = Children!;
        }
        else
        {
            rowNodes = new NodeList(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                rowNodes.Add(new SwipeActionsRow
                {
                    Key = item.Id,
                    RowId = item.Id,
                    Label = item.Label,
                    Content = item.Content,
                    LeadingActions = item.LeadingActions ?? Array.Empty<SwipeAction>(),
                    TrailingActions = item.TrailingActions ?? Array.Empty<SwipeAction>(),
                    IsFullSwipeEnabled = item.IsFullSwipeEnabled,
                    SeparatorInset = item.SeparatorInset ?? SwipeActionsMath.DefaultSeparatorInset,
                });
            }
        }

        // Inner stack pulls down 1px so the last row's hairline separator tucks under the frame (SwipeActionsToken.ListInset)
        var innerStack = new Div
        {
            Class = "flex w-full flex-col mb-[-1px]",
            Children = rowNodes,
        };

        // Matches TKCode.Arc SwipeActionsTheme.axaml:
        // PART_Frame clips rows inside the rounded corners; PART_Outline draws the 1px border over the clipped rows
        // so revealed action fills never overwrite the rounded panel outline.
        var frame = new Div
        {
            Ref = _frameRef,
            Class = "w-full overflow-hidden rounded-panel bg-surface p-px transition-colors duration-200",
            Children = [innerStack],
        };
        frame.Attributes["data-slot"] = "arc-swipe-frame";

        var outline = new Div
        {
            Ref = _outlineRef,
            Class = "pointer-events-none absolute inset-0 z-30 rounded-panel border border-border transition-colors duration-200",
        };
        outline.Attributes["data-slot"] = "arc-swipe-outline";
        outline.Attributes["aria-hidden"] = "true";

        var list = new Div
        {
            Ref = _listRef,
            Role = Role.List,
            AriaLabel = Label,
            TabIndex = -1,
            Children = [frame, outline],
        };
        list.Attributes["data-open-row"] = group.OpenRowId ?? "";
        list.Attributes["data-empty"] = isEmpty ? "true" : "false";
        list.Attributes["data-all-leaving"] = group.AreAllRowsLeaving ? "true" : "false";

        var styled = ArcParts.Style(
            list,
            "arc-swipe-actions",
            ArcParts.Cn(
                "relative flex w-full flex-col rounded-panel outline-none",
                HideWhenEmpty && isEmpty ? "hidden" : null),
            Class,
            Rest);

        return Provide(new ListScope(this, group), styled);
    }

    private void SyncGroupSubscription()
    {
        var group = ActiveGroup;
        if (ReferenceEquals(_subscribedGroup, group))
        {
            return;
        }
        if (_subscribedGroup is not null)
        {
            _subscribedGroup.OpenRowChanged -= OnGroupOpenRowChanged;
            _subscribedGroup.LeavingChanged -= OnGroupLeavingChanged;
        }
        _subscribedGroup = group;
        _subscribedGroup.OpenRowChanged += OnGroupOpenRowChanged;
        _subscribedGroup.LeavingChanged += OnGroupLeavingChanged;
    }

    private void OnGroupOpenRowChanged(SwipeActionsRow? _) => SyncOpenRowAttribute();

    private void OnGroupLeavingChanged() => SyncAllLeavingStyle();

    private void SyncOpenRowAttribute()
    {
        if (_listRef.Current is { IsAttached: true } el)
        {
            el.SetAttributeOverride("data-open-row", ActiveGroup.OpenRowId ?? "");
        }
    }

    private void SyncAllLeavingStyle()
    {
        bool allLeaving = ActiveGroup.AreAllRowsLeaving;
        if (_listRef.Current is { IsAttached: true } el)
        {
            el.SetAttributeOverride("data-all-leaving", allLeaving ? "true" : "false");
        }
        if (_frameRef.Current is { IsAttached: true } frameEl)
        {
            frameEl.SetStyleOverride("background-color", allLeaving ? "transparent" : null);
        }
        if (_outlineRef.Current is { IsAttached: true } outlineEl)
        {
            outlineEl.SetStyleOverride("border-color", allLeaving ? "transparent" : null);
        }
    }
}
