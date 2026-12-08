using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Scroll axis for <see cref="CyclicPanel"/>.</summary>
public enum CyclicOrientation
{
    Horizontal,
    Vertical,
}

/// <summary>
/// Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again,
/// displaying <see cref="VisibleItemCount"/> equal slots with prev/next and keyboard navigation.
/// </summary>
public sealed partial class CyclicPanel : Component
{
    private readonly ControllableState<int> _offset = new();

    /// <summary>Child nodes to cycle seamlessly through the viewport.</summary>
    public IReadOnlyList<Node> Items { get; set; } = Array.Empty<Node>();

    /// <summary>Scroll direction (default <see cref="CyclicOrientation.Horizontal"/>).</summary>
    public CyclicOrientation Orientation { get; set; } = CyclicOrientation.Horizontal;

    /// <summary>Number of visible slots in the viewport (default 3).</summary>
    public int VisibleItemCount { get; set; } = 3;

    /// <summary>Gap in logical pixels between adjacent slots (default 8).</summary>
    public float Spacing { get; set; } = 8f;

    /// <summary>Controlled leading item index (automatically wrapped into <c>[0, Items.Count)</c>).</summary>
    public int? Offset { get; set; }

    /// <summary>Initial uncontrolled offset (default 0).</summary>
    public int DefaultOffset { get; set; }

    /// <summary>Invoked when the leading item index changes.</summary>
    public Action<int>? OffsetChanged { get; set; }

    /// <summary>Shows compact previous/next wrap-around controls (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Wraps any integer index into <c>[0, count)</c>.</summary>
    public static int WrapIndex(int index, int count)
    {
        if (count <= 0) return 0;
        int m = index % count;
        return m < 0 ? m + count : m;
    }

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<Node>();
        int count = items.Count;
        int visible = Math.Max(1, VisibleItemCount);
        int rawOffset = _offset.Sync(Offset, DefaultOffset, OffsetChanged);
        int current = WrapIndex(rawOffset, count);
        bool horizontal = Orientation == CyclicOrientation.Horizontal;

        int slotCount = count == 0 ? 0 : Math.Min(visible, count);
        var slotNodes = new NodeList(slotCount);
        for (int s = 0; s < slotCount; s++)
        {
            int itemIdx = WrapIndex(current + s, count);
            var slot = new Div
            {
                Key = "slot-" + s.ToString(CultureInfo.InvariantCulture) + "-item-" + itemIdx.ToString(CultureInfo.InvariantCulture),
                Class = horizontal ? "min-w-0 flex-1" : "w-full",
                Children = [items[itemIdx]],
            };
            slot.Attributes["data-slot"] = "arc-cyclic-slot";
            slot.Attributes["data-item-index"] = itemIdx.ToString(CultureInfo.InvariantCulture);
            slotNodes.Add(slot);
        }

        var track = new Div
        {
            Class = horizontal ? "flex w-full items-stretch" : "flex w-full flex-col items-stretch",
            Style = FormattableString.Invariant($"gap: {MathF.Max(0f, Spacing):0.##}px;"),
            Children = slotNodes,
        };
        track.Attributes["data-slot"] = "arc-cyclic-track";

        var rootChildren = new NodeList(3);
        if (ShowControls && count > 1)
        {
            var prevBtn = ArcParts.IconButton(
                horizontal ? ArcIcons.ChevronLeft : ArcIcons.ChevronUp,
                "Previous item",
                _ => Step(current, -1, count),
                "size-8 rounded-pill border border-border bg-surface shadow-resting shrink-0");
            prevBtn.Attributes["data-slot"] = "arc-cyclic-prev";

            var nextBtn = ArcParts.IconButton(
                horizontal ? ArcIcons.ChevronRight : ArcIcons.ChevronDown,
                "Next item",
                _ => Step(current, 1, count),
                "size-8 rounded-pill border border-border bg-surface shadow-resting shrink-0");
            nextBtn.Attributes["data-slot"] = "arc-cyclic-next";

            rootChildren.Add(prevBtn);
            rootChildren.Add(new Div { Class = "min-w-0 flex-1 overflow-hidden", Children = [track] });
            rootChildren.Add(nextBtn);
        }
        else if (count == 0)
        {
            rootChildren.Add(new UIText("No items") { Class = "py-4 text-center text-xs text-muted w-full" });
        }
        else
        {
            rootChildren.Add(track);
        }

        var root = new Div
        {
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Cyclic panel",
            OnKeyDown = e =>
            {
                if (count <= 1) return;
                if ((horizontal && e.Key == "ArrowRight") || (!horizontal && e.Key == "ArrowDown"))
                {
                    e.PreventDefault();
                    Step(current, 1, count);
                }
                else if ((horizontal && e.Key == "ArrowLeft") || (!horizontal && e.Key == "ArrowUp"))
                {
                    e.PreventDefault();
                    Step(current, -1, count);
                }
            },
            Children = rootChildren,
        };
        root.Attributes["data-offset"] = current.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-orientation"] = Orientation.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-cyclic-panel",
            horizontal
                ? "flex w-full items-center gap-2 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel"
                : "flex w-full flex-col items-center gap-2 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel",
            Class,
            Rest);
    }

    private void Step(int current, int delta, int count)
    {
        if (count <= 0) return;
        _offset.Set(WrapIndex(current + delta, count));
    }
}
