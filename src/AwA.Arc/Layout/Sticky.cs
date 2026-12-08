using System;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Scroll edge to which <see cref="Sticky"/> pins its content.</summary>
public enum StickyEdge
{
    Top,
    Bottom,
}

/// <summary>
/// Sticky positioning container that pins its content to the top or bottom edge of its scrolling ancestor
/// at a configurable <see cref="Offset"/> and <see cref="ZIndex"/>, with optional stuck-state elevation.
/// </summary>
public sealed partial class Sticky : Component
{
    /// <summary>Enables sticky positioning (default true).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Edge to pin against (default <see cref="StickyEdge.Top"/>).</summary>
    public StickyEdge Edge { get; set; } = StickyEdge.Top;

    /// <summary>Pin offset in logical pixels from the viewport or scroll container edge (default 0).</summary>
    public float Offset { get; set; }

    /// <summary>Stacking z-index applied while sticky (default 20).</summary>
    public int ZIndex { get; set; } = 20;

    /// <summary>External or observed stuck state controlling elevated styling.</summary>
    public bool IsStuck { get; set; }

    /// <summary>Adds subtle surface backdrop and shadow when <see cref="IsStuck"/> is true (default true).</summary>
    public bool ElevateWhenStuck { get; set; } = true;

    /// <summary>Content rendered inside the sticky wrapper.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string? stickyStyle = null;
        if (Enabled)
        {
            string edgeProp = Edge == StickyEdge.Bottom ? "bottom" : "top";
            stickyStyle = FormattableString.Invariant($"position: sticky; {edgeProp}: {Offset:0.##}px; z-index: {ZIndex};");
        }

        string defaults = ArcParts.Cn(
            "w-full transition-shadow",
            IsStuck && ElevateWhenStuck ? "bg-surface/95 shadow-raised border-b border-border" : null);

        var wrapper = new Div
        {
            Style = stickyStyle,
            Children = Children ?? new NodeList(),
        };
        wrapper.Attributes["data-sticky"] = Enabled ? "true" : "false";
        wrapper.Attributes["data-stuck"] = IsStuck ? "true" : "false";
        wrapper.Attributes["data-edge"] = Edge.ToString().ToLowerInvariant();
        wrapper.Attributes["data-offset"] = Offset.ToString("0.##", CultureInfo.InvariantCulture);

        return ArcParts.Style(wrapper, "arc-sticky", defaults, Class, Rest);
    }
}
