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
/// interactive drag scrubbing across tabs, optional icon badges, and keyboard navigation.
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
    private readonly State<int> _selectedIndex = new(0);
    private readonly State<double> _lensPos = new(0.0);
    private readonly State<double> _lensStretch = new(0.0);

    private double _posVal;
    private double _posVel;
    private double _posTarget;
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
        int selected = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, tabs.Count - 1);
        double lensPos = Math.Clamp(_lensPos.Value, 0.0, Math.Max(0, tabs.Count - 1));
        double stretch = _lensStretch.Value;
        var tokens = ArcThemeManager.Tokens;

        float tabW = ShowLabels ? 82f : 62f;
        float barH = ShowLabels ? 62f : 50f;
        const float pad = 5f;
        float barW = tabs.Count * tabW + pad * 2f;

        var lensCanvas = new PaintSurface((dc, rect) => PaintGlassBar(dc, rect, tabs.Count, lensPos, stretch, pad, tokens))
        {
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
            OnPointerDown = e => BeginScrub(e, tabs.Count),
            OnPointerMove = e => MoveScrub(e, tabs.Count),
            OnPointerUp = e => EndScrub(e, tabs),
            OnPointerCancel = e => EndScrub(e, tabs),
            OnKeyDown = e => HandleKeyDown(e, selected, tabs),
            Children = [lensCanvas, row],
        };
        bar.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(
            bar,
            "arc-glass-tab-bar",
            "arc-special-glass relative inline-flex items-center rounded-pill shadow-floating select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void SelectTab(int index, IReadOnlyList<GlassTab> tabs)
    {
        int clamped = Math.Clamp(index, 0, tabs.Count - 1);
        _selectedIndex.Value = clamped;
        StartSpring(clamped);
        OnSelect?.Invoke(clamped, tabs[clamped]);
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
        _lensPos.Value = continuous;
        _lensStretch.Value = Math.Clamp(Math.Abs(_posVel) * 0.025, 0.0, 0.26);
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

    private void StartSpring(double target)
    {
        _posTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null)
        {
            _posVal = target;
            _posVel = 0;
            _lensPos.Value = target;
            _lensStretch.Value = 0;
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _posVal, ref _posVel, _posTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            _lensPos.Value = _posVal;
            _lensStretch.Value = moving ? Math.Clamp(Math.Abs(_posVel) * 0.028, 0.0, 0.28) : 0.0;
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private static void PaintGlassBar(DrawingContext dc, Rect rect, int count, double lensPos, double stretch, float pad, ArcDesignTokens tokens)
    {
        if (count <= 0 || rect.Width <= pad * 2f) return;
        float barR = rect.Height * 0.5f;

        // Frosted floating pill backdrop + rim bevel
        var barBg = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.IsDark ? 0.66f : 0.80f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.IsDark ? 0.54f : 0.68f)),
            ]);
        dc.FillRoundRect(new RoundRect(rect, barR), new Paint(barBg));

        float slotW = (rect.Width - pad * 2f) / count;
        float lensH = rect.Height - pad * 2f;
        float lensW = slotW * (1f + (float)stretch);
        float cx = pad + ((float)lensPos + 0.5f) * slotW;
        float lx = Math.Clamp(cx - lensW * 0.5f, pad, rect.Width - pad - lensW);
        var lensRect = new Rect(lx, pad, lensW, lensH);
        float lensR = lensH * 0.5f;

        // Luminous glass lens highlight
        var lensGrad = new LinearGradientBrush(
            lensRect.TopLeft,
            lensRect.BottomLeft,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.24f : 0.94f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Accent, tokens.IsDark ? 0.16f : 0.10f)),
            ]);
        dc.FillRoundRect(new RoundRect(lensRect, lensR), new Paint(lensGrad));
        dc.StrokeRoundRect(
            new RoundRect(lensRect.Inflate(-0.5f), lensR),
            ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.36f : 0.92f),
            new Stroke(1f));

        // Outer pill 1px bevel
        var rim = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.38f : 0.88f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.32f)),
            ]);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), barR), new Paint(rim), new Stroke(1f));
    }
}
