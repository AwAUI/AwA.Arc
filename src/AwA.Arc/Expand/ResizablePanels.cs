using System;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Two panes separated by an interactive draggable Arc grip handle supporting pointer drag and keyboard resizing.</summary>
public sealed partial class ResizablePanels : Component
{
    private readonly ControllableState<double> _ratio = new();
    private readonly Ref<Element> _containerRef = new();
    private PointerDragSession<double> _drag;
    private bool _hasLastDown;
    private double _lastDownMs;
    private Point _lastDownPosition;

    public bool Vertical { get; set; }
    public double InitialRatio { get; set; } = 0.5;
    public double MinRatio { get; set; } = 0.15;
    public double MaxRatio { get; set; } = 0.85;
    public double? Ratio { get; set; }
    public Action<double>? RatioChanged { get; set; }
    public Node? First { get; set; }
    public Node? Second { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double ratio = Clamp(_ratio.Sync(Ratio, Clamp(InitialRatio), RatioChanged));
        bool horizontal = !Vertical;

        var firstPane = new Div
        {
            Class = "min-h-0 min-w-0 overflow-auto",
            Style = "flex: 0 0 " + FormatPercent(ratio) + "%; min-width: 0; min-height: 0; box-sizing: border-box;",
            Children = First is null ? [] : [First],
        };
        firstPane.Attributes["data-slot"] = "arc-resizable-pane";

        var gripIcon = ArcParts.Glyph(
            horizontal ? ArcIcons.GripVertical : ArcIcons.GripHorizontal,
            "size-3.5 shrink-0 text-muted group-hover/arc-grip:text-foreground transition-colors pointer-events-none");

        var hitArea = new Div
        {
            Class = horizontal
                ? "absolute inset-y-0 -left-1.5 -right-1.5 bg-transparent"
                : "absolute inset-x-0 -top-1.5 -bottom-1.5 bg-transparent",
            Style = horizontal ? "cursor: col-resize;" : "cursor: row-resize;",
        };
        hitArea.Attributes["aria-hidden"] = "true";

        var gripPill = new Div
        {
            Class = horizontal
                ? "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 z-10 flex h-8 w-4 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-raised shadow-resting transition-colors group-hover/arc-grip:border-border-strong group-focus-visible/arc-grip:border-accent group-focus-visible/arc-grip:ring-2 group-focus-visible/arc-grip:ring-focus-ring"
                : "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 z-10 flex h-4 w-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-raised shadow-resting transition-colors group-hover/arc-grip:border-border-strong group-focus-visible/arc-grip:border-accent group-focus-visible/arc-grip:ring-2 group-focus-visible/arc-grip:ring-focus-ring",
            Style = horizontal ? "cursor: col-resize;" : "cursor: row-resize;",
            Children = [gripIcon],
        };
        gripPill.Attributes["data-slot"] = "arc-resizable-grip";

        var handle = new Div
        {
            Role = Role.Separator,
            TabIndex = 0,
            Class = horizontal
                ? "group/arc-grip relative z-10 flex w-px shrink-0 items-center justify-center overflow-visible bg-border outline-none select-none transition-colors hover:bg-border-strong focus-visible:bg-accent"
                : "group/arc-grip relative z-10 flex h-px shrink-0 items-center justify-center overflow-visible bg-border outline-none select-none transition-colors hover:bg-border-strong focus-visible:bg-accent",
            Style = "touch-action: none; " + (horizontal ? "cursor: col-resize;" : "cursor: row-resize;"),
            Children = [hitArea, gripPill],
            OnPointerDown = e => HandlePointerDown(e),
            OnPointerMove = e => HandlePointerMove(e, horizontal),
            OnPointerUp = e => _drag.EndIfMatches(e),
            OnPointerCancel = _ => _drag.End(),
            OnKeyDown = e => HandleKeyDown(e, horizontal),
        };
        handle.AriaLabel = "Resize panels";
        handle.Attributes["data-slot"] = "arc-resizable-handle";
        handle.Attributes["aria-orientation"] = horizontal ? "vertical" : "horizontal";
        handle.Attributes["aria-valuemin"] = Math.Round(MinRatio * 100).ToString(CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuemax"] = Math.Round(MaxRatio * 100).ToString(CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuenow"] = Math.Round(ratio * 100).ToString(CultureInfo.InvariantCulture);

        var secondPane = new Div
        {
            Class = "min-h-0 min-w-0 flex-1 overflow-auto",
            Style = "flex: 1 1 0%; min-width: 0; min-height: 0; box-sizing: border-box;",
            Children = Second is null ? [] : [Second],
        };
        secondPane.Attributes["data-slot"] = "arc-resizable-pane";

        var container = ArcParts.Style(
            new Div
            {
                Ref = _containerRef,
                Children = [firstPane, handle, secondPane],
            },
            "arc-resizable-panels",
            horizontal
                ? "flex h-full w-full flex-row min-h-0 min-w-0 overflow-hidden rounded-panel border border-border bg-surface"
                : "flex h-full w-full flex-col min-h-0 min-w-0 overflow-hidden rounded-panel border border-border bg-surface",
            Class,
            Rest);
        container.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";
        return container;
    }

    protected override void OnUnmount() => _drag.End();

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.DefaultPrevented || e.Button != PointerButtons.Left || e.CurrentTarget is not { IsDisabled: false } handle)
            return;

        double now = e.Timestamp.TotalMilliseconds;
        bool doubleClick = _hasLastDown
            && now - _lastDownMs <= 400
            && Math.Abs(e.Position.X - _lastDownPosition.X) <= 4
            && Math.Abs(e.Position.Y - _lastDownPosition.Y) <= 4;
        _hasLastDown = true;
        _lastDownMs = now;
        _lastDownPosition = e.Position;

        e.PreventDefault();
        if (doubleClick)
        {
            _ratio.Set(Clamp(InitialRatio));
            return;
        }

        _drag.Begin(handle, e, _ratio.Value);
    }

    private void HandlePointerMove(PointerEvent e, bool horizontal)
    {
        if (!_drag.IsActiveFor(e) || _containerRef.Current is not { } container)
            return;

        var rect = container.BoundingRect;
        float extent = horizontal ? rect.Width : rect.Height;
        if (!(extent > 0f))
            return;

        var start = _drag.StartPosition;
        double delta = (horizontal ? e.Position.X - start.X : e.Position.Y - start.Y) / extent;
        _ratio.Set(Clamp(_drag.State + delta));
    }

    private void HandleKeyDown(KeyEvent e, bool horizontal)
    {
        if (e.DefaultPrevented || e.Modifiers is not (KeyModifiers.None or KeyModifiers.Shift))
            return;

        double step = (e.Modifiers & KeyModifiers.Shift) != 0 ? 0.1 : 0.02;
        double? next = e.Key switch
        {
            "ArrowLeft" when horizontal => _ratio.Value - step,
            "ArrowRight" when horizontal => _ratio.Value + step,
            "ArrowUp" when !horizontal => _ratio.Value - step,
            "ArrowDown" when !horizontal => _ratio.Value + step,
            "Home" => MinRatio,
            "End" => MaxRatio,
            _ => null,
        };
        if (next is not { } value)
            return;

        e.PreventDefault();
        _ratio.Set(Clamp(value));
    }

    private double Clamp(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return 0.5;
        double min = Math.Clamp(MinRatio, 0.05, 0.95);
        double max = Math.Clamp(MaxRatio, min, 0.95);
        return Math.Clamp(value, min, max);
    }

    private static string FormatPercent(double ratio)
        => (ratio * 100d).ToString("0.###", CultureInfo.InvariantCulture);
}
