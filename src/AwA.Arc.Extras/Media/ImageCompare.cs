using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Interactive split-view comparator for two visual panels with percentage clipping,
/// pointer-captured drag divider, handle grip, and keyboard arrow adjustments.
/// </summary>
public sealed partial class ImageCompare : Component
{
    private readonly State<double?> _position = new((double?)null);
    private readonly State<bool> _dragging = new(false);
    private readonly Ref<Element> _containerRef = new();
    private PointerDragSession<double> _drag;

    public Node? Before { get; set; }
    public Node? After { get; set; }
    public string BeforeLabel { get; set; } = "Before";
    public string AfterLabel { get; set; } = "After";
    public double InitialPosition { get; set; } = 0.5;
    public float Height { get; set; } = 240f;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _drag.End();
    }

    protected override Node Build()
    {
        double pos = Math.Clamp(_position.Value ?? InitialPosition, 0.0, 1.0);
        bool dragging = _dragging.Value;
        float height = MathF.Max(80f, Height);

        string leftPct = (pos * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        string rightInsetPct = ((1.0 - pos) * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";

        var afterLayer = new Div
        {
            Class = "absolute inset-0 overflow-hidden",
            Children = [After],
        };
        afterLayer.Attributes["data-slot"] = "arc-image-compare-after";

        var beforeLayer = new Div
        {
            Class = "absolute inset-0 overflow-hidden",
            Style = "clip-path: inset(0 " + rightInsetPct + " 0 0);",
            Children = [Before],
        };
        beforeLayer.Attributes["data-slot"] = "arc-image-compare-before";

        var divider = new Div
        {
            Class = "absolute top-0 bottom-0 w-0.5 bg-surface-raised shadow-raised pointer-events-none",
            Style = "left: " + leftPct + "; transform: translateX(-50%);",
            Children =
            [
                new Div
                {
                    Class = ArcParts.Cn(
                        "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 flex size-9 items-center justify-center rounded-pill border border-border bg-surface-raised text-foreground shadow-raised transition-transform",
                        dragging ? "scale-105" : null),
                    Children = [ArcParts.Glyph(ArcIcons.GripVertical, "size-4 pointer-events-none")],
                },
            ],
        };
        divider.Attributes["data-slot"] = "arc-image-compare-handle";

        var children = new NodeList(5);
        children.Add(afterLayer);
        children.Add(beforeLayer);

        if (!string.IsNullOrEmpty(BeforeLabel))
        {
            children.Add(new Div
            {
                Class = "absolute top-3 left-3 rounded-pill border border-border bg-surface-raised/85 px-2.5 py-0.5 text-xs font-medium text-foreground shadow-resting pointer-events-none",
                Children = [new UIText(BeforeLabel)],
            });
        }

        if (!string.IsNullOrEmpty(AfterLabel))
        {
            children.Add(new Div
            {
                Class = "absolute top-3 right-3 rounded-pill border border-border bg-surface-raised/85 px-2.5 py-0.5 text-xs font-medium text-foreground shadow-resting pointer-events-none",
                Children = [new UIText(AfterLabel)],
            });
        }

        children.Add(divider);

        var root = new Div
        {
            Ref = _containerRef,
            Role = Role.Slider,
            TabIndex = 0,
            Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0.##}px;", height),
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerEnd,
            OnPointerCancel = HandlePointerEnd,
            OnKeyDown = e => HandleKeyDown(e, pos),
            Children = children,
        };
        root.Attributes["aria-label"] = "Comparison slider";
        root.Attributes["aria-valuemin"] = "0";
        root.Attributes["aria-valuemax"] = "100";
        root.Attributes["aria-valuenow"] = Math.Round(pos * 100.0).ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            "arc-image-compare",
            "relative w-full overflow-hidden rounded-panel border border-border bg-surface-muted select-none cursor-ew-resize shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (_containerRef.Current is not { } el)
        {
            return;
        }

        double next = ComputePosition(e, el);
        _drag.Begin(el, e, next);
        _dragging.Value = true;
        _position.Value = next;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!_drag.IsActiveFor(e) || _containerRef.Current is not { } el)
        {
            return;
        }

        _position.Value = ComputePosition(e, el);
    }

    private void HandlePointerEnd(PointerEvent e)
    {
        if (_drag.EndIfMatches(e))
        {
            _dragging.Value = false;
        }
    }

    private void HandleKeyDown(KeyEvent e, double current)
    {
        double? next = e.Key switch
        {
            "ArrowLeft" => Math.Clamp(current - 0.05, 0.0, 1.0),
            "ArrowRight" => Math.Clamp(current + 0.05, 0.0, 1.0),
            "Home" => 0.0,
            "End" => 1.0,
            _ => null,
        };

        if (next.HasValue)
        {
            e.PreventDefault();
            _position.Value = next.Value;
        }
    }

    private static double ComputePosition(PointerEvent e, Element el)
    {
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0)
        {
            return 0.5;
        }

        return Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
    }
}
