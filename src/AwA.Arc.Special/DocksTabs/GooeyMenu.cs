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

/// <summary>Direction in which <see cref="GooeyMenu"/> action bubbles bud from the trigger.</summary>
public enum GooeyMenuDirection
{
    Up,
    Down,
    Left,
    Right,
}

/// <summary>Side where vertical <see cref="GooeyMenu"/> places its label pills.</summary>
public enum GooeyMenuLabelSide
{
    Start,
    End,
}

/// <summary>One budding action bubble inside <see cref="GooeyMenu"/>.</summary>
public sealed class GooeyMenuItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public bool IsDanger { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Liquid metaball action menu: action bubbles bud organically out of a circular trigger connected by
/// tangent-continuous cubic-Bezier liquid necks that pinch and snap off as the bubbles reach their spring rest positions.
/// </summary>
public sealed partial class GooeyMenu : Component
{
    private static readonly IReadOnlyList<GooeyMenuItem> s_defaultItems =
    [
        new GooeyMenuItem { Id = "note", Label = "New note", Glyph = ArcIcons.PenLine, Shortcut = "N" },
        new GooeyMenuItem { Id = "photo", Label = "Upload photo", Glyph = ArcIcons.Camera, Shortcut = "U" },
        new GooeyMenuItem { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
        new GooeyMenuItem { Id = "delete", Label = "Delete", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
    ];

    private readonly State<bool> _isOpen = new(false);
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<string?> _lastInvoked = new((string?)null);
    private readonly Ref<Element> _liquidRef = new();

    private double _progVal;
    private double _progVel;
    private double _progTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<GooeyMenuItem>? Items { get; set; }
    public GooeyMenuDirection Direction { get; set; } = GooeyMenuDirection.Right;
    public GooeyMenuLabelSide LabelSide { get; set; } = GooeyMenuLabelSide.End;
    public string Label { get; set; } = "Quick actions";
    public float TriggerSize { get; set; } = 52f;
    public float Gap { get; set; } = 14f;
    public bool CloseOnInvoke { get; set; } = true;
    public Action<GooeyMenuItem, int>? OnItemInvoked { get; set; }
    public Action<bool>? OnOpenChange { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        bool open = _isOpen.Value;
        int hovered = _hoveredIndex.Value;
        string? lastInvoked = _lastInvoked.Value;

        var (tSize, bSize, _, step, horizontal, stageW, stageH, triggerCenter) = ComputeStageMetrics(items.Count);

        var liquidCanvas = new DrawingSurface(PaintLiquidSurface)
        {
            Ref = _liquidRef,
            Width = stageW,
            Height = stageH,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
        };
        liquidCanvas.Attributes["data-slot"] = "arc-gooey-menu-surface";

        var layerChildren = new NodeList(items.Count + 4);
        layerChildren.Add(liquidCanvas);

        if (open)
        {
            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var item = items[i];
                float dist = (i + 1) * step;
                Point center = Direction switch
                {
                    GooeyMenuDirection.Right => new Point(triggerCenter.X + dist, triggerCenter.Y),
                    GooeyMenuDirection.Left => new Point(triggerCenter.X - dist, triggerCenter.Y),
                    GooeyMenuDirection.Down => new Point(triggerCenter.X, triggerCenter.Y + dist),
                    _ => new Point(triggerCenter.X, triggerCenter.Y - dist),
                };
                float r = (bSize * 0.5f) * (hovered == i ? 1.1f : 1f);

                string posStyle = FormattableString.Invariant(
                    $"left: {center.X - r:0.##}px; top: {center.Y - r:0.##}px; width: {r * 2f:0.##}px; height: {r * 2f:0.##}px;");

                var bubbleBtn = new UIButton
                {
                    Style = posStyle,
                    Disabled = !item.IsEnabled,
                    Class = ArcSpecialParts.Cn(
                        "absolute flex items-center justify-center rounded-pill text-background cursor-pointer outline-none transition-transform focus-visible:ring-2 focus-visible:ring-focus-ring",
                        !item.IsEnabled ? "opacity-45 cursor-not-allowed" : null),
                    OnPointerEnter = _ =>
                    {
                        _hoveredIndex.Value = idx;
                        InvalidateLiquid();
                    },
                    OnPointerLeave = _ =>
                    {
                        if (_hoveredIndex.Peek() == idx)
                        {
                            _hoveredIndex.Value = -1;
                            InvalidateLiquid();
                        }
                    },
                    OnClick = _ => InvokeItem(item, idx),
                    Children = [ArcSpecialParts.Glyph(item.Glyph ?? ArcIcons.Sparkles, "size-4 pointer-events-none")],
                };
                bubbleBtn.Attributes["type"] = "button";
                bubbleBtn.Attributes["aria-label"] = item.Label;
                bubbleBtn.Attributes["data-slot"] = "arc-gooey-menu-item";
                layerChildren.Add(bubbleBtn);

                if (hovered == i || !horizontal)
                {
                    float lx = horizontal
                        ? Math.Clamp(center.X - 48f, 4f, stageW - 104f)
                        : (LabelSide == GooeyMenuLabelSide.Start ? center.X - r - 118f : center.X + r + 10f);
                    float ly = horizontal ? MathF.Max(2f, center.Y - r - 28f) : center.Y - 12f;

                    var labelChildren = new NodeList(2);
                    labelChildren.Add(new UIText(item.Label) { Class = "text-[11px] font-medium text-foreground whitespace-nowrap" });
                    if (!string.IsNullOrEmpty(item.Shortcut))
                    {
                        labelChildren.Add(new UIText(item.Shortcut) { Class = "text-[10px] text-muted font-mono" });
                    }

                    var pill = new Div
                    {
                        Style = FormattableString.Invariant($"left: {lx:0.##}px; top: {ly:0.##}px;"),
                        Class = "absolute inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-0.5 shadow-resting pointer-events-none",
                        Children = labelChildren,
                    };
                    pill.Attributes["data-slot"] = "arc-gooey-menu-label";
                    layerChildren.Add(pill);
                }
            }
        }

        string triggerStyle = FormattableString.Invariant(
            $"left: {triggerCenter.X - tSize * 0.5f:0.##}px; top: {triggerCenter.Y - tSize * 0.5f:0.##}px; width: {tSize:0.##}px; height: {tSize:0.##}px;");
        var triggerBtn = new UIButton
        {
            Style = triggerStyle,
            Class = "absolute flex items-center justify-center rounded-pill text-background cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ToggleOpen(),
            Children = [ArcSpecialParts.Glyph(open ? ArcIcons.X : ArcIcons.Plus, "size-5 pointer-events-none")],
        };
        triggerBtn.Attributes["type"] = "button";
        triggerBtn.Attributes["aria-label"] = Label;
        triggerBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        triggerBtn.Attributes["data-slot"] = "arc-gooey-menu-trigger";
        layerChildren.Add(triggerBtn);

        var stage = new Div
        {
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = "relative select-none",
            OnKeyDown = e => HandleKeyDown(e, items),
            Children = layerChildren,
        };

        var wrapperChildren = new NodeList(2);
        wrapperChildren.Add(stage);
        if (!string.IsNullOrEmpty(lastInvoked))
        {
            wrapperChildren.Add(new UIText("Ran: " + lastInvoked)
            {
                Class = "text-xs text-muted px-2",
            });
        }

        var root = ArcSpecialParts.Style(
            new Div { Class = "inline-flex flex-col gap-1", Children = wrapperChildren },
            "arc-gooey-menu",
            "relative inline-flex",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        return root;
    }

    private void ToggleOpen()
    {
        bool next = !_isOpen.Peek();
        _isOpen.Value = next;
        if (!next) _hoveredIndex.Value = -1;
        StartSpring(next ? 1.0 : 0.0);
        OnOpenChange?.Invoke(next);
    }

    private void InvokeItem(GooeyMenuItem item, int index)
    {
        if (!item.IsEnabled) return;
        _lastInvoked.Value = item.Label;
        OnItemInvoked?.Invoke(item, index);
        if (CloseOnInvoke)
        {
            _isOpen.Value = false;
            _hoveredIndex.Value = -1;
            StartSpring(0.0);
            OnOpenChange?.Invoke(false);
        }
    }

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<GooeyMenuItem> items)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _isOpen.Peek())
        {
            e.PreventDefault();
            ToggleOpen();
            return;
        }
        if (_isOpen.Peek() && e.Key.Length == 1)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].IsEnabled && !string.IsNullOrEmpty(items[i].Shortcut)
                    && string.Equals(items[i].Shortcut, e.Key, StringComparison.OrdinalIgnoreCase))
                {
                    e.PreventDefault();
                    InvokeItem(items[i], i);
                    return;
                }
            }
        }
    }

    private void InvalidateLiquid() => (_liquidRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private (float TSize, float BSize, float GapVal, float Step, bool Horizontal, float StageW, float StageH, Point TriggerCenter) ComputeStageMetrics(int count)
    {
        float tSize = Math.Clamp(TriggerSize, 40f, 72f);
        float bSize = tSize * 0.82f;
        float gap = Math.Clamp(Gap, 8f, 28f);
        float step = (tSize + bSize) * 0.5f + gap;
        float span = tSize + count * (bSize + gap) + 28f;
        bool horizontal = Direction is GooeyMenuDirection.Left or GooeyMenuDirection.Right;
        float stageW = horizontal ? span : MathF.Max(tSize + 150f, 210f);
        float stageH = horizontal ? tSize + 52f : span;

        Point triggerCenter = Direction switch
        {
            GooeyMenuDirection.Right => new Point(16f + tSize * 0.5f, stageH * 0.5f + 10f),
            GooeyMenuDirection.Left => new Point(stageW - 16f - tSize * 0.5f, stageH * 0.5f + 10f),
            GooeyMenuDirection.Down => new Point(LabelSide == GooeyMenuLabelSide.Start ? stageW - 16f - tSize * 0.5f : 16f + tSize * 0.5f, 16f + tSize * 0.5f),
            _ => new Point(LabelSide == GooeyMenuLabelSide.Start ? stageW - 16f - tSize * 0.5f : 16f + tSize * 0.5f, stageH - 16f - tSize * 0.5f),
        };
        return (tSize, bSize, gap, step, horizontal, stageW, stageH, triggerCenter);
    }

    private void StartSpring(double target)
    {
        _progTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _progVal = target;
            _progVel = 0;
            InvalidateLiquid();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _progVal, ref _progVel, _progTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            InvalidateLiquid();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintLiquidSurface(DrawingSurfacePaintContext ctx)
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        var tokens = ArcThemeManager.Tokens;
        bool open = _isOpen.Peek();
        int hovered = _hoveredIndex.Peek();
        double progress = Math.Clamp(_progVal, 0.0, 1.15);

        var (tSize, bSize, gap, step, _, _, _, triggerCenter) = ComputeStageMetrics(items.Count);
        var centers = new Point[items.Count];
        var radii = new float[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            double stagger = Math.Clamp((progress - i * 0.06) / (1.0 - i * 0.04), 0.0, 1.18);
            float dist = (float)((i + 1) * step * stagger);
            centers[i] = Direction switch
            {
                GooeyMenuDirection.Right => new Point(triggerCenter.X + dist, triggerCenter.Y),
                GooeyMenuDirection.Left => new Point(triggerCenter.X - dist, triggerCenter.Y),
                GooeyMenuDirection.Down => new Point(triggerCenter.X, triggerCenter.Y + dist),
                _ => new Point(triggerCenter.X, triggerCenter.Y - dist),
            };
            float swell = hovered == i && open ? 1.1f : 1f;
            radii[i] = (bSize * 0.5f) * (float)Math.Clamp(stagger * 1.15, 0.25, 1.0) * swell;
        }

        PaintLiquid(ctx.DrawingContext, triggerCenter, tSize * 0.5f, centers, radii, items, tokens.Foreground, tokens.Danger, gap, progress);
    }

    private static void PaintLiquid(
        DrawingContext dc,
        Point triggerCenter,
        float triggerRadius,
        Point[] centers,
        float[] radii,
        IReadOnlyList<GooeyMenuItem> items,
        Color liquidFill,
        Color dangerFill,
        float gap,
        double progress)
    {
        if (progress > 0.01)
        {
            float reach = MathF.Max(gap * 1.15f, 14f);
            for (int i = 0; i < centers.Length; i++)
            {
                Point prevC = i == 0 ? triggerCenter : centers[i - 1];
                float prevR = i == 0 ? triggerRadius : radii[i - 1];
                Color neckColor = items[i].IsDanger && progress > 0.75
                    ? ArcSpecialParts.LerpColor(liquidFill, dangerFill, (float)Math.Clamp((progress - 0.7) * 3.0, 0, 1))
                    : liquidFill;
                DrawMetaballBridge(dc, prevC, prevR, centers[i], radii[i], reach, neckColor);
            }
            for (int i = 0; i < centers.Length; i++)
            {
                Color fill = items[i].IsDanger && progress > 0.65
                    ? ArcSpecialParts.LerpColor(liquidFill, dangerFill, (float)Math.Clamp((progress - 0.65) * 3.0, 0, 1))
                    : liquidFill;
                ArcSpecialParts.DrawCircle(dc, centers[i].X, centers[i].Y, radii[i], fill);
            }
        }
        ArcSpecialParts.DrawCircle(dc, triggerCenter.X, triggerCenter.Y, triggerRadius, liquidFill);
    }

    private static void DrawMetaballBridge(DrawingContext dc, Point c1, float r1, Point c2, float r2, float maxGap, Color fill)
    {
        if (r1 <= 1f || r2 <= 1f) return;
        float dx = c2.X - c1.X;
        float dy = c2.Y - c1.Y;
        double d = Math.Sqrt(dx * dx + dy * dy);
        double sumR = r1 + r2;
        if (d <= Math.Abs(r1 - r2) + 0.5 || d >= sumR + maxGap) return;

        double baseAngle = Math.Atan2(dy, dx);
        double u1 = d < sumR ? Math.Acos(Math.Clamp((r1 * r1 + d * d - r2 * r2) / (2.0 * r1 * d), -1.0, 1.0)) : 0.0;
        double u2 = d < sumR ? Math.Acos(Math.Clamp((r2 * r2 + d * d - r1 * r1) / (2.0 * r2 * d), -1.0, 1.0)) : 0.0;
        double extAngle = Math.Acos(Math.Clamp((r1 - r2) / d, -1.0, 1.0));
        double sep = d <= sumR ? 0.0 : Math.Clamp((d - sumR) / maxGap, 0.0, 1.0);
        double spread = 0.52 * (1.0 - 0.78 * Math.Pow(sep, 1.35));

        double a1 = u1 + (extAngle - u1) * spread;
        double b2 = u2 + (Math.PI - extAngle - u2) * spread;
        double ang1A = baseAngle + a1;
        double ang1B = baseAngle - a1;
        double ang2A = baseAngle + Math.PI - b2;
        double ang2B = baseAngle - Math.PI + b2;

        var p1A = new Point(c1.X + (float)(Math.Cos(ang1A) * r1), c1.Y + (float)(Math.Sin(ang1A) * r1));
        var p1B = new Point(c1.X + (float)(Math.Cos(ang1B) * r1), c1.Y + (float)(Math.Sin(ang1B) * r1));
        var p2A = new Point(c2.X + (float)(Math.Cos(ang2A) * r2), c2.Y + (float)(Math.Sin(ang2A) * r2));
        var p2B = new Point(c2.X + (float)(Math.Cos(ang2B) * r2), c2.Y + (float)(Math.Sin(ang2B) * r2));

        double chord = Math.Sqrt((p2A.X - p1A.X) * (p2A.X - p1A.X) + (p2A.Y - p1A.Y) * (p2A.Y - p1A.Y));
        double hRate = Math.Min(spread * 2.2, chord / sumR) * Math.Min(1.0, (2.0 * d) / sumR);
        double h1 = Math.Clamp(r1 * hRate, 0.0, 0.52 * chord);
        double h2 = Math.Clamp(r2 * hRate, 0.0, 0.52 * chord);

        var h1A = new Point(p1A.X + (float)(Math.Cos(ang1A - Math.PI * 0.5) * h1), p1A.Y + (float)(Math.Sin(ang1A - Math.PI * 0.5) * h1));
        var h2A = new Point(p2A.X + (float)(Math.Cos(ang2A + Math.PI * 0.5) * h2), p2A.Y + (float)(Math.Sin(ang2A + Math.PI * 0.5) * h2));
        var h1B = new Point(p1B.X + (float)(Math.Cos(ang1B + Math.PI * 0.5) * h1), p1B.Y + (float)(Math.Sin(ang1B + Math.PI * 0.5) * h1));
        var h2B = new Point(p2B.X + (float)(Math.Cos(ang2B - Math.PI * 0.5) * h2), p2B.Y + (float)(Math.Sin(ang2B - Math.PI * 0.5) * h2));

        var pb = new PathBuilder();
        pb.MoveTo(p1B);
        pb.CubicTo(h1B, h2B, p2B);
        pb.LineTo(p2A);
        pb.CubicTo(h2A, h1A, p1A);
        pb.Close();
        dc.FillPath(pb.ToPath(), fill);
    }
}
