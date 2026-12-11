using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Live faint typing guide overlay mirroring AtomUI.Arc's <c>PhoneInputGuide</c>: renders the typed portion
/// invisibly so the remaining example digits in the country's expected format align glyph-for-glyph behind
/// the transparent <c>tabular-nums</c> phone input.
/// </summary>
internal static class PhoneInputGuide
{
    public static Node? Build(string typed, string guide, bool enabled, ControlSize size)
    {
        if (!enabled || string.IsNullOrEmpty(guide))
        {
            return null;
        }

        string textSizeClass = size switch
        {
            ControlSize.Small => "text-[13px]",
            ControlSize.Large => "text-[15px]",
            _ => "text-sm",
        };

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(typed))
        {
            children.Add(new Span(typed)
            {
                Class = "opacity-0 whitespace-pre select-none",
            });
        }
        children.Add(new Span(guide)
        {
            Class = "text-muted/70 whitespace-pre select-none",
        });

        var overlay = new Div
        {
            Class = ArcParts.Cn(
                "pointer-events-none absolute inset-0 flex items-center overflow-hidden font-medium tabular-nums select-none",
                textSizeClass),
            Children = children,
        };
        overlay.Attributes["aria-hidden"] = "true";
        overlay.Attributes["data-slot"] = "arc-phone-guide";
        overlay.Attributes["data-guide"] = guide;
        return overlay;
    }
}
