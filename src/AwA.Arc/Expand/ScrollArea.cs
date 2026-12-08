using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Scrollable axes supported by <see cref="ScrollArea"/>.</summary>
public enum ScrollOrientation
{
    Vertical,
    Horizontal,
    Both,
}

/// <summary>Styled overflow scroll container backed by a stable <see cref="ScrollController"/>.</summary>
public sealed partial class ScrollArea : Component
{
    private readonly ScrollController _controller = new();

    public string? MaxHeight { get; set; }
    public ScrollOrientation Orientation { get; set; } = ScrollOrientation.Vertical;
    public ScrollController? ScrollController { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string overflowClass = Orientation switch
        {
            ScrollOrientation.Horizontal => "overflow-x-auto overflow-y-hidden",
            ScrollOrientation.Both => "overflow-auto",
            _ => "overflow-x-hidden overflow-y-auto",
        };

        var viewport = new Div
        {
            ScrollController = ScrollController ?? _controller,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "size-full min-h-0 min-w-0 rounded-[inherit] outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                overflowClass),
            Children = Children ?? new NodeList(),
        };
        viewport.Attributes["data-slot"] = "arc-scroll-area-viewport";

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            viewport.Style = "max-height: " + MaxHeight;
        }

        var root = ArcParts.Style(
            new Div { Children = [viewport] },
            "arc-scroll-area",
            "relative overflow-hidden rounded-panel",
            Class,
            Rest);

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            string existing = root.Style.Text?.Trim().TrimEnd(';') ?? "";
            root.Style = existing.Length == 0
                ? "max-height: " + MaxHeight
                : existing + "; max-height: " + MaxHeight;
        }

        return root;
    }
}
