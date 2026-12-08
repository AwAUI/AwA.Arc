using System;
using System.Collections.Generic;
using System.Globalization;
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
/// with subtle floor reflections, pointer drag + flick coasting, spring snapping, and keyboard navigation.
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
    private readonly State<int> _selectedIndex = new(2);
    private readonly State<double> _position = new(2.0);

    private double _posVal = 2.0;
    private double _posVel;
    private double _posTarget = 2.0;
    private bool _dragging;
    private long _dragPointerId = -1;
    private float _dragStartX;
    private double _dragStartPos;
    private bool _dragMoved;
    private IDisposable? _animTimer;

    public IReadOnlyList<CoverFlowItem>? Items { get; set; }
    public int? SelectedIndex { get; set; }
    public float CoverWidth { get; set; } = 152f;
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
        double pos = Math.Clamp(_position.Value, -0.35, items.Count - 0.65);
        var tokens = ArcThemeManager.Tokens;

        const float stageW = 560f;
        const float stageH = 264f;
        float coverW = Math.Clamp(CoverWidth, 110f, 190f);

        var surface = new PaintSurface((dc, rect) => PaintCovers(dc, rect, items, pos, coverW, ShowsReflection, tokens))
        {
            Width = stageW,
            Height = stageH,
            Class = "block w-full",
        };

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {stageW:0.##}px; height: {stageH:0.##}px;"),
            Class = "relative overflow-hidden rounded-panel border border-border bg-surface-muted/40 cursor-grab select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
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

        var footer = new Div
        {
            Class = "flex w-full items-center justify-between gap-3 px-1",
            Children = [prevBtn, caption, nextBtn],
        };

        return ArcSpecialParts.Style(
            new Div { Class = "inline-flex flex-col items-center gap-3", Children = [stage, footer] },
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
        _position.Value = next;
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
        if (Root?.Clock is null)
        {
            _posVal = target;
            _posVel = 0;
            _position.Value = target;
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, 1.0 / 60.0, ArcMotionPresets.Smooth);
            _position.Value = _posVal;
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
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

        // Subtle studio floor gradient
        var floorBrush = new LinearGradientBrush(
            new Point(0f, rect.Height * 0.62f),
            new Point(0f, rect.Height),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Foreground, 0f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.14f : 0.06f)),
            ]);
        dc.FillRect(new Rect(0f, rect.Height * 0.62f, rect.Width, rect.Height * 0.38f), new Paint(floorBrush));

        // Build draw order back-to-front by distance from center
        var indices = new int[items.Count];
        for (int i = 0; i < items.Count; i++) indices[i] = i;
        Array.Sort(indices, (a, b) => Math.Abs(b - pos).CompareTo(Math.Abs(a - pos)));

        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.46f;

        for (int k = 0; k < indices.Length; k++)
        {
            int idx = indices[k];
            double delta = idx - pos;
            double absD = Math.Abs(delta);
            if (absD > 3.6) continue;

            float scale = (float)Math.Clamp(1.0 - absD * 0.14, 0.56, 1.0);
            float squashX = (float)Math.Clamp(1.0 - Math.Min(absD, 1.0) * 0.32, 0.62, 1.0);
            float w = coverW * scale * squashX;
            float h = coverW * scale;
            float offsetX = (float)(Math.Sign(delta) * (Math.Min(absD, 1.0) * coverW * 0.68 + Math.Max(0.0, absD - 1.0) * coverW * 0.36));
            float cardX = cx + offsetX - w * 0.5f;
            float cardY = cy - h * 0.5f;
            float alpha = (float)Math.Clamp(1.0 - absD * 0.22, 0.28, 1.0);

            Color c1 = ArcSpecialParts.SeriesColor(tokens, idx, items[idx].AccentColor);
            Color c2 = ArcSpecialParts.SeriesColor(tokens, idx + 2);
            var cardRect = new Rect(cardX, cardY, w, h);

            if (showsReflection)
            {
                var reflRect = new Rect(cardX, cardRect.Bottom + 6f, w, h * 0.34f);
                var reflBrush = new LinearGradientBrush(
                    new Point(reflRect.Left, reflRect.Top),
                    new Point(reflRect.Left, reflRect.Bottom),
                    [
                        new GradientStop(0f, ArcSpecialParts.WithAlpha(c1, 0.22f * alpha)),
                        new GradientStop(1f, ArcSpecialParts.WithAlpha(c1, 0f)),
                    ]);
                dc.FillRoundRect(new RoundRect(reflRect, 8f), new Paint(reflBrush));
            }

            // Cover shadow & sleeve
            dc.FillRoundRect(new RoundRect(cardRect.Offset(0f, 6f), 12f), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.14f * alpha));
            var sleeveBrush = new LinearGradientBrush(
                cardRect.TopLeft,
                cardRect.BottomRight,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(c1, alpha)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(c2, alpha)),
                ]);
            dc.FillRoundRect(new RoundRect(cardRect, 12f), new Paint(sleeveBrush));

            // Geometric album motif
            dc.Save();
            dc.ClipRoundRect(new RoundRect(cardRect, 12f));
            ArcSpecialParts.DrawCircle(dc, cardRect.X + w * 0.36f, cardRect.Y + h * 0.38f, h * 0.28f, ArcSpecialParts.WithAlpha(tokens.Background, 0.22f * alpha));
            ArcSpecialParts.StrokeCircle(dc, cardRect.X + w * 0.64f, cardRect.Y + h * 0.62f, h * 0.22f, ArcSpecialParts.WithAlpha(tokens.Background, 0.42f * alpha), new Stroke(1.5f));
            dc.FillRect(new Rect(cardRect.X + w * 0.12f, cardRect.Bottom - 20f, w * 0.56f, 4f), ArcSpecialParts.WithAlpha(tokens.Background, 0.5f * alpha));
            dc.FillRect(new Rect(cardRect.X + w * 0.12f, cardRect.Bottom - 12f, w * 0.34f, 3f), ArcSpecialParts.WithAlpha(tokens.Background, 0.32f * alpha));
            dc.Restore();

            Color rim = absD < 0.25 ? ArcSpecialParts.WithAlpha(tokens.Background, 0.7f) : ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.55f * alpha);
            dc.StrokeRoundRect(new RoundRect(cardRect.Inflate(-0.5f), 12f), rim, new Stroke(absD < 0.25 ? 1.5f : 1f));
        }
    }
}
