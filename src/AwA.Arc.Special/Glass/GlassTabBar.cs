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

/// <summary>One floating navigation destination inside <see cref="GlassTabBar"/>.</summary>
public sealed class GlassTab
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public string? Badge { get; set; }
}

/// <summary>
/// Floating frosted-glass bottom tab bar with a spring-gliding bright glass selection lens,
/// interactive drag scrubbing across tabs, pointer-tracked specular sheen, and zero-DOM-rebuild animation.
/// </summary>
public sealed partial class GlassTabBar : Component
{
    private static readonly IReadOnlyList<GlassTab> s_defaultTabs =
    [
        new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
        new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
        new GlassTab { Id = "activity", Label = "Activity", Icon = ArcIcons.Bell, Badge = "4" },
        new GlassTab { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
    ];

    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _lensRef = new();
    private readonly State<int> _selectedIndex = new(0);

    private double _posVal;
    private double _posVel;
    private double _posTarget;
    private double _stretch;
    private double _sheenX = 0.25;
    private double _sheenY = 0.35;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private int _tabCount = 4;
    private bool _dragging;
    private long _dragPointerId = -1;
    private IDisposable? _animTimer;

    public IReadOnlyList<GlassTab>? Tabs { get; set; }
    public int? SelectedIndex { get; set; }
    public bool ShowLabels { get; set; } = true;
    public string Label { get; set; } = "Floating tab bar";
    public Action<int, GlassTab>? OnSelect { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        var tabs = Tabs is { Count: > 0 } custom ? custom : s_defaultTabs;
        _tabCount = tabs.Count;
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, tabs.Count - 1);
        if (SelectedIndex.HasValue && Math.Abs(_posTarget - selected) > 0.01 && !_dragging)
        {
            _posTarget = selected;
            _posVal = selected;
        }

        float tabW = ShowLabels ? 82f : 62f;
        float barH = ShowLabels ? 62f : 50f;
        const float pad = 5f;
        float barW = tabs.Count * tabW + pad * 2f;

        var lensCanvas = new DrawingSurface(ctx =>
            PaintGlassBar(ctx.DrawingContext, ctx.ContentBox, _tabCount, _posVal, _stretch, pad, new Point((float)_sheenX, (float)_sheenY), (float)_sheenAlpha, ArcThemeManager.Tokens))
        {
            Ref = _lensRef,
            Width = barW,
            Height = barH,
            Class = "absolute inset-0 block pointer-events-none",
        };
        lensCanvas.Attributes["data-slot"] = "arc-glass-tab-bar-lens";

        var row = new Div { Class = "relative z-10 flex items-center" };
        for (int i = 0; i < tabs.Count; i++)
        {
            int idx = i;
            var tab = tabs[i];
            bool isSelected = i == selected;

            var iconStack = new NodeList(2);
            iconStack.Add(ArcSpecialParts.Glyph(
                tab.Icon ?? ArcIcons.Circle,
                ArcSpecialParts.Cn("size-5 pointer-events-none transition-transform", isSelected ? "scale-105" : null)));

            if (tab.Badge is not null)
            {
                iconStack.Add(tab.Badge.Length == 0
                    ? new Div { Class = "absolute -top-0.5 -right-0.5 size-2 rounded-pill bg-accent" }
                    : new Div
                    {
                        Class = "absolute -top-1.5 -right-2.5 flex min-w-[16px] h-4 items-center justify-center rounded-pill bg-accent px-1 text-[9px] font-bold text-accent-foreground",
                        Children = [new UIText(tab.Badge)],
                    });
            }

            var tabContent = new NodeList(2);
            tabContent.Add(new Div { Class = "relative flex items-center justify-center", Children = iconStack });
            if (ShowLabels)
            {
                tabContent.Add(new UIText(tab.Label)
                {
                    Class = ArcSpecialParts.Cn(
                        "text-[10px] font-medium leading-none mt-1 truncate",
                        isSelected ? "text-foreground font-semibold" : "text-secondary"),
                });
            }

            var btn = new UIButton
            {
                Style = FormattableString.Invariant($"width: {tabW:0.##}px; height: {barH - pad * 2f:0.##}px;"),
                Class = ArcSpecialParts.Cn(
                    "flex flex-col items-center justify-center rounded-pill transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "text-accent" : "text-secondary hover:text-foreground"),
                OnClick = _ => SelectTab(idx, tabs),
                Children = tabContent,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "tab";
            btn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            btn.Attributes["aria-label"] = tab.Label;
            btn.Attributes["data-slot"] = "arc-glass-tab-bar-tab";
            row.Children.Add(btn);
        }

        var bar = new Div
        {
            Ref = _barRef,
            Role = Role.TabList,
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: {barW:0.##}px; height: {barH:0.##}px; padding: {pad:0.##}px;"),
            OnPointerEnter = e => { _sheenAlphaTarget = 1.0; UpdateSheen(e); EnsureAnim(); },
            OnPointerDown = e => BeginScrub(e, tabs.Count),
            OnPointerMove = e => { UpdateSheen(e); MoveScrub(e, tabs.Count); },
            OnPointerUp = e => EndScrub(e, tabs),
            OnPointerCancel = e => EndScrub(e, tabs),
            OnPointerLeave = _ => { _sheenAlphaTarget = 0.0; EnsureAnim(); },
            OnKeyDown = e => HandleKeyDown(e, selected, tabs),
            Children = [lensCanvas, row],
        };
        bar.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(
            bar,
            "arc-glass-tab-bar",
            "arc-special-glass relative inline-flex items-center overflow-hidden rounded-pill shadow-floating select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void SelectTab(int index, IReadOnlyList<GlassTab> tabs)
    {
        int clamped = Math.Clamp(index, 0, tabs.Count - 1);
        _selectedIndex.Value = clamped;
        _posTarget = clamped;
        EnsureAnim();
        OnSelect?.Invoke(clamped, tabs[clamped]);
    }

    private void UpdateSheen(PointerEvent e)
    {
        if (_barRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        _sheenX = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        _sheenY = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void BeginScrub(PointerEvent e, int count)
    {
        _dragging = true;
        _dragPointerId = e.PointerId;
        UpdateScrub(e, count);
    }

    private void MoveScrub(PointerEvent e, int count)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        UpdateScrub(e, count);
    }

    private void EndScrub(PointerEvent e, IReadOnlyList<GlassTab> tabs)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        int nearest = Math.Clamp((int)Math.Round(_posVal), 0, tabs.Count - 1);
        SelectTab(nearest, tabs);
    }

    private void UpdateScrub(PointerEvent e, int count)
    {
        if (count <= 0 || _barRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        double norm = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        double continuous = Math.Clamp(norm * count - 0.5, 0.0, Math.Max(0, count - 1));
        _posVel = (continuous - _posVal) * 20.0;
        _posVal = continuous;
        _stretch = Math.Clamp(Math.Abs(_posVel) * 0.025, 0.0, 0.26);
        (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleKeyDown(KeyEvent e, int selected, IReadOnlyList<GlassTab> tabs)
    {
        int? next = e.Key switch
        {
            "ArrowLeft" => (selected - 1 + tabs.Count) % tabs.Count,
            "ArrowRight" => (selected + 1) % tabs.Count,
            "Home" => 0,
            "End" => tabs.Count - 1,
            _ => null,
        };
        if (next.HasValue)
        {
            e.PreventDefault();
            SelectTab(next.Value, tabs);
        }
    }

    private void EnsureAnim()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _posVal = _posTarget;
            _posVel = 0;
            _stretch = 0;
            _sheenAlpha = _sheenAlphaTarget;
            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        if (_animTimer is not null) return;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;
            const double dt = 1.0 / 60.0;
            bool moving = !_dragging && ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, dt, ArcMotionPresets.Morph);
            _stretch = moving ? Math.Clamp(Math.Abs(_posVel) * 0.028, 0.0, 0.28) : 0.0;

            double da = _sheenAlphaTarget - _sheenAlpha;
            bool fading = Math.Abs(da) > 0.005;
            if (fading) _sheenAlpha += da * Math.Min(1.0, dt * 11.0);
            else _sheenAlpha = _sheenAlphaTarget;

            (_lensRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (moving || fading) ScheduleTick();
        });
    }

    private static void PaintGlassBar(
        DrawingContext dc,
        Rect rect,
        int count,
        double lensPos,
        double stretch,
        float pad,
        Point sheenNorm,
        float sheenAlpha,
        ArcDesignTokens tokens)
    {
        if (count <= 0 || rect.Width <= pad * 2f) return;
        float barR = rect.Height * 0.5f;

        GlassOpticalPainter.PaintPane(dc, rect, barR, sheenNorm, sheenAlpha, 0.85f, tokens);

        float slotW = (rect.Width - pad * 2f) / count;
        float lensH = rect.Height - pad * 2f;
        float lensW = slotW * (1f + (float)stretch);
        float cx = pad + ((float)Math.Clamp(lensPos, 0.0, Math.Max(0, count - 1)) + 0.5f) * slotW;
        float lx = Math.Clamp(cx - lensW * 0.5f, pad, rect.Width - pad - lensW);
        var lensRect = new Rect(lx, pad, lensW, lensH);
        float lensR = lensH * 0.5f;

        GlassOpticalPainter.PaintLensPill(dc, lensRect, lensR, tokens);
    }
}
