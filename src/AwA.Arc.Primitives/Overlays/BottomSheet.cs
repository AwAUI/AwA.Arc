using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// Bottom-docked Arc modal sheet with multi-detent snapping, upward <see cref="RubberBand"/> overscroll,
/// <see cref="MomentumProjector"/> flick physics, continuous scrim opacity, and keyboard-accessible grabber.
/// </summary>
public sealed partial class BottomSheet : Component
{
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public Node? Trigger { get; set; }

    /// <summary>Optional ascending viewport height fractions (e.g. <c>[0.45, 0.92]</c>). Omit for intrinsic content height.</summary>
    public double[]? Detents { get; set; }

    /// <summary>Controlled active detent index into <see cref="Detents"/>.</summary>
    public int? ActiveDetentIndex { get; set; }

    /// <summary>Initial detent index when uncontrolled (default 0).</summary>
    public int DefaultDetentIndex { get; set; }

    /// <summary>Raised when the active detent changes via drag or keyboard.</summary>
    public Action<int>? ActiveDetentIndexChanged { get; set; }

    /// <summary>Optional 32px circular close button aligned with the header.</summary>
    public bool ShowCloseButton { get; set; }

    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var rootChildren = new NodeList();
        if (Trigger is not null)
        {
            rootChildren.Add(new DialogPrimitive.Trigger
            {
                AsChild = Trigger is ElementNode or SlottableComponent,
                Children = [Trigger],
                Attributes = ArcParts.AttributesFor("arc-bottom-sheet-trigger", null, null, null),
            });
        }

        rootChildren.Add(new ArcBottomSheetPanel
        {
            Title = Title,
            Description = Description,
            Detents = Detents,
            ActiveDetentIndex = ActiveDetentIndex,
            DefaultDetentIndex = DefaultDetentIndex,
            ActiveDetentIndexChanged = ActiveDetentIndexChanged,
            ShowCloseButton = ShowCloseButton,
            Class = Class,
            Rest = Rest,
            Body = Children,
        });

        return new DialogPrimitive.Root
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            Modal = true,
            OnOpenChange = OpenChanged,
            Children = rootChildren,
        };
    }
}

[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
internal sealed partial class ArcBottomSheetPanel : Component
{
    private const double MaxUpwardRubberPx = 120.0;
    private const double FlickVelocityPxPerSec = 320.0;
    private static readonly TimeSpan ProjectionHorizon = TimeSpan.FromMilliseconds(200);

    private const string OverlayClass =
        "fixed inset-0 z-50 bg-scrim " +
        "data-[state=open]:animate-arc-backdrop-in data-[state=closed]:animate-arc-backdrop-out";

    private const string ContainerClass =
        "fixed inset-x-0 bottom-0 z-50 mx-auto flex w-full max-w-[576px] outline-none " +
        "data-[state=open]:animate-arc-drawer-in data-[state=closed]:animate-arc-drawer-out";

    private const string SheetClass =
        "relative flex w-full max-h-[92vh] flex-col " +
        "rounded-t-surface border-t border-x border-border bg-surface-raised px-6 pt-3 pb-6 text-foreground shadow-floating";

    private ControllableState<int> _detentIndex => field ??= new();
    private MotionValue _dragOffsetY => field ??= new(0);
    private State<bool> _dragging => field ??= new(false);
    private Ref<Element> _sheetRef => field ??= new();

    private Element? _cachedBackdrop;
    private long? _activePointerId;
    private double _dragStartY;
    private double _lastY;
    private TimeSpan _lastTime;
    private double _velocityY;
    private double _sheetHeightAtStart = 320.0;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public double[]? Detents { get; set; }
    public int? ActiveDetentIndex { get; set; }
    public int DefaultDetentIndex { get; set; }
    public Action<int>? ActiveDetentIndexChanged { get; set; }
    public bool ShowCloseButton { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }
    public NodeList? Body { get; set; }

    protected override void OnUnmount()
    {
        _activePointerId = null;
        _cachedBackdrop = null;
        _dragOffsetY.Dispose();
    }

    private Element? ResolveBackdrop()
    {
        if (_cachedBackdrop is { IsAttached: true })
        {
            return _cachedBackdrop;
        }
        // Backdrop is rendered as a sibling of Content inside the Portal container
        var contentEl = _sheetRef.Current?.Parent;
        var portalHost = contentEl?.Parent;
        if (portalHost is not null)
        {
            for (int i = 0; i < portalHost.Children.Count; i++)
            {
                var child = portalHost.Children[i];
                if (string.Equals(child.GetAttribute("data-slot"), "arc-bottom-sheet-backdrop", StringComparison.Ordinal))
                {
                    _cachedBackdrop = child;
                    return child;
                }
            }
        }
        return null;
    }

    private void ApplyDragOffsetOverride(double dragY)
    {
        if (_sheetRef.Current is { IsAttached: true } sheetEl)
        {
            sheetEl.SetStyleOverride(
                "transform",
                Math.Abs(dragY) > 0.05
                    ? FormattableString.Invariant($"translate3d(0, {dragY:0.##}px, 0)")
                    : null);
        }

        if (ResolveBackdrop() is { } backdrop)
        {
            double dismissScale = Math.Max(120.0, _sheetHeightAtStart);
            if (dragY > 0.5)
            {
                double scrimAlpha = Math.Clamp(1.0 - dragY / dismissScale, 0.0, 1.0);
                backdrop.SetStyleOverride("opacity", scrimAlpha.ToString("0.###", CultureInfo.InvariantCulture));
            }
            else
            {
                backdrop.SetStyleOverride("opacity", null);
            }
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        _dragOffsetY.OnUpdate ??= ApplyDragOffsetOverride;
        var context = Use<DialogPrimitive.Context>();
        var shared = context.Shared;
        bool open = context.Open;
        var detents = Detents;
        bool hasDetents = detents is { Length: > 0 };

        int maxDetent = hasDetents ? detents!.Length - 1 : 0;
        int defaultIdx = Math.Clamp(DefaultDetentIndex, 0, maxDetent);
        int detentIdx = Math.Clamp(
            _detentIndex.Sync(ActiveDetentIndex, defaultIdx, ActiveDetentIndexChanged),
            0,
            maxDetent);

        UseEffect(() =>
        {
            if (!open)
            {
                _activePointerId = null;
                if (_dragging.Peek()) _dragging.Value = false;
                _dragOffsetY.Jump(0);
            }
            return null;
        }, open);

        double dragY = _dragOffsetY.Peek();
        bool dragging = _dragging.Value;

        // Continuous scrim opacity: dims linearly as user drags sheet downward toward dismissal
        double dismissScale = Math.Max(120.0, _sheetHeightAtStart);
        double scrimAlpha = dragY > 0.5
            ? Math.Clamp(1.0 - dragY / dismissScale, 0.0, 1.0)
            : 1.0;

        var pill = new Div
        {
            Class = "w-9 h-[5px] rounded-full bg-border-strong transition-colors group-hover/grabber:bg-muted",
        };
        pill.Attributes["aria-hidden"] = "true";

        var handle = new UIButton
        {
            Class = "group/grabber mx-auto mb-3 flex w-14 h-5 cursor-grab items-center justify-center rounded-pill border-0 bg-transparent p-0 outline-none active:cursor-grabbing touch-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Children = [pill],
            OnPointerDown = e => BeginDrag(e),
            OnPointerMove = e => MoveDrag(e, hasDetents, detentIdx, maxDetent),
            OnPointerUp = e => EndDrag(e, shared, detents, detentIdx),
            OnPointerCancel = e => CancelDrag(e),
            OnKeyDown = e => HandleGrabberKeyDown(e, shared, detents, detentIdx),
        };
        handle.Attributes["type"] = "button";
        handle.Attributes["data-slot"] = "arc-bottom-sheet-handle";
        handle.Attributes["aria-label"] = hasDetents ? "Resize or dismiss sheet" : "Dismiss sheet";

        var panelChildren = new NodeList { handle };

        if (ShowCloseButton)
        {
            var closeBtn = new DialogPrimitive.Close
            {
                Attributes = ArcParts.AttributesFor(
                    "arc-bottom-sheet-close",
                    "absolute top-4 right-5 z-10 inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface-muted/65 text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    null,
                    new AttributeDictionary { ["type"] = "button", ["aria-label"] = "Close sheet" }),
                Children = [ArcParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
            };
            panelChildren.Add(closeBtn);
        }

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var headerChildren = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                headerChildren.Add(new DialogPrimitive.Title
                {
                    Attributes = ArcParts.AttributesFor("arc-bottom-sheet-title", "text-lg font-medium leading-snug tracking-tight text-foreground", null, null),
                    Children = [Title],
                });
            }

            if (!string.IsNullOrEmpty(Description))
            {
                headerChildren.Add(new DialogPrimitive.Description
                {
                    Attributes = ArcParts.AttributesFor("arc-bottom-sheet-description", "text-sm leading-relaxed text-secondary", null, null),
                    Children = [Description],
                });
            }

            var header = new Div
            {
                Class = ArcParts.Cn("mb-4 flex flex-col gap-1 text-left", ShowCloseButton ? "pr-10" : null),
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-bottom-sheet-header";
            panelChildren.Add(header);
        }

        if (Body is not null)
        {
            panelChildren.Add(new Div
            {
                Class = "flex flex-1 flex-col gap-3 overflow-y-auto",
                Children = Body,
            });
        }

        // Bottom 160px extension skirt prevents a visible gap underneath during upward rubber-band stretch
        var skirt = new Div
        {
            Class = "pointer-events-none absolute inset-x-0 -bottom-[160px] h-[160px] bg-surface-raised border-x border-border",
        };
        skirt.Attributes["aria-hidden"] = "true";
        panelChildren.Add(skirt);

        var attrs = ArcParts.AttributesFor("arc-drawer-content", ContainerClass, null, Rest);
        attrs["data-side"] = "bottom";
        attrs["data-arc-bottom-sheet"] = "true";

        var overlayAttrs = ArcParts.AttributesFor("arc-bottom-sheet-backdrop", OverlayClass, null, null);
        if (scrimAlpha < 0.999)
        {
            overlayAttrs["style"] = FormattableString.Invariant($"opacity: {scrimAlpha:0.###};");
        }

        var overlay = new DialogPrimitive.Overlay { Attributes = overlayAttrs };

        string? heightStyle = hasDetents
            ? FormattableString.Invariant($"height: {(Math.Clamp(detents![detentIdx], 0.15, 0.95) * 100.0):0.##}vh; ")
            : null;
        string transformStyle = Math.Abs(dragY) > 0.05
            ? FormattableString.Invariant($"transform: translateY({dragY:0.##}px);")
            : "transform: translateY(0px);";

        var sheet = new Div
        {
            Ref = _sheetRef,
            Class = ArcParts.Cn(
                SheetClass,
                dragging
                    ? null
                    : "transition-[height,transform] duration-[604ms] ease-[var(--ease-arc-settle)]",
                Class),
            Style = heightStyle + transformStyle,
            Children = panelChildren,
        };
        sheet.Attributes["data-slot"] = "arc-bottom-sheet";
        sheet.Attributes["data-detent"] = detentIdx.ToString(CultureInfo.InvariantCulture);
        if (dragging) sheet.Attributes["data-dragging"] = "true";

        var content = new DialogPrimitive.Content
        {
            Attributes = attrs,
            Children = [sheet],
        };

        return new DialogPrimitive.Portal
        {
            Children = [overlay, content],
        };
    }

    private void BeginDrag(PointerEvent e)
    {
        if (e.DefaultPrevented) return;
        if (e.Button != PointerButtons.Left && (e.PointerType == PointerType.Mouse || e.Button != PointerButtons.None))
        {
            return;
        }
        if (e.CurrentTarget is not { } host) return;

        host.SetPointerCapture(e.PointerId);
        _activePointerId = e.PointerId;
        _dragStartY = e.Position.Y;
        _lastY = e.Position.Y;
        _lastTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _velocityY = 0;

        if (_sheetRef.Current is { IsAttached: true } sheetEl)
        {
            var rect = sheetEl.BoundingRect;
            if (!rect.IsFinite || rect.Height <= 40f) rect = sheetEl.GetBoundingClientRect();
            if (rect.IsFinite && rect.Height > 40f)
            {
                _sheetHeightAtStart = rect.Height;
            }
        }

        _dragOffsetY.Stop();
        _dragging.Value = true;
    }

    private void MoveDrag(PointerEvent e, bool hasDetents, int detentIdx, int maxDetent)
    {
        if (_activePointerId != e.PointerId) return;

        var now = Root?.Clock?.Now ?? TimeSpan.Zero;
        double dt = (now - _lastTime).TotalSeconds;
        if (dt <= 0.001) dt = 0.016;
        double instantV = (e.Position.Y - _lastY) / dt;
        _velocityY = _velocityY * 0.4 + instantV * 0.6;
        _lastY = e.Position.Y;
        _lastTime = now;

        double rawDeltaY = e.Position.Y - _dragStartY;
        if (rawDeltaY < 0)
        {
            // At highest detent (or single-detent): rubber-band upward overscroll up to 120px
            bool atTop = !hasDetents || detentIdx >= maxDetent;
            double offset = atTop
                ? -RubberBand.Apply(-rawDeltaY, MaxUpwardRubberPx)
                : rawDeltaY;
            _dragOffsetY.Jump(offset);
        }
        else
        {
            _dragOffsetY.Jump(rawDeltaY);
        }
    }

    private void EndDrag(PointerEvent e, OpenableShared shared, double[]? detents, int detentIdx)
    {
        if (_activePointerId != e.PointerId) return;
        ReleaseCapture(e);

        double offset = _dragOffsetY.Peek();
        double vel = _velocityY;
        double projected = offset + MomentumProjector.Project(vel, ProjectionHorizon);

        if (detents is { Length: > 1 })
        {
            double rawVh = Root?.ViewportSize.Height ?? 0;
            double viewportH = Math.Max(400.0, rawVh > 0 ? rawVh : 720.0);
            double currentH = Math.Clamp(detents[detentIdx], 0.15, 0.95) * viewportH;
            double draggedH = currentH - offset;
            double projectedH = currentH - projected;

            // Dismiss if pulled well below the lowest detent
            double lowestH = Math.Clamp(detents[0], 0.15, 0.95) * viewportH;
            if ((detentIdx == 0 && vel > FlickVelocityPxPerSec && offset > 24.0) ||
                projectedH < lowestH * 0.55)
            {
                _dragOffsetY.Jump(0);
                shared.SetOpen(false);
                return;
            }

            Span<double> detentHeights = detents.Length <= 8
                ? stackalloc double[detents.Length]
                : new double[detents.Length];
            for (int i = 0; i < detents.Length; i++)
            {
                detentHeights[i] = Math.Clamp(detents[i], 0.15, 0.95) * viewportH;
            }

            var options = SnapProjection.Linear(ProjectionHorizon, fromIndex: detentIdx, flickVelocity: FlickVelocityPxPerSec);
            int targetIdx = MomentumProjector.SelectSnapPoint(detentHeights, draggedH, -vel, options);
            if (targetIdx >= 0 && targetIdx != detentIdx)
            {
                _detentIndex.Set(targetIdx);
            }
            _dragOffsetY.AnimateTo(Root?.Clock, 0, ArcSpring.Smooth, initialVelocity: vel);
            return;
        }

        // Single-detent: dismiss if dragged past 32% or flicked down fast
        if (projected > _sheetHeightAtStart * 0.32 || (vel > FlickVelocityPxPerSec && offset > 24.0))
        {
            _dragOffsetY.Jump(0);
            shared.SetOpen(false);
            return;
        }

        _dragOffsetY.AnimateTo(Root?.Clock, 0, ArcSpring.Smooth, initialVelocity: vel);
    }

    private void CancelDrag(PointerEvent e)
    {
        if (_activePointerId != e.PointerId) return;
        ReleaseCapture(e);
        _dragOffsetY.AnimateTo(Root?.Clock, 0, ArcSpring.Smooth);
    }

    private void ReleaseCapture(PointerEvent e)
    {
        _activePointerId = null;
        if (e.CurrentTarget is { } host && host.HasPointerCapture(e.PointerId))
        {
            host.ReleasePointerCapture(e.PointerId);
        }
        if (_dragging.Peek()) _dragging.Value = false;
    }

    private void HandleGrabberKeyDown(KeyEvent e, OpenableShared shared, double[]? detents, int detentIdx)
    {
        bool hasMulti = detents is { Length: > 1 };
        int maxIdx = hasMulti ? detents!.Length - 1 : 0;

        switch (e.Key)
        {
            case "ArrowUp":
                if (hasMulti && detentIdx < maxIdx)
                {
                    e.PreventDefault();
                    _detentIndex.Set(detentIdx + 1);
                }
                break;
            case "ArrowDown":
                e.PreventDefault();
                if (hasMulti && detentIdx > 0)
                {
                    _detentIndex.Set(detentIdx - 1);
                }
                else
                {
                    shared.SetOpen(false);
                }
                break;
            case "Home":
                if (hasMulti)
                {
                    e.PreventDefault();
                    _detentIndex.Set(0);
                }
                break;
            case "End":
                if (hasMulti)
                {
                    e.PreventDefault();
                    _detentIndex.Set(maxIdx);
                }
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                if (hasMulti)
                {
                    _detentIndex.Set((detentIdx + 1) % detents!.Length);
                }
                else
                {
                    shared.SetOpen(false);
                }
                break;
        }
    }
}
