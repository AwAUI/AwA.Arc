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
/// Frosted glass command menu: a brighter specular glass highlight glides smoothly on a spring from row to row
/// with an inner pointer glow, directional 1px rim bevel, and zero DOM rebuilds during motion.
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

    private const float MenuPad = 6f;
    private const float RowH = 36f;
    private const float SepH = 9f;
    private const float MenuW = 248f;

    private readonly Ref<Element> _menuRef = new();
    private readonly Ref<Element> _backdropRef = new();
    private readonly State<bool> _isOpen = new(true);
    private readonly State<int> _activeIndex = new(0);
    private readonly State<string?> _lastCommand = new((string?)null);

    private double _hyVal = MenuPad;
    private double _hyVel;
    private double _hyTarget = MenuPad;
    private float _ptrX = 0.5f;
    private float _ptrY = 0.2f;
    private double _sheenAlpha;
    private double _sheenAlphaTarget;
    private bool _activeValid = true;
    private bool _activeDanger;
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
        string? lastCmd = _lastCommand.Value;

        var rowOffsets = new float[items.Count];
        float curY = MenuPad;
        for (int i = 0; i < items.Count; i++)
        {
            rowOffsets[i] = curY;
            curY += items[i].IsSeparator ? SepH : RowH;
        }
        float menuH = curY + MenuPad;

        _activeValid = active >= 0 && active < items.Count && !items[active].IsSeparator;
        _activeDanger = _activeValid && items[active].IsDestructive;
        if (_activeValid && Math.Abs(_hyTarget - rowOffsets[active]) > 0.5 && _animTimer is null)
        {
            _hyVal = rowOffsets[active];
            _hyTarget = rowOffsets[active];
        }

        var containerChildren = new NodeList(3);

        if (!IsInline)
        {
            var trigger = new UIButton
            {
                Class = "arc-special-glass inline-flex h-9 items-center gap-2 rounded-pill border border-border/50 px-3.5 text-xs font-semibold text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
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
            var glassBackdrop = new DrawingSurface(ctx =>
                PaintGlassMenu(ctx.DrawingContext, ctx.ContentBox, _activeValid ? (float)_hyVal : -100f, RowH, MenuPad, _ptrX, _ptrY, (float)_sheenAlpha, _activeValid, _activeDanger, ArcThemeManager.Tokens))
            {
                Ref = _backdropRef,
                Width = MenuW,
                Height = menuH,
                Class = "absolute inset-0 block pointer-events-none",
            };

            var list = new Div
            {
                Class = "relative z-10 flex flex-col",
                Style = FormattableString.Invariant($"padding: {MenuPad:0.##}px;"),
            };

            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var item = items[i];
                if (item.IsSeparator)
                {
                    var sep = new Div
                    {
                        Style = FormattableString.Invariant($"height: {SepH:0.##}px;"),
                        Class = "flex items-center px-2",
                        Children = [new Div { Class = "h-px w-full bg-border-subtle/80" }],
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
                    Style = FormattableString.Invariant($"height: {RowH:0.##}px;"),
                    Class = ArcSpecialParts.Cn(
                        "flex w-full items-center justify-between gap-2 rounded-control px-2.5 transition-colors cursor-pointer outline-none disabled:opacity-40",
                        item.IsDestructive
                            ? "text-danger"
                            : isHighlighted ? "text-foreground" : "text-secondary"),
                    OnPointerEnter = _ => SetActive(idx, rowOffsets[idx], item.IsDestructive),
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
                Style = FormattableString.Invariant($"width: {MenuW:0.##}px; height: {menuH:0.##}px;"),
                Class = "arc-special-glass relative overflow-hidden rounded-panel shadow-floating select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerEnter = e => { _sheenAlphaTarget = 1.0; HandlePointerMove(e); EnsureAnim(); },
                OnPointerMove = HandlePointerMove,
                OnPointerLeave = _ => { _sheenAlphaTarget = 0.0; EnsureAnim(); },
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

    private void SetActive(int idx, float y, bool isDestructive)
    {
        _activeValid = true;
        _activeDanger = isDestructive;
        _hyTarget = y;
        if (_activeIndex.Peek() != idx)
        {
            _activeIndex.Value = idx;
        }
        EnsureAnim();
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
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        _ptrX = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0f, 1f);
        _ptrY = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0f, 1f);
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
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
                    SetActive(next, rowOffsets[next], items[next].IsDestructive);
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

    private void EnsureAnim()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _hyVal = _hyTarget;
            _hyVel = 0;
            _sheenAlpha = _sheenAlphaTarget;
            (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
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
            bool moving = ArcSpecialParts.StepSpring(ref _hyVal, ref _hyVel, _hyTarget, dt, ArcMotionPresets.Snappy);
            double da = _sheenAlphaTarget - _sheenAlpha;
            bool fading = Math.Abs(da) > 0.005;
            if (fading) _sheenAlpha += da * Math.Min(1.0, dt * 11.0);
            else _sheenAlpha = _sheenAlphaTarget;

            (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (moving || fading) ScheduleTick();
        });
    }

    private static void PaintGlassMenu(
        DrawingContext dc,
        Rect rect,
        float highlightY,
        float rowH,
        float pad,
        float ptrX,
        float ptrY,
        float sheenAlpha,
        bool showHighlight,
        bool isDanger,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        float radius = (float)Math.Clamp(tokens.RadiusPanel, 12.0, 24.0);

        GlassOpticalPainter.PaintPane(dc, rect, radius, new Point(ptrX, ptrY), sheenAlpha, 0.72f, tokens);

        if (showHighlight && highlightY >= 0f)
        {
            var rowRect = new Rect(pad, highlightY, rect.Width - pad * 2f, rowH);
            GlassOpticalPainter.PaintLensPill(dc, rowRect, 10f, tokens, isDanger, ptrX);
        }
    }
}
