using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One cover entry inside <see cref="CoverFlow"/>.</summary>
public sealed class CoverFlowItem
{
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
    public Color? AccentColor { get; set; }
    public object? Tag { get; set; }
}

/// <summary>
/// Perspective cover carousel: the centered cover faces forward while neighbouring covers angle toward it
/// with true projective foreshortening, studio floor reflections, pointer drag + flick coasting,
/// spring snapping, and zero DOM rebuilds during spring and drag frames.
/// </summary>
public sealed partial class CoverFlow : Component
{
    private static readonly IReadOnlyList<CoverFlowItem> s_defaultItems =
    [
        new CoverFlowItem { Title = "Solstice", Subtitle = "Aural Collective · 2026" },
        new CoverFlowItem { Title = "Nocturne in Glass", Subtitle = "M. Lindqvist · 2025" },
        new CoverFlowItem { Title = "Coastal Drift", Subtitle = "Harbor Sessions · 2026" },
        new CoverFlowItem { Title = "Kinetic Echo", Subtitle = "Studio Nine · 2025" },
        new CoverFlowItem { Title = "Amber Horizon", Subtitle = "K. Takahashi · 2024" },
        new CoverFlowItem { Title = "Velvet Pulse", Subtitle = "Sora & Vance · 2026" },
        new CoverFlowItem { Title = "Polar Study", Subtitle = "Nordic Press · 2025" },
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _selectedIndex = new(3);

    private double _posVal = 3.0;
    private double _posVel;
    private double _posTarget = 3.0;
    private bool _dragging;
    private long _dragPointerId = -1;
    private float _dragStartX;
    private double _dragStartPos;
    private bool _dragMoved;
    private IDisposable? _animTimer;

    public IReadOnlyList<CoverFlowItem>? Items { get; set; }
    public int? SelectedIndex { get; set; }
    public float CoverWidth { get; set; } = 168f;
    public bool ShowsReflection { get; set; } = true;
    public string Label { get; set; } = "Cover flow gallery";
    public Action<int, CoverFlowItem>? OnSelectionChanged { get; set; }
    public Action<int, CoverFlowItem>? OnItemInvoked { get; set; }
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
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, items.Count - 1);
        if (SelectedIndex.HasValue && Math.Abs(_posTarget - selected) > 0.01 && !_dragging)
        {
            _posTarget = selected;
            _posVal = selected;
        }

        const float stageW = 620f;
        const float stageH = 296f;
        float coverW = Math.Clamp(CoverWidth, 120f, 200f);

        var surface = new DrawingSurface(ctx =>
            PaintCovers(ctx.DrawingContext, ctx.ContentBox, items, Math.Clamp(_posVal, -0.35, items.Count - 0.65), coverW, ShowsReflection, ArcThemeManager.Tokens))
        {
            Ref = _surfaceRef,
            Width = stageW,
            Height = stageH,
            Class = "block w-full",
        };

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface-muted/45 cursor-grab select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = e => HandlePointerDown(e),
            OnPointerMove = e => HandlePointerMove(e, items.Count),
            OnPointerUp = e => HandlePointerUp(e, items),
            OnPointerCancel = e => HandlePointerUp(e, items),
            OnWheel = e => HandleWheel(e, selected, items),
            OnKeyDown = e => HandleKeyDown(e, selected, items),
            Children = [surface],
        };
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["data-slot"] = "arc-cover-flow-stage";

        var current = items[selected];
        var prevBtn = BuildNavBtn(ArcIcons.ChevronLeft, "Previous cover", "arc-cover-flow-prev", selected > 0, () => SelectIndex(selected - 1, items));
        var nextBtn = BuildNavBtn(ArcIcons.ChevronRight, "Next cover", "arc-cover-flow-next", selected < items.Count - 1, () => SelectIndex(selected + 1, items));

        var caption = new Div
        {
            Class = "flex flex-col items-center text-center min-w-0 flex-1",
            Children =
            [
                new UIText(current.Title) { Class = "text-sm font-semibold text-foreground truncate" },
                new UIText(current.Subtitle ?? "") { Class = "text-xs text-muted truncate" },
            ],
        };
        caption.Attributes["data-slot"] = "arc-cover-flow-caption";

        var dots = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            bool active = i == selected;
            var dot = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "h-1.5 rounded-pill transition-all cursor-pointer border-0",
                    active ? "w-5 bg-foreground" : "w-1.5 bg-border-strong hover:bg-secondary"),
                OnClick = _ => SelectIndex(idx, items),
            };
            dot.Attributes["type"] = "button";
            dot.Attributes["aria-label"] = items[i].Title;
            dots.Add(dot);
        }

        var footer = new Div
        {
            Class = "flex w-full items-center justify-between gap-3 px-1",
            Children = [prevBtn, caption, nextBtn],
        };

        return ArcSpecialParts.Style(
            new Div
            {
                Class = "inline-flex flex-col items-center gap-3",
                Children =
                [
                    stage,
                    footer,
                    new Div { Class = "flex items-center justify-center gap-1.5", Children = dots },
                ],
            },
            "arc-cover-flow",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static UIButton BuildNavBtn(AwAUI.Svg.SvgDocument icon, string ariaLabel, string slot, bool enabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = "flex size-8 items-center justify-center rounded-pill border border-border bg-surface-raised text-foreground hover:bg-surface-muted disabled:opacity-40 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void SelectIndex(int index, IReadOnlyList<CoverFlowItem> items)
    {
        int clamped = Math.Clamp(index, 0, items.Count - 1);
        bool changed = clamped != _selectedIndex.Peek();
        _selectedIndex.Value = clamped;
        StartSpring(clamped);
        if (changed)
        {
            OnSelectionChanged?.Invoke(clamped, items[clamped]);
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _dragging = true;
        _dragMoved = false;
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartPos = _posVal;
        _posVel = 0;
    }

    private void HandlePointerMove(PointerEvent e, int count)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        float dx = e.Position.X - _dragStartX;
        if (MathF.Abs(dx) > 5f) _dragMoved = true;
        double next = Math.Clamp(_dragStartPos - dx / 135.0, -0.35, count - 0.65);
        _posVel = (next - _posVal) * 24.0;
        _posVal = next;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandlePointerUp(PointerEvent e, IReadOnlyList<CoverFlowItem> items)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;

        if (!_dragMoved && _stageRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            float relX = e.Position.X - (rect.Left + rect.Width * 0.5f);
            int cur = Math.Clamp(_selectedIndex.Peek(), 0, items.Count - 1);
            if (MathF.Abs(relX) < CoverWidth * 0.48f)
            {
                OnItemInvoked?.Invoke(cur, items[cur]);
                StartSpring(cur);
                return;
            }
            int dir = relX > 0 ? 1 : -1;
            SelectIndex(cur + dir, items);
            return;
        }

        double projected = _posVal + _posVel * 0.14;
        int snapped = Math.Clamp((int)Math.Round(projected), 0, items.Count - 1);
        SelectIndex(snapped, items);
    }

    private void HandleWheel(WheelEvent e, int selected, IReadOnlyList<CoverFlowItem> items)
    {
        float delta = MathF.Abs(e.DeltaX) > MathF.Abs(e.DeltaY) ? e.DeltaX : e.DeltaY;
        if (MathF.Abs(delta) < 1f) return;
        e.PreventDefault();
        SelectIndex(selected + (delta > 0 ? 1 : -1), items);
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<CoverFlowItem> items)
    {
        if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SelectIndex(selected - 1, items);
        }
        else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SelectIndex(selected + 1, items);
        }
        else if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
        {
            e.PreventDefault();
            OnItemInvoked?.Invoke(selected, items[selected]);
        }
    }

    private void StartSpring(double target)
    {
        _posTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _posVal = target;
            _posVel = 0;
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;
            bool moving = ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, 1.0 / 60.0, ArcMotionPresets.Smooth);
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (moving) ScheduleTick();
        });
    }

    private static VectorPath BuildPerspectiveQuad(float leftX, float rightX, float cy, float leftHalfH, float rightHalfH)
    {
        var pb = new PathBuilder();
        pb.MoveTo(leftX, cy - leftHalfH);
        pb.LineTo(rightX, cy - rightHalfH);
        pb.LineTo(rightX, cy + rightHalfH);
        pb.LineTo(leftX, cy + leftHalfH);
        pb.Close();
        return pb.ToPath();
    }

    private static void PaintCovers(
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<CoverFlowItem> items,
        double pos,
        float coverW,
        bool showsReflection,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || items.Count == 0) return;

        bool dark = tokens.IsDark;
        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.43f;
        float horizonY = cy + coverW * 0.52f;

        // Subtle studio radial spotlight & horizon floor
        var spot = new RadialGradientBrush(
            new Point(cx, cy - 20f),
            rect.Width * 0.52f,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Accent, dark ? 0.14f : 0.08f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Accent, 0f)),
            ]);
        dc.FillRect(rect, new Paint(spot));

        var floorBrush = new LinearGradientBrush(
            new Point(0f, horizonY - 12f),
            new Point(0f, rect.Height),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0f)),
                new GradientStop(0.22f, ArcSpecialParts.WithAlpha(tokens.Foreground, dark ? 0.18f : 0.06f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Foreground, dark ? 0.34f : 0.12f)),
            ]);
        dc.FillRect(new Rect(0f, horizonY - 12f, rect.Width, rect.Height - (horizonY - 12f)), new Paint(floorBrush));

        // Back-to-front draw order by distance from center
        var indices = new int[items.Count];
        for (int i = 0; i < items.Count; i++) indices[i] = i;
        Array.Sort(indices, (a, b) => Math.Abs(b - pos).CompareTo(Math.Abs(a - pos)));

        const float perspective = 680f;

        for (int k = 0; k < indices.Length; k++)
        {
            int idx = indices[k];
            double delta = idx - pos;
            double absD = Math.Abs(delta);
            if (absD > 3.8) continue;

            // Match CoverFlowProjection.Pose: centerGap=0.78, sideSpacing=0.34*coverW, tilt=52deg, sideScale=0.76
            double near = Math.Min(1.0, absD);
            double xDist = absD <= 1.0
                ? absD * 0.78 * coverW
                : 0.78 * coverW + (absD - 1.0) * (coverW * 0.34);
            float offsetX = (float)(Math.Sign(delta) * xDist);
            float scale = (float)(1.0 - (1.0 - 0.76) * near - Math.Max(0.0, absD - 1.0) * 0.045);
            scale = Math.Clamp(scale, 0.56f, 1.0f);

            // Yaw around vertical centerline so side covers turn cleanly toward the viewer
            double yawRad = Math.Sign(delta) * near * (52.0 * Math.PI / 180.0);
            float cosY = (float)Math.Cos(yawRad);
            float sinY = (float)Math.Sin(yawRad);
            float halfW = coverW * 0.5f * scale;
            float halfH = coverW * 0.5f * scale;

            // Project left and right edges through pinhole perspective camera at distance d
            float zL = halfW * sinY;
            float zR = -halfW * sinY;
            float projL = perspective / (perspective - zL);
            float projR = perspective / (perspective - zR);
            float leftX = cx + offsetX - halfW * cosY * projL;
            float rightX = cx + offsetX + halfW * cosY * projR;
            float leftHalfH = halfH * projL;
            float rightHalfH = halfH * projR;

            float alpha = (float)Math.Clamp(1.0 - Math.Max(0.0, absD - 0.4) * 0.18, 0.35, 1.0);
            float shade = (float)Math.Clamp(near * 0.34, 0.0, 0.42);

            Color c1 = ArcSpecialParts.SeriesColor(tokens, idx, items[idx].AccentColor);
            Color c2 = ArcSpecialParts.SeriesColor(tokens, idx + 2);
            Color c3 = ArcSpecialParts.SeriesColor(tokens, idx + 4);

            // 1. Perspective-matched floor reflection
            if (showsReflection)
            {
                float gap = 5f;
                float reflH = MathF.Min(leftHalfH, rightHalfH) * 0.58f;
                var reflPb = new PathBuilder();
                reflPb.MoveTo(leftX, cy + leftHalfH + gap);
                reflPb.LineTo(rightX, cy + rightHalfH + gap);
                reflPb.LineTo(rightX, cy + rightHalfH + gap + reflH);
                reflPb.LineTo(leftX, cy + leftHalfH + gap + reflH);
                reflPb.Close();
                float maxBot = cy + MathF.Max(leftHalfH, rightHalfH) + gap;
                var reflGrad = new LinearGradientBrush(
                    new Point(cx + offsetX, cy + MathF.Min(leftHalfH, rightHalfH) + gap),
                    new Point(cx + offsetX, maxBot + reflH),
                    [
                        new GradientStop(0f, ArcSpecialParts.WithAlpha(c2, (dark ? 0.34f : 0.24f) * alpha)),
                        new GradientStop(0.55f, ArcSpecialParts.WithAlpha(c1, (dark ? 0.12f : 0.08f) * alpha)),
                        new GradientStop(1f, ArcSpecialParts.WithAlpha(c1, 0f)),
                    ]);
                dc.FillPath(reflPb.ToPath(), new Paint(reflGrad));
            }

            // 2. Grounded contact shadow beneath the cover
            var shadowQuad = BuildPerspectiveQuad(leftX - 2f, rightX + 2f, cy + 10f, leftHalfH * 0.98f, rightHalfH * 0.98f);
            dc.FillPath(shadowQuad, ArcSpecialParts.WithAlpha(new Color(0f, 0f, 0f, 1f), (dark ? 0.42f : 0.18f) * alpha));

            // 3. Cover sleeve body (rounded rect for front cover, crisp perspective quad for angled covers)
            bool isFlat = absD < 0.04;
            VectorPath? quadPath = isFlat ? null : BuildPerspectiveQuad(leftX, rightX, cy, leftHalfH, rightHalfH);
            var flatRect = new Rect(leftX, cy - halfH, rightX - leftX, halfH * 2f);
            var flatRR = new RoundRect(flatRect, 12f);

            var sleeveBrush = new LinearGradientBrush(
                new Point(leftX, cy - leftHalfH),
                new Point(rightX, cy + rightHalfH),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(c1, alpha)),
                    new GradientStop(0.55f, ArcSpecialParts.WithAlpha(c2, alpha)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(c3, alpha)),
                ]);

            dc.Save();
            if (isFlat)
            {
                dc.FillRoundRect(flatRR, new Paint(sleeveBrush));
                dc.ClipRoundRect(flatRR);
            }
            else
            {
                dc.FillPath(quadPath!, new Paint(sleeveBrush));
                dc.ClipPath(quadPath!);
            }

            // Curated geometric album artwork mapped into cover space
            float cardW = MathF.Max(12f, rightX - leftX);
            float cardH = (leftHalfH + rightHalfH);
            float midX = (leftX + rightX) * 0.5f;
            PaintCoverMotif(dc, idx, midX, cy, cardW, cardH, alpha, c1, c2, tokens);

            // Perspective lighting: angled covers darken gently toward their far edge
            if (shade > 0.01f)
            {
                Point brightPt = delta > 0 ? new Point(leftX, cy) : new Point(rightX, cy);
                Point darkPt = delta > 0 ? new Point(rightX, cy) : new Point(leftX, cy);
                var angleShade = new LinearGradientBrush(
                    brightPt,
                    darkPt,
                    [
                        new GradientStop(0f, new Color(1f, 1f, 1f, 0.08f * alpha)),
                        new GradientStop(0.45f, new Color(0f, 0f, 0f, shade * 0.45f)),
                        new GradientStop(1f, new Color(0f, 0f, 0f, shade * 1.15f)),
                    ]);
                dc.FillRect(new Rect(leftX - 4f, cy - MathF.Max(leftHalfH, rightHalfH) - 4f, cardW + 8f, MathF.Max(leftHalfH, rightHalfH) * 2f + 8f), new Paint(angleShade));
            }

            // Diagonal glass sleeve gloss sheen
            var sheen = new LinearGradientBrush(
                new Point(leftX, cy - leftHalfH),
                new Point(rightX, cy + rightHalfH * 0.3f),
                [
                    new GradientStop(0f, new Color(1f, 1f, 1f, (isFlat ? 0.28f : 0.16f) * alpha)),
                    new GradientStop(0.48f, new Color(1f, 1f, 1f, 0.03f * alpha)),
                    new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.FillRect(new Rect(leftX - 4f, cy - MathF.Max(leftHalfH, rightHalfH) - 4f, cardW + 8f, MathF.Max(leftHalfH, rightHalfH) * 2f + 8f), new Paint(sheen));

            dc.Restore();

            // Specular edge bevel rim
            Color rim = absD < 0.25
                ? new Color(1f, 1f, 1f, dark ? 0.58f : 0.85f)
                : new Color(1f, 1f, 1f, (dark ? 0.24f : 0.45f) * alpha);
            if (isFlat)
            {
                dc.StrokeRoundRect(new RoundRect(flatRect.Inflate(-0.5f), 12f), rim, new Stroke(1.4f));
            }
            else
            {
                dc.StrokePath(quadPath!, rim, new Stroke(1.1f));
            }
        }
    }

    private static void PaintCoverMotif(DrawingContext dc, int idx, float mx, float my, float w, float h, float alpha, Color c1, Color c2, ArcDesignTokens tokens)
    {
        Color light = new(1f, 1f, 1f, 0.26f * alpha);
        Color crisp = new(1f, 1f, 1f, 0.58f * alpha);
        float r = MathF.Min(w, h) * 0.34f;

        switch (idx % 5)
        {
            case 0: // Concentric vinyl pulse
                ArcSpecialParts.DrawCircle(dc, mx, my - h * 0.04f, r * 1.12f, new Color(0f, 0f, 0f, 0.22f * alpha));
                ArcSpecialParts.StrokeCircle(dc, mx, my - h * 0.04f, r * 0.92f, crisp, new Stroke(1.4f));
                ArcSpecialParts.StrokeCircle(dc, mx, my - h * 0.04f, r * 0.62f, light, new Stroke(1.1f));
                ArcSpecialParts.DrawCircle(dc, mx, my - h * 0.04f, r * 0.24f, crisp);
                break;
            case 1: // Overlapping modernist arches
                ArcSpecialParts.DrawCircle(dc, mx - w * 0.14f, my - h * 0.08f, r * 0.85f, light);
                ArcSpecialParts.StrokeCircle(dc, mx + w * 0.14f, my + h * 0.06f, r * 0.78f, crisp, new Stroke(1.8f));
                break;
            case 2: // Sunset horizon bands
                ArcSpecialParts.DrawCircle(dc, mx, my - h * 0.10f, r * 0.72f, crisp);
                for (int b = 0; b < 4; b++)
                {
                    float by = my + h * (0.04f + b * 0.07f);
                    dc.FillRect(new Rect(mx - w * 0.36f, by, w * 0.72f, 2.5f), new Color(1f, 1f, 1f, (0.55f - b * 0.11f) * alpha));
                }
                break;
            case 3: // Bauhaus diamond & dot
                var pb = new PathBuilder();
                pb.MoveTo(mx, my - r);
                pb.LineTo(mx + r * 0.95f, my);
                pb.LineTo(mx, my + r);
                pb.LineTo(mx - r * 0.95f, my);
                pb.Close();
                dc.FillPath(pb.ToPath(), light);
                dc.StrokePath(pb.ToPath(), crisp, new Stroke(1.4f));
                ArcSpecialParts.DrawCircle(dc, mx, my, r * 0.22f, crisp);
                break;
            default: // Dual lunar eclipse
                ArcSpecialParts.DrawCircle(dc, mx - w * 0.06f, my - h * 0.04f, r * 0.84f, crisp);
                ArcSpecialParts.DrawCircle(dc, mx + w * 0.08f, my - h * 0.06f, r * 0.74f, ArcSpecialParts.WithAlpha(c2, 0.88f * alpha));
                break;
        }

        // Minimal sleeve typography bar indicators near bottom
        dc.FillRect(new Rect(mx - w * 0.34f, my + h * 0.34f, w * 0.46f, 3.2f), new Color(1f, 1f, 1f, 0.65f * alpha));
        dc.FillRect(new Rect(mx - w * 0.34f, my + h * 0.40f, w * 0.28f, 2.2f), new Color(1f, 1f, 1f, 0.38f * alpha));
    }
}
