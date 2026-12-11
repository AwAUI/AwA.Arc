using System;
using System.Globalization;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Overlay layer rendering drop target indicators during an active <see cref="DockDragSession"/>:
/// translucent drop preview ghost rectangle, 5-way compass drop targets (Center, Left, Right, Top, Bottom)
/// over the hovered group, and 4 root workspace edge targets (RootLeft, RootRight, RootTop, RootBottom).
/// </summary>
public sealed partial class DockIndicatorLayer : Component
{
    private const float ButtonSize = 34f;
    private const float ButtonGap = 4f;
    private const float EdgeInset = 10f;

    /// <summary>Active drag session driving preview and compass geometry.</summary>
    public DockDragSession? Session { get; set; }

    /// <summary>Change revision bumped whenever drag session coordinates update.</summary>
    public int Revision { get; set; }

    /// <summary>
    /// Optional reactive revision state subscribed only by this overlay so drag zone changes
    /// never rebuild the parent <see cref="DockLayout"/> workspace tree.
    /// </summary>
    public State<int>? ZoneRevision { get; set; }

    /// <summary>
    /// Optional ref attached to the floating drag ghost pill so pointer movement updates
    /// its GPU <c>transform</c> imperatively with zero VDOM rebuilds or layout passes.
    /// </summary>
    public Ref<Element>? GhostRef { get; set; }

    /// <summary>Optional callback invoked when pointer hovers a specific drop zone button.</summary>
    public Action<DockDropZone>? OnZoneHover { get; set; }

    /// <summary>Optional callback invoked when a drop zone button is clicked/released.</summary>
    public Action<DockDropZone>? OnZoneSelect { get; set; }

    /// <summary>Additional Tailwind classes merged onto the overlay root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = ZoneRevision?.Value;
        var session = Session;
        if (session is null || !session.IsActive || !session.HasPassedThreshold)
        {
            var empty = new Div { Class = "pointer-events-none absolute inset-0 z-40 hidden" };
            empty.Attributes["data-slot"] = "arc-dock-indicators";
            return empty;
        }

        var children = new NodeList(12);
        var activeZone = session.ComputedDropZone;
        var wsRect = session.WorkspaceRect;

        // 1. Translucent drop preview ghost rectangle
        if (session.PreviewRect is { IsEmpty: false } preview)
        {
            var previewEl = new Div
            {
                Key = "dock-preview",
                Class = "arc-dock-preview pointer-events-none absolute rounded-panel border-2 border-accent bg-accent/18 shadow-raised",
                Style = FormatRectStyle(preview),
            };
            previewEl.Attributes["data-slot"] = "arc-dock-preview";
            previewEl.Attributes["data-zone"] = activeZone.ToString();
            children.Add(previewEl);
        }

        // 2. 5-way compass centered over hovered group
        if (session.HoveredGroupRect is { IsEmpty: false } groupRect)
        {
            float cx = groupRect.X + groupRect.Width * 0.5f;
            float cy = groupRect.Y + groupRect.Height * 0.5f;
            float step = ButtonSize + ButtonGap;

            children.Add(BuildCompassButton(
                DockDropZone.Center, ArcDockParts.DockCenterGlyph, "Dock as tab",
                cx - ButtonSize * 0.5f, cy - ButtonSize * 0.5f,
                activeZone == DockDropZone.Center));
            children.Add(BuildCompassButton(
                DockDropZone.Left, ArcDockParts.DockLeftGlyph, "Split left",
                cx - ButtonSize * 0.5f - step, cy - ButtonSize * 0.5f,
                activeZone == DockDropZone.Left));
            children.Add(BuildCompassButton(
                DockDropZone.Right, ArcDockParts.DockRightGlyph, "Split right",
                cx - ButtonSize * 0.5f + step, cy - ButtonSize * 0.5f,
                activeZone == DockDropZone.Right));
            children.Add(BuildCompassButton(
                DockDropZone.Top, ArcDockParts.DockTopGlyph, "Split above",
                cx - ButtonSize * 0.5f, cy - ButtonSize * 0.5f - step,
                activeZone == DockDropZone.Top));
            children.Add(BuildCompassButton(
                DockDropZone.Bottom, ArcDockParts.DockBottomGlyph, "Split below",
                cx - ButtonSize * 0.5f, cy - ButtonSize * 0.5f + step,
                activeZone == DockDropZone.Bottom));
        }

        // 3. 4 root workspace edge indicators
        if (!wsRect.IsEmpty && wsRect.Width > ButtonSize * 3 && wsRect.Height > ButtonSize * 3)
        {
            float wcx = wsRect.X + wsRect.Width * 0.5f;
            float wcy = wsRect.Y + wsRect.Height * 0.5f;

            children.Add(BuildCompassButton(
                DockDropZone.RootLeft, ArcDockParts.DockLeftGlyph, "Dock to left edge",
                wsRect.X + EdgeInset, wcy - ButtonSize * 0.5f,
                activeZone == DockDropZone.RootLeft));
            children.Add(BuildCompassButton(
                DockDropZone.RootRight, ArcDockParts.DockRightGlyph, "Dock to right edge",
                wsRect.Right - EdgeInset - ButtonSize, wcy - ButtonSize * 0.5f,
                activeZone == DockDropZone.RootRight));
            children.Add(BuildCompassButton(
                DockDropZone.RootTop, ArcDockParts.DockTopGlyph, "Dock to top edge",
                wcx - ButtonSize * 0.5f, wsRect.Y + EdgeInset,
                activeZone == DockDropZone.RootTop));
            children.Add(BuildCompassButton(
                DockDropZone.RootBottom, ArcDockParts.DockBottomGlyph, "Dock to bottom edge",
                wcx - ButtonSize * 0.5f, wsRect.Bottom - EdgeInset - ButtonSize,
                activeZone == DockDropZone.RootBottom));
        }

        // 4. Dragged pane ghost pill near pointer (positioned via GPU transform for zero-layout 120fps tracking)
        if (session.DraggedPane is { } dragged)
        {
            var badge = new Div
            {
                Key = "dock-drag-ghost",
                Ref = GhostRef,
                Class = "pointer-events-none absolute top-0 left-0 flex items-center gap-1.5 rounded-control border border-border-strong bg-surface-raised/95 px-2.5 py-1 text-xs font-medium text-foreground shadow-floating",
                Style = FormattableString.Invariant($"transform: translate({session.CurrentPosition.X + 12f:0.#}px, {session.CurrentPosition.Y + 12f:0.#}px);"),
                Children =
                [
                    new UIText(session.IsGroupDrag ? $"{dragged.Title} (Group)" : dragged.Title),
                ],
            };
            badge.Attributes["data-slot"] = "arc-dock-ghost";
            children.Add(badge);
        }

        return ArcDockParts.Style(
            new Div { Children = children },
            "arc-dock-indicators",
            "pointer-events-none absolute inset-0 z-40 overflow-hidden",
            Class,
            Rest);
    }

    private Div BuildCompassButton(
        DockDropZone zone,
        SvgDocument glyph,
        string label,
        float x,
        float y,
        bool active)
    {
        var btn = new Div
        {
            Key = "compass-" + zone.ToString(),
            Class = ArcDockParts.Cn(
                "pointer-events-auto absolute flex items-center justify-center rounded-control border shadow-raised transition-colors cursor-pointer",
                active
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border-strong bg-surface-raised/95 text-foreground hover:border-accent hover:bg-accent-subtle"),
            Style = FormattableString.Invariant($"left: {x:0.#}px; top: {y:0.#}px; width: {ButtonSize:0.#}px; height: {ButtonSize:0.#}px;"),
            OnPointerEnter = _ => OnZoneHover?.Invoke(zone),
            OnPointerUp = e =>
            {
                e.StopPropagation();
                OnZoneSelect?.Invoke(zone);
            },
            Children = [ArcDockParts.Glyph(glyph, "size-4 pointer-events-none")],
        };
        btn.Attributes["data-slot"] = "arc-dock-compass-button";
        btn.Attributes["data-zone"] = zone.ToString();
        btn.Attributes["data-active"] = active ? "true" : "false";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        return btn;
    }

    private static string FormatRectStyle(Rect r)
        => FormattableString.Invariant(
            $"left: {r.X:0.#}px; top: {r.Y:0.#}px; width: {MathF.Max(0, r.Width):0.#}px; height: {MathF.Max(0, r.Height):0.#}px;");
}

/// <summary>Static helper utilities for computing compass layouts and drop indicator geometry.</summary>
public static class DockIndicators
{
    /// <summary>Computes the 5 compass target rectangles centered inside <paramref name="groupRect"/>.</summary>
    public static (Rect Center, Rect Left, Rect Right, Rect Top, Rect Bottom) ComputeCompassRects(
        Rect groupRect,
        float buttonSize = 34f,
        float gap = 4f)
    {
        float cx = groupRect.X + groupRect.Width * 0.5f;
        float cy = groupRect.Y + groupRect.Height * 0.5f;
        float half = buttonSize * 0.5f;
        float step = buttonSize + gap;
        return (
            new Rect(cx - half, cy - half, buttonSize, buttonSize),
            new Rect(cx - half - step, cy - half, buttonSize, buttonSize),
            new Rect(cx - half + step, cy - half, buttonSize, buttonSize),
            new Rect(cx - half, cy - half - step, buttonSize, buttonSize),
            new Rect(cx - half, cy - half + step, buttonSize, buttonSize)
        );
    }

    /// <summary>Computes the 4 root workspace edge indicator rectangles.</summary>
    public static (Rect Left, Rect Right, Rect Top, Rect Bottom) ComputeEdgeRects(
        Rect workspaceRect,
        float buttonSize = 34f,
        float inset = 10f)
    {
        float cx = workspaceRect.X + workspaceRect.Width * 0.5f;
        float cy = workspaceRect.Y + workspaceRect.Height * 0.5f;
        float half = buttonSize * 0.5f;
        return (
            new Rect(workspaceRect.X + inset, cy - half, buttonSize, buttonSize),
            new Rect(workspaceRect.Right - inset - buttonSize, cy - half, buttonSize, buttonSize),
            new Rect(cx - half, workspaceRect.Y + inset, buttonSize, buttonSize),
            new Rect(cx - half, workspaceRect.Bottom - inset - buttonSize, buttonSize, buttonSize)
        );
    }
}
