using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Command slice inside a <see cref="RadialMenu"/>.</summary>
public sealed record RadialMenuItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    bool Disabled = false,
    bool Danger = false,
    Action? OnInvoke = null);

/// <summary>
/// Circular pie / radial command menu arranging items evenly around a central hub
/// with a self-drawn sector plate, active slice highlighting, and keyboard navigation.
/// </summary>
public sealed partial class RadialMenu : Component
{
    private readonly ControllableState<bool> _open = new();
    private readonly State<int> _hoveredIndex = new(-1);

    /// <summary>Radial command slices arranged clockwise starting from top (-90°).</summary>
    public IReadOnlyList<RadialMenuItem> Items { get; set; } = Array.Empty<RadialMenuItem>();

    /// <summary>Controlled open state of the radial ring.</summary>
    public bool? Open { get; set; }

    /// <summary>Initial uncontrolled open state (default true so standalone rings preview cleanly).</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Invoked when open state changes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Invoked when any radial slice is selected.</summary>
    public Action<RadialMenuItem>? OnItemSelected { get; set; }

    /// <summary>Outer radius of the radial ring in logical pixels (default 104).</summary>
    public float Radius { get; set; } = 104f;

    /// <summary>Optional center hub label shown when no slice is hovered.</summary>
    public string CenterLabel { get; set; } = "Menu";

    /// <summary>Closes the ring automatically after choosing a slice (default false).</summary>
    public bool CloseOnSelect { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<RadialMenuItem>();
        int count = items.Count;
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        int activeIdx = _hoveredIndex.Value;
        if (activeIdx >= count) activeIdx = -1;

        var tokens = ArcThemeManager.Tokens;
        float radius = Math.Clamp(Radius, 68f, 160f);
        float innerRadius = radius * 0.36f;
        float diameter = radius * 2f + 24f;
        float center = diameter * 0.5f;

        Color ringFill = tokens.SurfaceRaised;
        Color ringBorder = tokens.Border;
        Color sliceHighlight = tokens.AccentSubtle;
        Color sliceAccent = tokens.Accent;
        Color dangerBg = tokens.DangerSubtle;

        var stageChildren = new NodeList(count + 2);

        if (isOpen && count > 0)
        {
            var plate = new PaintSurface((dc, bounds) =>
                DrawRadialPlate(dc, bounds, radius, innerRadius, count, activeIdx, items, ringFill, ringBorder, sliceHighlight, sliceAccent, dangerBg))
            {
                Width = diameter,
                Height = diameter,
                Class = "pointer-events-none block",
                Style = FormattableString.Invariant($"width: {diameter:0.##}px; height: {diameter:0.##}px;"),
            };
            plate.Attributes["data-slot"] = "arc-radial-menu-plate";
            stageChildren.Add(plate);

            float itemOrbit = (radius + innerRadius) * 0.5f;
            float sectorStep = (MathF.PI * 2f) / count;

            for (int i = 0; i < count; i++)
            {
                var item = items[i];
                int idx = i;
                float angle = -MathF.PI * 0.5f + i * sectorStep;
                float x = center + MathF.Cos(angle) * itemOrbit;
                float y = center + MathF.Sin(angle) * itemOrbit;
                bool isActive = idx == activeIdx;

                var btnChildren = new NodeList(2);
                if (item.Icon is not null)
                {
                    btnChildren.Add(ArcParts.Glyph(
                        item.Icon,
                        ArcParts.Cn(
                            "size-4 shrink-0 pointer-events-none",
                            item.Danger ? "text-danger" : isActive ? "text-accent" : "text-foreground")));
                }
                btnChildren.Add(new UIText(item.Label)
                {
                    Class = ArcParts.Cn(
                        "max-w-[64px] truncate text-[10px] font-medium",
                        item.Danger ? "text-danger" : isActive ? "text-accent" : "text-secondary"),
                });

                var sliceBtn = new UIButton
                {
                    Key = item.Id,
                    Role = Role.MenuItem,
                    Disabled = item.Disabled,
                    Class = "absolute flex size-14 -translate-x-1/2 -translate-y-1/2 flex-col items-center justify-center gap-0.5 rounded-pill transition-transform outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer disabled:opacity-40",
                    Style = FormattableString.Invariant($"left: {x:0.##}px; top: {y:0.##}px;"),
                    OnPointerEnter = _ => _hoveredIndex.Value = idx,
                    OnPointerLeave = _ =>
                    {
                        if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                    },
                    OnClick = _ =>
                    {
                        item.OnInvoke?.Invoke();
                        OnItemSelected?.Invoke(item);
                        if (CloseOnSelect) _open.Set(false);
                    },
                    Children = btnChildren,
                };
                sliceBtn.Attributes["type"] = "button";
                sliceBtn.Attributes["aria-label"] = item.Label;
                sliceBtn.Attributes["data-slot"] = "arc-radial-menu-item";
                sliceBtn.Attributes["data-item-id"] = item.Id;
                stageChildren.Add(sliceBtn);
            }
        }

        string hubText = isOpen && activeIdx >= 0 && activeIdx < count
            ? items[activeIdx].Label
            : CenterLabel;

        var hubBtn = new UIButton
        {
            Class = ArcParts.Cn(
                "absolute left-1/2 top-1/2 flex -translate-x-1/2 -translate-y-1/2 flex-col items-center justify-center rounded-pill border border-border bg-surface text-foreground shadow-floating hover:bg-surface-muted arc-press-96 transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"),
            Style = FormattableString.Invariant($"width: {innerRadius * 1.85f:0.##}px; height: {innerRadius * 1.85f:0.##}px;"),
            OnClick = _ => _open.Set(!isOpen),
            Children =
            [
                ArcParts.Glyph(isOpen ? ArcIcons.X : ArcIcons.Menu, "size-4 text-secondary pointer-events-none"),
                new UIText(hubText) { Class = "mt-0.5 max-w-[58px] truncate text-[10px] font-semibold text-foreground" },
            ],
        };
        hubBtn.Attributes["type"] = "button";
        hubBtn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        hubBtn.Attributes["aria-label"] = isOpen ? "Close radial menu" : "Open radial menu";
        hubBtn.Attributes["data-slot"] = "arc-radial-menu-hub";
        stageChildren.Add(hubBtn);

        var stage = new Div
        {
            Role = Role.Menu,
            TabIndex = 0,
            Class = "relative inline-flex items-center justify-center outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
            Style = FormattableString.Invariant($"width: {diameter:0.##}px; height: {diameter:0.##}px;"),
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && isOpen)
                {
                    e.PreventDefault();
                    _open.Set(false);
                }
                else if (e.Key is "ArrowRight" or "ArrowDown" && isOpen && count > 0)
                {
                    e.PreventDefault();
                    _hoveredIndex.Value = (_hoveredIndex.Peek() + 1) % count;
                }
                else if (e.Key is "ArrowLeft" or "ArrowUp" && isOpen && count > 0)
                {
                    e.PreventDefault();
                    int cur = _hoveredIndex.Peek();
                    _hoveredIndex.Value = cur <= 0 ? count - 1 : cur - 1;
                }
                else if (e.Key == "Enter" && isOpen && activeIdx >= 0 && activeIdx < count && !items[activeIdx].Disabled)
                {
                    e.PreventDefault();
                    var item = items[activeIdx];
                    item.OnInvoke?.Invoke();
                    OnItemSelected?.Invoke(item);
                    if (CloseOnSelect) _open.Set(false);
                }
            },
            Children = stageChildren,
        };
        stage.Attributes["data-open"] = isOpen ? "true" : "false";
        stage.Attributes["data-active-index"] = activeIdx.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(stage, "arc-radial-menu", "inline-flex items-center justify-center", Class, Rest);
    }

    private static void DrawRadialPlate(
        DrawingContext dc,
        Rect bounds,
        float outerR,
        float innerR,
        int count,
        int activeIdx,
        IReadOnlyList<RadialMenuItem> items,
        Color ringFill,
        Color ringBorder,
        Color sliceHighlight,
        Color sliceAccent,
        Color dangerBg)
    {
        var center = bounds.Center;
        dc.FillCircle(center, outerR, ringFill);

        float sectorStep = (MathF.PI * 2f) / count;
        if (activeIdx >= 0 && activeIdx < count)
        {
            float startA = -MathF.PI * 0.5f + activeIdx * sectorStep - sectorStep * 0.5f;
            var pb = new PathBuilder();
            pb.MoveTo(center.X + MathF.Cos(startA) * innerR, center.Y + MathF.Sin(startA) * innerR);
            pb.AddArc(center, outerR, outerR, startA, sectorStep);
            float endA = startA + sectorStep;
            pb.LineTo(center.X + MathF.Cos(endA) * innerR, center.Y + MathF.Sin(endA) * innerR);
            pb.AddArc(center, innerR, innerR, endA, -sectorStep);
            pb.Close();
            dc.FillPath(pb.ToPath(), items[activeIdx].Danger ? dangerBg : sliceHighlight);

            var accentArc = new PathBuilder();
            accentArc.AddArc(center, outerR - 1.5f, outerR - 1.5f, startA, sectorStep);
            dc.StrokePath(accentArc.ToPath(), sliceAccent, new Stroke(2.5f, StrokeCap.Round, StrokeJoin.Round));
        }

        // Divider spokes
        var spokeStroke = new Stroke(1f);
        for (int i = 0; i < count; i++)
        {
            float a = -MathF.PI * 0.5f + i * sectorStep - sectorStep * 0.5f;
            var p0 = new Point(center.X + MathF.Cos(a) * innerR, center.Y + MathF.Sin(a) * innerR);
            var p1 = new Point(center.X + MathF.Cos(a) * outerR, center.Y + MathF.Sin(a) * outerR);
            dc.DrawLine(p0, p1, ringBorder, spokeStroke);
        }

        dc.StrokeRoundRect(
            new RoundRect(new Rect(center.X - outerR, center.Y - outerR, outerR * 2f, outerR * 2f), outerR),
            ringBorder,
            new Stroke(1.25f));
    }
}
