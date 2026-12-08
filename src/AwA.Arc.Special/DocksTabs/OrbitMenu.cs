using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Semantic tone for an <see cref="OrbitMenuAction"/>.</summary>
public enum OrbitMenuActionTone
{
    Neutral,
    Danger,
}

/// <summary>One radial quick action inside <see cref="OrbitMenu"/>.</summary>
public sealed class OrbitMenuAction
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? DoneText { get; set; }
    public SvgDocument? Glyph { get; set; }
    public OrbitMenuActionTone Tone { get; set; } = OrbitMenuActionTone.Neutral;
}

/// <summary>
/// Radial quick-action menu arrayed on an arc around a center trigger: tap to open or press-drag-release
/// in an action's angular sector, with a gliding selection lens, magnetic pull, and confirmation pill.
/// </summary>
public sealed partial class OrbitMenu : Component
{
    private static readonly IReadOnlyList<OrbitMenuAction> s_defaultActions =
    [
        new OrbitMenuAction { Id = "favorite", Label = "Favorite", DoneText = "Favorited", Glyph = ArcIcons.Heart },
        new OrbitMenuAction { Id = "share", Label = "Share", DoneText = "Shared", Glyph = ArcIcons.Share2 },
        new OrbitMenuAction { Id = "copy", Label = "Copy link", DoneText = "Copied", Glyph = ArcIcons.Copy },
        new OrbitMenuAction { Id = "edit", Label = "Edit", DoneText = "Editing", Glyph = ArcIcons.PenLine },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly State<bool> _isOpen = new(false);
    private readonly State<int> _targetedIndex = new(-1);
    private readonly State<string?> _doneMessage = new((string?)null);

    private Point _pointerRel;

    private double _progVal;
    private double _progVel;
    private double _progTarget;
    private bool _dragging;
    private bool _openedOnDown;
    private long _dragPointerId = -1;
    private IDisposable? _animTimer;
    private IDisposable? _doneTimer;

    public IReadOnlyList<OrbitMenuAction>? Actions { get; set; }
    public float Radius { get; set; } = 82f;
    public double SpreadDegrees { get; set; } = 210.0;
    public double DirectionDegrees { get; set; } = -90.0;
    public string Label { get; set; } = "Orbit actions";
    public string CancelText { get; set; } = "Release to cancel";
    public Action<OrbitMenuAction, int>? OnActionInvoked { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _doneTimer?.Dispose();
        _doneTimer = null;
    }

    protected override Node Build()
    {
        var actions = Actions is { Count: > 0 } custom ? custom : s_defaultActions;
        bool open = _isOpen.Value;
        int targeted = _targetedIndex.Value;
        string? doneMsg = _doneMessage.Value;

        float radius = Math.Clamp(Radius, 56f, 128f);
        float stageSize = radius * 2f + 92f;
        var center = new Point(stageSize * 0.5f, stageSize * 0.5f + 10f);

        var angles = ComputeAngles(actions.Count, DirectionDegrees, SpreadDegrees);
        var positions = new Point[actions.Count];
        for (int i = 0; i < actions.Count; i++)
        {
            positions[i] = new Point(
                center.X + (float)Math.Cos(angles[i]) * radius,
                center.Y + (float)Math.Sin(angles[i]) * radius);
        }

        var canvas = new DrawingSurface(PaintOrbitBackdropSurface)
        {
            Ref = _canvasRef,
            Width = stageSize,
            Height = stageSize,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width: {stageSize:0.##}px; height: {stageSize:0.##}px;"),
        };

        var layerChildren = new NodeList(actions.Count + 3);
        layerChildren.Add(canvas);

        if (open)
        {
            for (int i = 0; i < actions.Count; i++)
            {
                int idx = i;
                var action = actions[i];
                bool isTargeted = targeted == i;
                bool isDanger = action.Tone == OrbitMenuActionTone.Danger;
                float btnSize = isTargeted ? 46f : 42f;

                var actionBtn = new UIButton
                {
                    Style = FormattableString.Invariant(
                        $"left: {positions[i].X - btnSize * 0.5f:0.##}px; top: {positions[i].Y - btnSize * 0.5f:0.##}px; width: {btnSize:0.##}px; height: {btnSize:0.##}px;"),
                    Class = ArcSpecialParts.Cn(
                        "absolute flex items-center justify-center rounded-pill border shadow-raised transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isTargeted
                            ? (isDanger ? "border-danger bg-danger text-accent-foreground" : "border-accent bg-accent text-accent-foreground")
                            : (isDanger ? "border-border bg-surface-raised text-danger hover:border-danger" : "border-border bg-surface-raised text-foreground hover:border-border-strong")),
                    OnPointerEnter = _ =>
                    {
                        _targetedIndex.Value = idx;
                        InvalidateCanvas();
                    },
                    OnPointerLeave = _ =>
                    {
                        if (!_dragging && _targetedIndex.Peek() == idx)
                        {
                            _targetedIndex.Value = -1;
                            InvalidateCanvas();
                        }
                    },
                    OnClick = _ => InvokeAction(action, idx),
                    Children = [ArcSpecialParts.Glyph(action.Glyph ?? ArcIcons.Sparkles, "size-4 pointer-events-none")],
                };
                actionBtn.Attributes["type"] = "button";
                actionBtn.Attributes["aria-label"] = action.Label;
                actionBtn.Attributes["data-slot"] = "arc-orbit-menu-action";
                layerChildren.Add(actionBtn);
            }
        }

        const float triggerSize = 50f;
        SvgDocument triggerIcon = !string.IsNullOrEmpty(doneMsg)
            ? ArcIcons.Check
            : open ? ArcIcons.X : ArcIcons.Ellipsis;

        var trigger = new UIButton
        {
            Style = FormattableString.Invariant(
                $"left: {center.X - triggerSize * 0.5f:0.##}px; top: {center.Y - triggerSize * 0.5f:0.##}px; width: {triggerSize:0.##}px; height: {triggerSize:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "absolute flex items-center justify-center rounded-pill border shadow-floating transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                !string.IsNullOrEmpty(doneMsg)
                    ? "border-success bg-success text-accent-foreground"
                    : open
                        ? "border-border-strong bg-foreground text-background"
                        : "border-border-strong bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnPointerDown = e => HandleTriggerDown(e, center, angles),
            OnClick = _ =>
            {
                if (_openedOnDown)
                {
                    _openedOnDown = false;
                    return;
                }
                if (!_dragging) ToggleOpen();
            },
            Children = [ArcSpecialParts.Glyph(triggerIcon, "size-5 pointer-events-none")],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-label"] = Label;
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-slot"] = "arc-orbit-menu-trigger";
        layerChildren.Add(trigger);

        string? pillText = !string.IsNullOrEmpty(doneMsg)
            ? doneMsg
            : open
                ? (targeted >= 0 && targeted < actions.Count ? actions[targeted].Label : CancelText)
                : null;

        if (!string.IsNullOrEmpty(pillText))
        {
            var pill = new Div
            {
                Style = FormattableString.Invariant($"left: {center.X:0.##}px; top: {stageSize - 26f:0.##}px; transform: translateX(-50%);"),
                Class = ArcSpecialParts.Cn(
                    "absolute rounded-pill border px-3 py-1 text-[11px] font-medium shadow-resting whitespace-nowrap pointer-events-none",
                    !string.IsNullOrEmpty(doneMsg)
                        ? "border-success/40 bg-success-subtle text-success"
                        : "border-border bg-surface-raised text-foreground"),
                Children = [new UIText(pillText)],
            };
            pill.Attributes["data-slot"] = "arc-orbit-menu-pill";
            layerChildren.Add(pill);
        }

        var stage = new Div
        {
            Ref = _stageRef,
            Style = FormattableString.Invariant($"width: {stageSize:0.##}px; height: {stageSize:0.##}px;"),
            Class = "relative select-none",
            OnPointerMove = e => HandleStageMove(e, center, angles),
            OnPointerUp = e => HandleStageUp(e, actions),
            OnPointerCancel = e => HandleStageUp(e, actions),
            OnKeyDown = HandleKeyDown,
            Children = layerChildren,
        };
        stage.Attributes["data-slot"] = "arc-orbit-menu-stage";

        var styled = ArcSpecialParts.Style(stage, "arc-orbit-menu", "relative inline-flex items-center justify-center", Class, Rest);
        styled.Attributes["data-state"] = open ? "open" : "closed";
        return styled;
    }

    private void ToggleOpen()
    {
        bool next = !_isOpen.Peek();
        _isOpen.Value = next;
        _targetedIndex.Value = -1;
        if (next) _doneMessage.Value = null;
        StartSpring(next ? 1.0 : 0.0);
    }

    private void HandleTriggerDown(PointerEvent e, Point center, double[] angles)
    {
        if (!_isOpen.Peek())
        {
            _dragging = true;
            _openedOnDown = true;
            _dragPointerId = e.PointerId;
            _isOpen.Value = true;
            _doneMessage.Value = null;
            StartSpring(1.0);
            UpdateDragTarget(e, center, angles);
        }
    }

    private void HandleStageMove(PointerEvent e, Point center, double[] angles)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        UpdateDragTarget(e, center, angles);
    }

    private void HandleStageUp(PointerEvent e, IReadOnlyList<OrbitMenuAction> actions)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        int idx = _targetedIndex.Peek();
        if (idx >= 0 && idx < actions.Count)
        {
            InvokeAction(actions[idx], idx);
        }
    }

    private void UpdateDragTarget(PointerEvent e, Point center, double[] angles)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float dx = (e.Position.X - rect.Left) - center.X;
        float dy = (e.Position.Y - rect.Top) - center.Y;
        _pointerRel = new Point(dx, dy);
        InvalidateCanvas();

        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist < 28.0)
        {
            if (_targetedIndex.Peek() != -1) _targetedIndex.Value = -1;
            return;
        }

        double ptrAngle = Math.Atan2(dy, dx);
        int best = -1;
        double bestDiff = double.MaxValue;
        for (int i = 0; i < angles.Length; i++)
        {
            double diff = Math.Abs(NormalizeAngle(ptrAngle - angles[i]));
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = i;
            }
        }
        int nextTarget = bestDiff < 0.72 ? best : -1;
        if (_targetedIndex.Peek() != nextTarget) _targetedIndex.Value = nextTarget;
    }

    private void InvokeAction(OrbitMenuAction action, int idx)
    {
        _isOpen.Value = false;
        _targetedIndex.Value = -1;
        _doneMessage.Value = action.DoneText ?? action.Label;
        StartSpring(0.0);
        OnActionInvoked?.Invoke(action, idx);

        _doneTimer?.Dispose();
        _doneTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1800), () =>
        {
            _doneMessage.Value = null;
        });
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _isOpen.Peek())
        {
            e.PreventDefault();
            ToggleOpen();
        }
    }

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartSpring(double target)
    {
        _progTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _progVal = target;
            _progVel = 0;
            InvalidateCanvas();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _progVal, ref _progVel, _progTarget, 1.0 / 60.0, ArcMotionPresets.Snappy);
            InvalidateCanvas();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintOrbitBackdropSurface(DrawingSurfacePaintContext ctx)
    {
        var actions = Actions is { Count: > 0 } custom ? custom : s_defaultActions;
        var tokens = ArcThemeManager.Tokens;
        double progress = Math.Clamp(_progVal, 0.0, 1.15);
        int targeted = _targetedIndex.Peek();
        float radius = Math.Clamp(Radius, 56f, 128f);
        float stageSize = radius * 2f + 92f;
        var center = new Point(stageSize * 0.5f, stageSize * 0.5f + 10f);
        var angles = ComputeAngles(actions.Count, DirectionDegrees, SpreadDegrees);
        var positions = new Point[actions.Count];
        for (int i = 0; i < actions.Count; i++)
        {
            double swirl = (1.0 - Math.Clamp(progress, 0.0, 1.0)) * 0.45;
            double a = angles[i] - swirl;
            float reach = (float)(radius * progress);
            float pullX = targeted == i && _dragging ? Math.Clamp(_pointerRel.X * 0.08f, -6f, 6f) : 0f;
            float pullY = targeted == i && _dragging ? Math.Clamp(_pointerRel.Y * 0.08f, -6f, 6f) : 0f;
            positions[i] = new Point(
                center.X + (float)Math.Cos(a) * reach + pullX,
                center.Y + (float)Math.Sin(a) * reach + pullY);
        }
        PaintOrbitBackdrop(ctx.DrawingContext, center, radius, progress, targeted, positions, actions, tokens);
    }

    private static double[] ComputeAngles(int count, double directionDeg, double spreadDeg)
    {
        var result = new double[count];
        if (count == 0) return result;
        double dirRad = directionDeg * Math.PI / 180.0;
        double spreadRad = Math.Clamp(spreadDeg, 30.0, 360.0) * Math.PI / 180.0;
        if (count == 1)
        {
            result[0] = dirRad;
            return result;
        }
        bool fullCircle = spreadDeg >= 355.0;
        double step = fullCircle ? (Math.PI * 2.0 / count) : (spreadRad / (count - 1));
        double start = fullCircle ? dirRad : dirRad - spreadRad * 0.5;
        for (int i = 0; i < count; i++)
        {
            result[i] = start + i * step;
        }
        return result;
    }

    private static double NormalizeAngle(double rad)
    {
        while (rad > Math.PI) rad -= Math.PI * 2.0;
        while (rad < -Math.PI) rad += Math.PI * 2.0;
        return rad;
    }

    private static void PaintOrbitBackdrop(
        DrawingContext dc,
        Point center,
        float radius,
        double progress,
        int targeted,
        Point[] positions,
        IReadOnlyList<OrbitMenuAction> actions,
        ArcDesignTokens tokens)
    {
        if (progress <= 0.02) return;
        float r = (float)(radius * Math.Clamp(progress, 0.0, 1.0));
        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, r, ArcSpecialParts.WithAlpha(tokens.BorderStrong, (float)(0.45 * progress)), new Stroke(1.2f));

        if (targeted >= 0 && targeted < positions.Length)
        {
            Point p = positions[targeted];
            Color accent = actions[targeted].Tone == OrbitMenuActionTone.Danger ? tokens.Danger : tokens.Accent;
            dc.DrawLine(center, p, ArcSpecialParts.WithAlpha(accent, 0.45f), new Stroke(2f, StrokeCap.Round));
            ArcSpecialParts.DrawCircle(dc, p.X, p.Y, 27f, ArcSpecialParts.WithAlpha(accent, 0.16f));
        }
    }
}
