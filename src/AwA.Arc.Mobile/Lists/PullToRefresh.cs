using System;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Gestures;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Lifecycle state of a <see cref="PullToRefresh"/> container.</summary>
public enum PullToRefreshState
{
    Idle,
    Pulling,
    Ready,
    Refreshing,
}

/// <summary>
/// Mobile pull-to-refresh container with vertical rubber-band pull physics, threshold haptic cue,
/// rotating pull arrow / loading spinner header, and programmatic <see cref="TriggerRefresh"/>.
/// </summary>
public sealed partial class PullToRefresh : Component
{
    private const double MaxStretch = 160;

    private readonly ControllableState<bool> _refreshing = new();
    private readonly State<double> _pullDistance = new(0);
    private long? _pointerId;
    private double _startY;
    private bool _thresholdReached;

    public bool? IsRefreshing { get; set; }
    public bool DefaultIsRefreshing { get; set; }
    public Action<bool>? IsRefreshingChanged { get; set; }
    public double PullThreshold { get; set; } = 64;
    public Action? OnRefresh { get; set; }
    public Func<Task>? OnRefreshAsync { get; set; }
    public string PullingText { get; set; } = "Pull to refresh";
    public string ReadyText { get; set; } = "Release to refresh";
    public string RefreshingText { get; set; } = "Refreshing…";
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current pull distance in pixels.</summary>
    public double PullDistance => _pullDistance.Value;

    /// <summary>Current refresh lifecycle state.</summary>
    public PullToRefreshState State
    {
        get
        {
            bool isRefreshing = IsRefreshing ?? _refreshing.Value;
            if (isRefreshing) return PullToRefreshState.Refreshing;
            double dist = _pullDistance.Peek();
            if (dist <= 0.5) return PullToRefreshState.Idle;
            double threshold = Math.Max(1, PullThreshold);
            return dist >= threshold ? PullToRefreshState.Ready : PullToRefreshState.Pulling;
        }
    }

    /// <summary>Programmatically initiates a refresh cycle.</summary>
    public void TriggerRefresh()
    {
        if (Disabled || (IsRefreshing ?? _refreshing.Value))
        {
            return;
        }
        _pullDistance.Value = 0;
        _thresholdReached = false;
        _refreshing.Set(true);
        Haptics.Trigger(HapticKind.Medium);
        OnRefresh?.Invoke();

        if (OnRefreshAsync is { } asyncHandler)
        {
            _ = RunAsyncRefresh(asyncHandler);
        }
    }

    private async Task RunAsyncRefresh(Func<Task> handler)
    {
        try
        {
            await handler().ConfigureAwait(false);
        }
        finally
        {
            if (IsMounted && IsRefreshing is null)
            {
                _refreshing.Set(false);
            }
        }
    }

    protected override Node Build()
    {
        bool refreshing = _refreshing.Sync(IsRefreshing, DefaultIsRefreshing, IsRefreshingChanged);
        double threshold = Math.Max(1, PullThreshold);
        double pull = refreshing ? threshold : _pullDistance.Value;
        PullToRefreshState state = refreshing
            ? PullToRefreshState.Refreshing
            : pull <= 0.5
                ? PullToRefreshState.Idle
                : pull >= threshold
                    ? PullToRefreshState.Ready
                    : PullToRefreshState.Pulling;

        double progress = Math.Clamp(pull / threshold, 0, 1);
        double arrowAngle = progress * 180.0;

        var indicatorChildren = new NodeList();
        if (refreshing)
        {
            indicatorChildren.Add(MobileParts.Glyph(ArcIcons.LoaderCircle, "size-4 shrink-0 text-accent animate-spin pointer-events-none"));
            indicatorChildren.Add(new UIText(RefreshingText) { Class = "text-xs font-medium text-secondary" });
        }
        else if (state != PullToRefreshState.Idle)
        {
            var arrowWrap = new Span
            {
                Class = "inline-flex items-center justify-center text-secondary",
                Style = string.Concat("transform: rotate(", arrowAngle.ToString("0.#", CultureInfo.InvariantCulture), "deg)"),
                Children = [MobileParts.Glyph(ArcIcons.ArrowDown, "size-4 shrink-0 pointer-events-none")],
            };
            indicatorChildren.Add(arrowWrap);
            indicatorChildren.Add(new UIText(state == PullToRefreshState.Ready ? ReadyText : PullingText)
            {
                Class = "text-xs font-medium text-secondary",
            });
        }

        double indicatorHeight = state == PullToRefreshState.Idle ? 0 : Math.Max(44, pull);
        var indicator = new Div
        {
            Class = MobileParts.Cn(
                "flex w-full items-center justify-center gap-2 overflow-hidden bg-surface-muted/40",
                state == PullToRefreshState.Idle ? "h-0 opacity-0" : "min-h-[44px] opacity-100"),
            Style = state == PullToRefreshState.Idle
                ? "height: 0px"
                : "height: " + indicatorHeight.ToString("0.##", CultureInfo.InvariantCulture) + "px",
            Children = indicatorChildren,
        };
        indicator.Attributes["data-slot"] = "arc-mobile-pull-to-refresh-indicator";
        indicator.Attributes["role"] = "status";
        indicator.Attributes["aria-live"] = "polite";

        var content = new Div
        {
            Class = "flex flex-1 flex-col",
            Children = Children ?? new NodeList(),
        };
        content.Attributes["data-slot"] = "arc-mobile-pull-to-refresh-content";

        var root = new Div
        {
            Children = [indicator, content],
            OnPointerDown = e =>
            {
                if (Disabled || refreshing) return;
                _pointerId = e.PointerId;
                _startY = e.Position.Y;
                _thresholdReached = false;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || Disabled || refreshing) return;
                double deltaY = e.Position.Y - _startY;
                if (deltaY <= 0)
                {
                    _pullDistance.Value = 0;
                    _thresholdReached = false;
                    return;
                }
                double stretched = RubberBand.Apply(deltaY, MaxStretch, 0.8);
                bool reached = stretched >= threshold;
                if (reached && !_thresholdReached)
                {
                    Haptics.Trigger(HapticKind.Medium);
                }
                _thresholdReached = reached;
                _pullDistance.Value = stretched;
            },
            OnPointerUp = e => EndPull(e, threshold, cancelled: false),
            OnPointerCancel = e => EndPull(e, threshold, cancelled: true),
        };

        root.Attributes["data-state"] = state switch
        {
            PullToRefreshState.Pulling => "pulling",
            PullToRefreshState.Ready => "ready",
            PullToRefreshState.Refreshing => "refreshing",
            _ => "idle",
        };
        root.Attributes["data-pull-distance"] = pull.ToString("0.##", CultureInfo.InvariantCulture);

        return MobileParts.Style(
            root,
            "arc-mobile-pull-to-refresh",
            "relative flex w-full flex-col overflow-hidden",
            Class,
            Rest);
    }

    private void EndPull(PointerEvent e, double threshold, bool cancelled)
    {
        if (_pointerId != e.PointerId)
        {
            return;
        }
        _pointerId = null;
        double pulled = _pullDistance.Peek();
        _pullDistance.Value = 0;
        _thresholdReached = false;

        if (!cancelled && !Disabled && pulled >= threshold)
        {
            TriggerRefresh();
        }
    }
}
