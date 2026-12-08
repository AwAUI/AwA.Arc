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

/// <summary>One tool slot or expandable tool group inside <see cref="ToolDock"/>.</summary>
public sealed class ToolDockItem
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public int Badge { get; set; }
    public IReadOnlyList<ToolDockItem> Members { get; set; } = Array.Empty<ToolDockItem>();
    public bool IsGroup => Members.Count > 0;
}

/// <summary>
/// Floating canvas tool dock with a spring-gliding selection tint, floating tooltip labels with key hints,
/// expandable group trays, notification badges, and optional slot reordering.
/// </summary>
public sealed partial class ToolDock : Component
{
    private static readonly IReadOnlyList<ToolDockItem> s_defaultItems =
    [
        new ToolDockItem { Value = "select", Label = "Move", Glyph = ArcIcons.Move, Shortcut = "V" },
        new ToolDockItem
        {
            Value = "draw",
            Label = "Draw",
            Glyph = ArcIcons.PenLine,
            Members =
            [
                new ToolDockItem { Value = "pen", Label = "Pen", Glyph = ArcIcons.PenLine, Shortcut = "P" },
                new ToolDockItem { Value = "eraser", Label = "Eraser", Glyph = ArcIcons.Eraser, Shortcut = "E" },
                new ToolDockItem { Value = "palette", Label = "Fill", Glyph = ArcIcons.Palette, Shortcut = "F" },
            ],
        },
        new ToolDockItem { Value = "grid", Label = "Layout", Glyph = ArcIcons.LayoutGrid, Shortcut = "G" },
        new ToolDockItem { Value = "layers", Label = "Layers", Glyph = ArcIcons.Layers, Shortcut = "L", Badge = 2 },
        new ToolDockItem { Value = "ai", Label = "Assist", Glyph = ArcIcons.Sparkles, Shortcut = "A" },
    ];

    private readonly State<string> _selectedValue = new("select");
    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<int> _openGroupIndex = new(-1);
    private readonly State<int> _orderTick = new(0);
    private readonly Ref<Element> _tintRef = new();
    private readonly Dictionary<string, string> _groupLastMember = new(StringComparer.Ordinal);
    private List<ToolDockItem>? _ordered;

    private double _tintVal;
    private double _tintVel;
    private double _tintTarget;
    private IDisposable? _animTimer;

    public IReadOnlyList<ToolDockItem>? Items { get; set; }
    public string? SelectedValue { get; set; }
    public bool CanReorder { get; set; } = true;
    public string Label { get; set; } = "Tool dock";
    public Action<ToolDockItem>? OnSelect { get; set; }
    public Action<int, int>? OnReorder { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    protected override Node Build()
    {
        _ = _orderTick.Value;
        var source = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        if (_ordered is null || _ordered.Count != source.Count)
        {
            _ordered = [.. source];
        }

        string selectedVal = SelectedValue ?? _selectedValue.Value;
        int hovered = _hoveredIndex.Value;
        int openGroup = _openGroupIndex.Value;

        int selectedSlot = FindSelectedSlot(_ordered, selectedVal);
        if (selectedSlot < 0) selectedSlot = 0;

        const float slotSize = 44f;
        const float gap = 6f;
        const float pad = 6f;
        float dockW = _ordered.Count * slotSize + Math.Max(0, _ordered.Count - 1) * gap + pad * 2f;
        float dockH = slotSize + pad * 2f;

        var tintSurface = new DrawingSurface(PaintTintSurface)
        {
            Ref = _tintRef,
            Width = dockW,
            Height = dockH,
            Class = "absolute inset-0 block pointer-events-none",
            Style = FormattableString.Invariant($"width: {dockW:0.##}px; height: {dockH:0.##}px;"),
        };

        var slotRow = new Div
        {
            Class = "relative z-10 flex items-center",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px;"),
        };

        for (int i = 0; i < _ordered.Count; i++)
        {
            int idx = i;
            var item = _ordered[i];
            ToolDockItem shown = ResolveShownItem(item, selectedVal);
            bool isSelected = i == selectedSlot;
            bool isTrayOpen = openGroup == i && item.IsGroup;

            var inner = new NodeList(3);
            inner.Add(ArcSpecialParts.Glyph(shown.Glyph ?? ArcIcons.Sparkles, "size-5 pointer-events-none"));

            if (item.IsGroup)
            {
                inner.Add(new Div
                {
                    Class = "absolute right-1.5 bottom-1.5 size-1.5 rounded-pill bg-muted/80 pointer-events-none",
                });
            }

            if (item.Badge > 0)
            {
                inner.Add(new Div
                {
                    Class = "absolute -top-1 -right-1 flex min-w-[18px] h-[18px] items-center justify-center rounded-pill bg-accent px-1 text-[10px] font-semibold text-accent-foreground shadow-resting pointer-events-none",
                    Children = [new UIText(item.Badge.ToString(CultureInfo.InvariantCulture))],
                });
            }

            var btn = new UIButton
            {
                Style = FormattableString.Invariant($"width: {slotSize:0.##}px; height: {slotSize:0.##}px;"),
                Class = ArcSpecialParts.Cn(
                    "relative flex items-center justify-center rounded-control transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected ? "text-accent" : "text-secondary hover:text-foreground"),
                OnPointerEnter = _ => _hoveredIndex.Value = idx,
                OnPointerLeave = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnClick = _ => ActivateSlot(idx, item, selectedVal),
                Children = inner,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = shown.Label;
            btn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-tool-dock-slot";

            var cellChildren = new NodeList(3);

            if (isTrayOpen)
            {
                cellChildren.Add(BuildTray(idx, item, selectedVal));
            }
            else if (hovered == i)
            {
                string tipText = item.IsGroup ? FormattableString.Invariant($"{item.Label}: {shown.Label}") : shown.Label;
                var tipChildren = new NodeList(2);
                tipChildren.Add(new UIText(tipText) { Class = "text-[11px] font-medium text-foreground whitespace-nowrap" });
                if (!string.IsNullOrEmpty(shown.Shortcut))
                {
                    tipChildren.Add(new UIText(shown.Shortcut)
                    {
                        Class = "rounded border border-border bg-surface px-1 text-[10px] font-mono text-muted",
                    });
                }
                var tip = new Div
                {
                    Class = "absolute -top-9 left-1/2 -translate-x-1/2 inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-0.5 shadow-raised pointer-events-none",
                    Children = tipChildren,
                };
                tip.Attributes["data-slot"] = "arc-tool-dock-tooltip";
                cellChildren.Add(tip);
            }

            cellChildren.Add(btn);
            slotRow.Children.Add(new Div { Class = "relative flex items-center justify-center", Children = cellChildren });
        }

        var dockChildren = new NodeList(2);
        dockChildren.Add(new Div
        {
            Style = FormattableString.Invariant($"width: {dockW:0.##}px; height: {dockH:0.##}px; padding: {pad:0.##}px;"),
            Class = "relative inline-flex items-center rounded-panel border border-border-strong bg-surface-raised shadow-floating",
            Children = [tintSurface, slotRow],
        });

        if (CanReorder && _ordered.Count > 1)
        {
            var reorderRow = new Div
            {
                Class = "flex items-center justify-center gap-2 text-[11px] text-muted",
                Children =
                [
                    BuildMiniReorderBtn(ArcIcons.ChevronLeft, "Move tool left", selectedSlot > 0, () => MoveSlot(selectedSlot, -1)),
                    new UIText("Reorder active tool"),
                    BuildMiniReorderBtn(ArcIcons.ChevronRight, "Move tool right", selectedSlot < _ordered.Count - 1, () => MoveSlot(selectedSlot, 1)),
                ],
            };
            dockChildren.Add(reorderRow);
        }

        var root = new Div
        {
            Class = "inline-flex flex-col items-center gap-2 pt-12 select-none",
            OnKeyDown = e => HandleKeyDown(e, selectedSlot),
            Children = dockChildren,
        };
        root.Attributes["aria-label"] = Label;

        return ArcSpecialParts.Style(root, "arc-tool-dock", "relative inline-flex", Class, Rest);
    }

    private Node BuildTray(int groupIdx, ToolDockItem group, string selectedVal)
    {
        var tray = new Div
        {
            Class = "absolute -top-14 left-1/2 -translate-x-1/2 z-20 flex items-center gap-1 rounded-panel border border-border-strong bg-surface-raised p-1.5 shadow-floating",
        };
        tray.Attributes["data-slot"] = "arc-tool-dock-tray";

        for (int i = 0; i < group.Members.Count; i++)
        {
            var m = group.Members[i];
            bool active = string.Equals(m.Value, selectedVal, StringComparison.Ordinal);
            var mBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-center gap-1.5 rounded-control px-2.5 py-1.5 text-xs font-medium whitespace-nowrap transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-accent text-accent-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _groupLastMember[group.Value] = m.Value;
                    _selectedValue.Value = m.Value;
                    _openGroupIndex.Value = -1;
                    StartTintSpring(groupIdx);
                    OnSelect?.Invoke(m);
                },
                Children =
                [
                    ArcSpecialParts.Glyph(m.Glyph ?? ArcIcons.Sparkles, "size-3.5 pointer-events-none"),
                    new UIText(m.Label),
                ],
            };
            mBtn.Attributes["type"] = "button";
            mBtn.Attributes["data-slot"] = "arc-tool-dock-member";
            tray.Children.Add(mBtn);
        }

        return tray;
    }

    private static UIButton BuildMiniReorderBtn(SvgDocument icon, string ariaLabel, bool enabled, Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = "flex size-6 items-center justify-center rounded-pill border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }

    private void ActivateSlot(int idx, ToolDockItem item, string selectedVal)
    {
        if (item.IsGroup)
        {
            bool opening = _openGroupIndex.Peek() != idx;
            _openGroupIndex.Value = opening ? idx : -1;
            var shown = ResolveShownItem(item, selectedVal);
            _selectedValue.Value = shown.Value;
            StartTintSpring(idx);
            OnSelect?.Invoke(shown);
        }
        else
        {
            _openGroupIndex.Value = -1;
            _selectedValue.Value = item.Value;
            StartTintSpring(idx);
            OnSelect?.Invoke(item);
        }
    }

    private void MoveSlot(int index, int delta)
    {
        if (_ordered is null) return;
        int next = index + delta;
        if (next < 0 || next >= _ordered.Count) return;
        (_ordered[index], _ordered[next]) = (_ordered[next], _ordered[index]);
        _openGroupIndex.Value = -1;
        _orderTick.Update(v => v + 1);
        StartTintSpring(next);
        OnReorder?.Invoke(index, next);
    }

    private void HandleKeyDown(KeyEvent e, int selectedSlot)
    {
        if (_ordered is null || _ordered.Count == 0) return;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _openGroupIndex.Peek() >= 0)
        {
            e.PreventDefault();
            _openGroupIndex.Value = -1;
            return;
        }
        int? target = e.Key switch
        {
            "ArrowLeft" => (selectedSlot - 1 + _ordered.Count) % _ordered.Count,
            "ArrowRight" => (selectedSlot + 1) % _ordered.Count,
            _ => null,
        };
        if (target.HasValue)
        {
            e.PreventDefault();
            var item = _ordered[target.Value];
            var shown = ResolveShownItem(item, SelectedValue ?? _selectedValue.Peek());
            _selectedValue.Value = shown.Value;
            _openGroupIndex.Value = -1;
            StartTintSpring(target.Value);
            OnSelect?.Invoke(shown);
        }
    }

    private ToolDockItem ResolveShownItem(ToolDockItem item, string selectedVal)
    {
        if (!item.IsGroup) return item;
        for (int i = 0; i < item.Members.Count; i++)
        {
            if (string.Equals(item.Members[i].Value, selectedVal, StringComparison.Ordinal))
            {
                _groupLastMember[item.Value] = selectedVal;
                return item.Members[i];
            }
        }
        if (_groupLastMember.TryGetValue(item.Value, out var lastVal))
        {
            for (int i = 0; i < item.Members.Count; i++)
            {
                if (string.Equals(item.Members[i].Value, lastVal, StringComparison.Ordinal))
                {
                    return item.Members[i];
                }
            }
        }
        return item.Members[0];
    }

    private static int FindSelectedSlot(List<ToolDockItem> items, string selectedVal)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Value, selectedVal, StringComparison.Ordinal)) return i;
            if (items[i].IsGroup)
            {
                for (int m = 0; m < items[i].Members.Count; m++)
                {
                    if (string.Equals(items[i].Members[m].Value, selectedVal, StringComparison.Ordinal)) return i;
                }
            }
        }
        return -1;
    }

    private void InvalidateTint() => (_tintRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartTintSpring(double target)
    {
        _tintTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _tintVal = target;
            _tintVel = 0;
            InvalidateTint();
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _tintVal, ref _tintVel, _tintTarget, 1.0 / 60.0, ArcMotionPresets.Snappy);
            InvalidateTint();
            if (moving) ScheduleTick();
            else _animTimer = null;
        });
    }

    private void PaintTintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintTint(ctx.DrawingContext, ctx.ContentBox, _tintVal, 44f, 6f, 6f, ArcThemeManager.Tokens);
    }

    private static void PaintTint(DrawingContext dc, Rect rect, double slotPos, float slotSize, float gap, float pad, ArcDesignTokens tokens)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        float x = pad + (float)slotPos * (slotSize + gap);
        var r = new Rect(x, pad, slotSize, slotSize);
        dc.FillRoundRect(new RoundRect(r, 12f), ArcSpecialParts.WithAlpha(tokens.Accent, tokens.IsDark ? 0.22f : 0.14f));
        dc.StrokeRoundRect(new RoundRect(r.Inflate(-0.5f), 12f), ArcSpecialParts.WithAlpha(tokens.Accent, 0.35f), new Stroke(1f));
    }
}
