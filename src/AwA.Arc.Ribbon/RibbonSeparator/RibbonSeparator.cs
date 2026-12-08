using AwAUI.UI;

namespace AwA.Arc.Ribbon;

/// <summary>Vertical divider separating command columns inside a <see cref="RibbonGroup"/>.</summary>
public sealed partial class RibbonSeparator : Component
{
    /// <summary>Additional Tailwind classes merged onto the separator element.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the separator element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var divider = ArcRibbonParts.Style(
            new Div
            {
                Role = Role.Separator,
            },
            "arc-ribbon-separator",
            "mx-1 my-1.5 w-px self-stretch shrink-0 bg-border-subtle",
            Class,
            Rest);
        divider.Attributes["aria-orientation"] = "vertical";
        return divider;
    }
}
