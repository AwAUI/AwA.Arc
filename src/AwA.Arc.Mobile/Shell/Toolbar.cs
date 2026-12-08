using AwAUI.UI;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile 44px+ touch toolbar holding leading, center, trailing, or custom child action controls.
/// </summary>
public sealed partial class Toolbar : Component
{
    public Node? Leading { get; set; }
    public Node? Center { get; set; }
    public Node? Trailing { get; set; }
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var rowChildren = new NodeList();

        if (Leading is not null || Center is not null || Trailing is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex min-w-[44px] items-center justify-start gap-1",
                Children = Leading is not null ? [Leading] : new NodeList(),
            });
            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 items-center justify-center gap-2",
                Children = Center is not null ? [Center] : new NodeList(),
            });
            rowChildren.Add(new Div
            {
                Class = "flex min-w-[44px] items-center justify-end gap-1",
                Children = Trailing is not null ? [Trailing] : new NodeList(),
            });
        }

        if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                rowChildren.Add(Children[i]);
            }
        }

        var bar = new Div { Children = rowChildren };
        bar.Attributes["role"] = "toolbar";
        MobileParts.TouchTarget(bar);

        return MobileParts.Style(
            bar,
            "arc-mobile-toolbar",
            "flex min-h-[44px] w-full items-center justify-between gap-2 border-t border-border-subtle bg-surface/95 px-3 py-1.5 text-foreground",
            Class,
            Rest);
    }
}
