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

/// <summary>One command row or separator inside <see cref="GlassMenu"/>.</summary>
public sealed class GlassMenuItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public string? Shortcut { get; set; }
    public bool IsDestructive { get; set; }
    public bool IsSeparator { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Frosted glass command menu: a brighter glass highlight glides smoothly on a spring from row to row
/// with an inner pointer glow, keyboard arrow navigation, shortcut hints, and destructive styling.
/// </summary>
public sealed partial class GlassMenu : Component
{
    private static readonly IReadOnlyList<GlassMenuItem> s_defaultItems =
    [
        new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "⌘D" },
        new GlassMenuItem { Id = "share", Label = "Share link", Icon = ArcIcons.Share2, Shortcut = "⌘S" },
        new GlassMenuItem { Id = "move", Label = "Move to folder", Icon = ArcIcons.Folder, Shortcut = "⌘M" },
        new GlassMenuItem { IsSeparator = true },
        new GlassMenuItem { Id = "archive", Label = "Archive", Icon = ArcIcons.Archive, Shortcut = "⌘E" },
        new GlassMenuItem { Id = "delete", Label = "Delete item", Icon = ArcIcons.Trash2, Shortcut = "⌘⌫", IsDestructive = true },
    ];

    private readonly Ref<Element> _menuRef = new();
    private readonly State<bool> _isOpen = new(true);
    private readonly State<int> _activeIndex = new(0);
    private readonly State<double> _highlightY = new(0.0);
    private readonly State<float> _pointerX = new(0.5f);
    private readonly State<string?> _lastCommand = new((string?)null);

    private double _hyVal;
    private double _hyVel;
    private double _hyTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<GlassMenuItem>? Items { get; set; }
    public bool IsInline { get; set; } = true;
    public string TriggerLabel { get; set; } = "Actions";
    public Action<GlassMenuItem>? OnItemInvoked { get; set; }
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
        bool open = IsInline || _isOpen.Value;
        int active = _activeIndex.Value;
        double highlightY = _highlightY.Value;
        float ptrX = _pointerX.Value;
        string? lastCmd = _lastCommand.Value;
        var tokens = ArcThemeManager.Tokens;

        // Pre-compute row Y offsets so the glass highlight aligns cleanly
        const float pad = 6f;
        const float rowH = 36f;
        const float sepH = 9f;
        const float menuW = 244f;

        var rowOffsets = new float[items.Count];
        float curY = pad;
        for (int i = 0; i < items.Count; i++)
        {
            rowOffsets[i] = curY;
            curY += items[i].IsSeparator ? sepH : rowH;
        }
        float menuH = curY + pad;

        var containerChildren = new NodeList(3);

        if (!IsInline)
        {
            var trigger = new UIButton
            {
                Class = "arc-special-glass inline-flex h-9 items-center gap-2 rounded-pill px-3.5 text-xs font-semibold text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => _isOpen.Value = !_isOpen.Peek(),
                Children =
                [
                    new UIText(TriggerLabel),
                    ArcSpecialParts.Glyph(ArcIcons.ChevronDown, "size-3.5 pointer-events-none"),
                ],
            };
            trigger.Attributes["type"] = "button";
            trigger.Attributes["aria-expanded"] = open ? "true" : "false";
            trigger.Attributes["data-slot"] = "arc-glass-menu-trigger";
            containerChildren.Add(trigger);
        }

        if (open)
        {
            bool activeValid = active >= 0 && active < items.Count && !items[active].IsSeparator;
            bool activeDanger = activeValid && items[active].IsDestructive;
            float drawY = activeValid ? (float)highlightY : -100f;

            var glassBackdrop = new PaintSurface((dc, rect) => PaintGlassMenu(dc, rect, drawY, rowH, pad, ptrX, activeValid, activeDanger, tokens))
            {
                Width = menuW,
                Height = menuH,
                Class = "absolute inset-0 block pointer-events-none",
            };

            var list = new Div
            {
                Class = "relative z-10 flex flex-col",
                Style = FormattableString.Invariant($"padding: {pad:0.##}px;"),
            };

            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var item = items[i];
                if (item.IsSeparator)
                {
                    var sep = new Div
                    {
                        Style = FormattableString.Invariant($"height: {sepH:0.##}px;"),
                        Class = "flex items-center px-2",
                        Children = [new Div { Class = "h-px w-full bg-border-subtle" }],
                    };
                    sep.Attributes["data-slot"] = "arc-glass-menu-separator";
                    list.Children.Add(sep);
                    continue;
                }

                bool isHighlighted = i == active;
                var left = new NodeList(2);
                if (item.Icon is not null)
                {
                    left.Add(ArcSpecialParts.Glyph(item.Icon, "size-4 shrink-0 pointer-events-none"));
                }
                left.Add(new UIText(item.Label) { Class = "text-xs font-medium truncate" });

                var rowChildren = new NodeList(2);
                rowChildren.Add(new Div { Class = "flex items-center gap-2.5 min-w-0", Children = left });
                if (!string.IsNullOrEmpty(item.Shortcut))
                {
                    rowChildren.Add(new UIText(item.Shortcut) { Class = "text-[11px] text-muted font-mono shrink-0" });
                }

                var btn = new UIButton
                {
                    Disabled = !item.IsEnabled,
                    Style = FormattableString.Invariant($"height: {rowH:0.##}px;"),
                    Class = ArcSpecialParts.Cn(
                        "flex w-full items-center justify-between gap-2 rounded-control px-2.5 transition-colors cursor-pointer outline-none disabled:opacity-40",
                        item.IsDestructive
                            ? "text-danger"
                            : isHighlighted ? "text-foreground" : "text-secondary"),
                    OnPointerEnter = _ => SetActive(idx, rowOffsets[idx]),
                    OnClick = _ => InvokeItem(item),
                    Children = rowChildren,
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["role"] = "menuitem";
                btn.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
                btn.Attributes["data-slot"] = "arc-glass-menu-item";
                list.Children.Add(btn);
            }

            var menuSurface = new Div
            {
                Ref = _menuRef,
                TabIndex = 0,
                Style = FormattableString.Invariant($"width: {menuW:0.##}px; height: {menuH:0.##}px;"),
                Class = "arc-special-glass relative overflow-hidden rounded-panel shadow-floating select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerMove = HandlePointerMove,
                OnKeyDown = e => HandleKeyDown(e, items, rowOffsets),
                Children = [glassBackdrop, list],
            };
            menuSurface.Attributes["role"] = "menu";
            menuSurface.Attributes["data-slot"] = "arc-glass-menu-surface";
            containerChildren.Add(menuSurface);
        }

        if (!string.IsNullOrEmpty(lastCmd))
        {
            containerChildren.Add(new UIText("Invoked: " + lastCmd) { Class = "text-[11px] text-muted px-2" });
        }

        return ArcSpecialParts.Style(
            new Div { Class = "inline-flex flex-col gap-1.5", Children = containerChildren },
            "arc-glass-menu",
            "relative inline-flex flex-col",
            Class,
            Rest);
    }

    private void SetActive(int idx, float y)
    {
        _activeIndex.Value = idx;
        _hyTarget = y;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null)
        {
            _hyVal = y;
            _hyVel = 0;
            _highlightY.Value = y;
            return;
        }
        ScheduleTick();
    }

    private void InvokeItem(GlassMenuItem item)
    {
        if (!item.IsEnabled || item.IsSeparator) return;
        _lastCommand.Value = item.Label;
        OnItemInvoked?.Invoke(item);
        if (!IsInline) _isOpen.Value = false;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_menuRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return;
        _pointerX.Value = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0f, 1f);
    }

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<GlassMenuItem> items, float[] rowOffsets)
    {
        int cur = _activeIndex.Peek();
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && !IsInline)
        {
            e.PreventDefault();
            _isOpen.Value = false;
            return;
        }
        if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int dir = string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ? 1 : -1;
            int next = cur;
            for (int step = 0; step < items.Count; step++)
            {
                next = (next + dir + items.Count) % items.Count;
                if (!items[next].IsSeparator && items[next].IsEnabled)
                {
                    SetActive(next, rowOffsets[next]);
                    return;
                }
            }
        }
        else if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) && cur >= 0 && cur < items.Count)
        {
            e.PreventDefault();
            InvokeItem(items[cur]);
        }
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _hyVal, ref _hyVel, _hyTarget, 1.0 / 60.0, ArcMotionPresets.Snappy);
            _highlightY.Value = _hyVal;
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private static void PaintGlassMenu(
        DrawingContext dc,
        Rect rect,
        float highlightY,
        float rowH,
        float pad,
        float ptrX,
        bool showHighlight,
        bool isDanger,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        float radius = (float)Math.Clamp(tokens.RadiusPanel, 12.0, 24.0);
        var panelRR = new RoundRect(rect, radius);

        var bg = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.IsDark ? 0.68f : 0.82f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Surface, tokens.IsDark ? 0.56f : 0.74f)),
            ]);
        dc.FillRoundRect(panelRR, new Paint(bg));

        if (showHighlight && highlightY >= 0f)
        {
            var rowRect = new Rect(pad, highlightY, rect.Width - pad * 2f, rowH);
            float rowR = 10f;
            Color tint = isDanger ? tokens.Danger : tokens.Foreground;
            dc.FillRoundRect(new RoundRect(rowRect, rowR), ArcSpecialParts.WithAlpha(tint, tokens.IsDark ? 0.14f : 0.08f));

            float gx = rowRect.Left + ptrX * rowRect.Width;
            var glow = new RadialGradientBrush(
                new Point(gx, rowRect.Center.Y),
                rowRect.Width * 0.45f,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(isDanger ? tokens.Danger : new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.18f : 0.45f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(tint, 0f)),
                ]);
            dc.FillRoundRect(new RoundRect(rowRect, rowR), new Paint(glow));
            dc.StrokeRoundRect(new RoundRect(rowRect.Inflate(-0.5f), rowR), ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.22f : 0.65f), new Stroke(1f));
        }

        // 1px glass edge bevel
        var rim = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(new Color(1f, 1f, 1f, 1f), tokens.IsDark ? 0.35f : 0.8f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.35f)),
            ]);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), radius), new Paint(rim), new Stroke(1f));
    }
}
