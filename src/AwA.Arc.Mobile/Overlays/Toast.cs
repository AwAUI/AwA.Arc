using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Semantic tone of a mobile <see cref="Toast"/>.</summary>
public enum ToastTone
{
    Default,
    Success,
    Warning,
    Danger,
}

/// <summary>
/// Transient bottom mobile toast pill with semantic tone, optional action button,
/// horizontal swipe-to-dismiss, and accessible polite live region.
/// </summary>
public sealed partial class Toast : Component
{
    private const double DragSlop = 8;

    private readonly ControllableState<bool> _open = new();
    private readonly Ref<Element> _pillRef = new();
    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _liveDragX;
    private bool _pointerCaptured;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Message { get; set; }
    public ToastTone Tone { get; set; } = ToastTone.Default;
    public SvgDocument? Icon { get; set; }
    public string? ActionLabel { get; set; }
    public Action? OnAction { get; set; }
    public Action? OnDismiss { get; set; }
    public bool Dismissible { get; set; } = true;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        if (!isOpen)
        {
            return new Fragment();
        }

        SvgDocument? resolvedIcon = Icon ?? Tone switch
        {
            ToastTone.Success => ArcIcons.CircleCheck,
            ToastTone.Warning => ArcIcons.TriangleAlert,
            ToastTone.Danger => ArcIcons.CircleAlert,
            _ => null,
        };

        string iconColor = Tone switch
        {
            ToastTone.Success => "text-success",
            ToastTone.Warning => "text-warning",
            ToastTone.Danger => "text-danger",
            _ => "text-accent",
        };

        var rowChildren = new NodeList();
        if (resolvedIcon is not null)
        {
            rowChildren.Add(MobileParts.Glyph(resolvedIcon, MobileParts.Cn("size-4 shrink-0 pointer-events-none", iconColor)));
        }
        if (!string.IsNullOrEmpty(Message))
        {
            rowChildren.Add(new UIText(Message)
            {
                Class = "flex-1 text-sm font-medium text-foreground leading-snug",
            });
        }
        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var actionBtn = new UIButton
            {
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-pill border-0 bg-transparent px-2 text-sm font-semibold text-accent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [new UIText(ActionLabel)],
                OnClick = _ =>
                {
                    Haptics.Trigger(HapticKind.Light);
                    OnAction?.Invoke();
                    Dismiss();
                },
            };
            actionBtn.Attributes["type"] = "button";
            actionBtn.Attributes["data-slot"] = "arc-mobile-toast-action";
            MobileParts.TouchTarget(actionBtn);
            rowChildren.Add(actionBtn);
        }

        var pill = new Div
        {
            Ref = _pillRef,
            Class = "arc-mobile-sheet mx-auto flex min-h-[48px] w-full max-w-[440px] items-center gap-2.5 rounded-pill border border-border bg-surface-raised px-4 py-1.5 text-foreground shadow-floating touch-none",
            Children = rowChildren,
            OnPointerDown = e =>
            {
                if (!Dismissible) return;
                _pointerId = e.PointerId;
                _startX = e.Position.X;
                _startY = e.Position.Y;
                _liveDragX = 0;
                _pointerCaptured = false;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || !Dismissible) return;
                double dx = e.Position.X - _startX;
                if (!_pointerCaptured)
                {
                    double dy = e.Position.Y - _startY;
                    if (Math.Abs(dx) <= DragSlop || Math.Abs(dy) > Math.Abs(dx)) return;
                    _pointerCaptured = true;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
                _liveDragX = dx;
                if (_pillRef.Current is { IsAttached: true } pillEl)
                {
                    double opacity = Math.Clamp(1.0 - Math.Abs(dx) / 180.0, 0.25, 1.0);
                    pillEl.SetStyleOverrides(
                    [
                        new("transform", FormattableString.Invariant($"translateX({dx:0.##}px)")),
                        new("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture)),
                    ]);
                }
            },
            OnPointerUp = e => FinishSwipe(e, cancelled: false),
            OnPointerCancel = e => FinishSwipe(e, cancelled: true),
        };
        pill.Attributes["data-slot"] = "arc-mobile-toast-pill";
        pill.Attributes["role"] = "status";
        pill.Attributes["aria-live"] = "polite";

        var root = new Div { Children = [pill] };
        root.Attributes["data-state"] = "open";
        root.Attributes["data-tone"] = Tone switch
        {
            ToastTone.Success => "success",
            ToastTone.Warning => "warning",
            ToastTone.Danger => "danger",
            _ => "default",
        };

        return MobileParts.Style(
            root,
            "arc-mobile-toast",
            "fixed inset-x-0 bottom-0 z-50 p-4 pointer-events-auto",
            Class,
            Rest);
    }

    private void FinishSwipe(PointerEvent e, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        double offset = _liveDragX;
        _liveDragX = 0;
        _pillRef.Current?.SetStyleOverride("transform", null);
        _pillRef.Current?.SetStyleOverride("opacity", null);
        if (!cancelled && Dismissible && Math.Abs(offset) >= 64)
        {
            Dismiss();
        }
    }

    private void Dismiss()
    {
        _open.Set(false);
        OnDismiss?.Invoke();
    }
}
