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

/// <summary>Label visibility mode for <see cref="LiquidTabBar"/>.</summary>
public enum LiquidTabBarLabels
{
    ActiveOnly,
    Always,
    Never,
}

/// <summary>One tab destination inside <see cref="LiquidTabBar"/>.</summary>
public sealed class LiquidTabBarItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public string? Badge { get; set; }
}

/// <summary>
/// Glyph tab bar with a foreground liquid pill lens that travels between tabs on a spring, stretches with velocity,
/// tips slightly toward the hovered tab, and supports pointer dragging across tabs.
/// </summary>
public sealed partial class LiquidTabBar : Component
{
    private static readonly IReadOnlyList<LiquidTabBarItem> s_defaultItems =
    [
        new LiquidTabBarItem { Id = "home", Label = "Home", Glyph = ArcIcons.House },
        new LiquidTabBarItem { Id = "search", Label = "Explore", Glyph = ArcIcons.Search },
        new LiquidTabBarItem { Id = "inbox", Label = "Inbox", Glyph = ArcIcons.Bell, Badge = "3" },
        new LiquidTabBarItem { Id = "settings", Label = "Settings", Glyph = ArcIcons.Settings },
    ];

    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly State<int> _selectedIndex = new(0);
    private readonly State<int> _hoveredIndex = new(-1);

    private double _posVal;
    private double _posVel;
    private double _posTarget;
    private double _stretchVal;
    private bool _dragging;
    private long _dragPointerId = -1;
    private IDisposable? _animTimer;

    public IReadOnlyList<LiquidTabBarItem>? Items { get; set; }
    public int? SelectedIndex { get; set; }
    public LiquidTabBarLabels Labels { get; set; } = LiquidTabBarLabels.ActiveOnly;
    public Color? LensColor { get; set; }
    public Action<int, LiquidTabBarItem>? OnSelect { get; set; }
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
        _ = _hoveredIndex.Value;

        float tabW = Labels == LiquidTabBarLabels.Never ? 58f : 104f;
        float barPad = 6f;
        float barH = 50f;
        float barW = items.Count * tabW + barPad * 2f;

        var canvas = new DrawingSurface(PaintLensSurface)
        {
            Ref = _canvasRef,
            Width = barW,
            Height = barH,
            Class = "absolute inset-0 block pointer-events-none",
            Style = FormattableString.Invariant($"width: {barW:0.##}px; height: {barH:0.##}px;"),
        };
        canvas.Attributes["data-slot"] = "arc-liquid-tab-bar-canvas";

        var row = new Div { Class = "relative z-10 flex items-center" };
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            var item = items[i];
            bool isSelected = i == selected;
            bool showLabel = Labels == LiquidTabBarLabels.Always || (Labels == LiquidTabBarLabels.ActiveOnly && isSelected);

            var content = new NodeList(3);
            content.Add(ArcSpecialParts.Glyph(
                item.Glyph ?? ArcIcons.Circle,
                ArcSpecialParts.Cn("size-4 shrink-0 pointer-events-none transition-transform", isSelected ? "scale-105" : null)));

            if (showLabel)
            {
                content.Add(new UIText(item.Label)
                {
                    Class = ArcSpecialParts.Cn(
                        "text-xs font-medium whitespace-nowrap truncate",
                        isSelected ? "text-background" : "text-secondary"),
                });
            }

            if (!string.IsNullOrEmpty(item.Badge))
            {
                content.Add(new Div
                {
                    Class = ArcSpecialParts.Cn(
                        "rounded-pill px-1.5 py-0.25 text-[10px] font-semibold leading-tight",
                        isSelected ? "bg-background/20 text-background" : "bg-accent text-accent-foreground"),
                    Children = [new UIText(item.Badge)],
                });
            }

            var btn = new UIButton
            {
                Style = FormattableString.Invariant($"width: {tabW:0.##}px; height: {barH - barPad * 2f:0.##}px;"),
                Class = ArcSpecialParts.Cn(
                    "relative flex items-center justify-center gap-1.5 rounded-pill cursor-pointer select-none outline-none transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "text-background" : "text-secondary hover:text-foreground"),
                OnPointerEnter = _ => _hoveredIndex.Value = idx,
                OnPointerLeave = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnClick = _ => SelectTab(idx, items),
                Children = content,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "tab";
            btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            btn.Attributes["aria-label"] = item.Label;
            btn.Attributes["data-slot"] = "arc-liquid-tab-bar-tab";
            row.Children.Add(btn);
        }

        var root = new Div
        {
            Ref = _barRef,
            Role = Role.TabList,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {barW:0.##}px; height: {barH:0.##}px; padding: {barPad:0.##}px;"),
            OnPointerDown = e => BeginScrub(e, items),
            OnPointerMove = e => MoveScrub(e, items),
            OnPointerUp = e => EndScrub(e, items),
            OnPointerCancel = e => EndScrub(e, items),
            OnKeyDown = e => HandleKeyDown(e, selected, items),
            Children = [canvas, row],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-liquid-tab-bar",
            "relative inline-flex items-center rounded-pill border border-border bg-surface-raised shadow-raised select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void SelectTab(int index, IReadOnlyList<LiquidTabBarItem> items)
    {
        int clamped = Math.Clamp(index, 0, items.Count - 1);
        _selectedIndex.Value = clamped;
        StartSpring(clamped);
        OnSelect?.Invoke(clamped, items[clamped]);
    }

    private void BeginScrub(PointerEvent e, IReadOnlyList<LiquidTabBarItem> items)
    {
        if (_barRef.Current is null) return;
        _dragging = true;
        _dragPointerId = e.PointerId;
        UpdateScrubPosition(e, items);
    }

    private void MoveScrub(PointerEvent e, IReadOnlyList<LiquidTabBarItem> items)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        UpdateScrubPosition(e, items);
    }

    private void EndScrub(PointerEvent e, IReadOnlyList<LiquidTabBarItem> items)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        int nearest = Math.Clamp((int)Math.Round(_posVal), 0, items.Count - 1);
        SelectTab(nearest, items);
    }

    private void UpdateScrubPosition(PointerEvent e, IReadOnlyList<LiquidTabBarItem> items)
    {
        if (_barRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;

        double norm = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double continuous = Math.Clamp(norm * items.Count - 0.5, 0.0, Math.Max(0, items.Count - 1));
        _posVel = (continuous - _posVal) * 20.0;
        _posVal = continuous;
        _stretchVal = Math.Clamp(Math.Abs(_posVel) * 0.025, 0.0, 0.25);
        InvalidateCanvas();
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<LiquidTabBarItem> items)
    {
        int? next = e.Key switch
        {
            "ArrowLeft" => (selected - 1 + items.Count) % items.Count,
            "ArrowRight" => (selected + 1) % items.Count,
            "Home" => 0,
            "End" => items.Count - 1,
            _ => null,
        };
        if (next.HasValue)
        {
            e.PreventDefault();
            SelectTab(next.Value, items);
        }
    }

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartSpring(double target)
    {
        _posTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _posVal = target;
            _posVel = 0;
            _stretchVal = 0;
            InvalidateCanvas();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            _stretchVal = moving ? Math.Clamp(Math.Abs(_posVel) * 0.028, 0.0, 0.28) : 0.0;
            InvalidateCanvas();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintLensSurface(DrawingSurfacePaintContext ctx)
    {
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Peek(), 0, items.Count - 1);
        int hovered = _hoveredIndex.Peek();
        double lensPos = Math.Clamp(_posVal, 0.0, Math.Max(0, items.Count - 1));
        double tipOffset = hovered >= 0 && hovered != selected && !_dragging
            ? Math.Sign(hovered - selected) * 0.08
            : 0.0;
        var tokens = ArcThemeManager.Tokens;
        PaintLens(ctx.DrawingContext, ctx.ContentBox, items.Count, lensPos + tipOffset, _stretchVal, 6f, LensColor ?? tokens.Foreground, tokens);
    }

    private static void PaintLens(
        DrawingContext dc,
        Rect rect,
        int count,
        double lensPos,
        double stretch,
        float pad,
        Color lensFill,
        ArcDesignTokens tokens)
    {
        if (count <= 0 || rect.Width <= pad * 2f) return;
        float slotW = (rect.Width - pad * 2f) / count;
        float h = rect.Height - pad * 2f;
        float extraW = (float)(slotW * stretch);
        float cx = pad + ((float)lensPos + 0.5f) * slotW;
        float w = slotW + extraW;
        float x = Math.Clamp(cx - w * 0.5f, pad, rect.Width - pad - w);
        float squashY = (float)(h * stretch * 0.14);
        var pillRect = new Rect(x, pad + squashY * 0.5f, w, MathF.Max(16f, h - squashY));
        float r = pillRect.Height * 0.5f;

        dc.FillRoundRect(new RoundRect(pillRect, r), lensFill);
        var sheen = new LinearGradientBrush(
            new Point(pillRect.Left, pillRect.Top),
            new Point(pillRect.Left, pillRect.Bottom),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Background, 0.16f)),
                new GradientStop(0.55f, ArcSpecialParts.WithAlpha(tokens.Background, 0f)),
            ]);
        dc.FillRoundRect(new RoundRect(pillRect, r), new Paint(sheen));
    }
}
