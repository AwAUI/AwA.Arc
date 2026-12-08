using System;
using AwAUI.UI;

namespace AwA.Arc.Themes.Pixel;

/// <summary>
/// Render options a token cannot carry: stamps <c>data-arc-style="pixel"</c> and nearest-neighbor
/// <c>image-rendering: pixelated</c> on a visual root so pixel art and sharp 1px edges stay crisp.
/// </summary>
public static class ArcPixelRendering
{
    public const string StyleAttribute = "data-arc-style";
    public const string PixelStyleValue = "pixel";

    /// <summary>Turns crisp pixel-art rendering flags on or off for a <see cref="UIRoot"/>.</summary>
    public static void Apply(UIRoot root, bool on)
    {
        ArgumentNullException.ThrowIfNull(root);
        Apply(root.RootElement, on);
    }

    /// <summary>Turns crisp pixel-art rendering flags on or off for an <see cref="Element"/> subtree.</summary>
    public static void Apply(Element element, bool on)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (on)
        {
            element.SetAttributeOverride(StyleAttribute, PixelStyleValue);
            element.SetStyleOverride("image-rendering", "pixelated");
            element.SetStyleOverride("font-family", ArcPixelPresets.PixelFontStack);
        }
        else
        {
            element.SetAttributeOverride(StyleAttribute, null);
            element.SetStyleOverride("image-rendering", null);
            element.SetStyleOverride("font-family", null);
        }
    }

    /// <summary>Returns true when the element currently has the pixel rendering attribute active.</summary>
    public static bool IsApplied(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return string.Equals(element.GetAttribute(StyleAttribute), PixelStyleValue, StringComparison.Ordinal);
    }
}
