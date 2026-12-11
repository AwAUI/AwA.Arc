using AwAUI.Svg;

namespace AwA.Arc.Pro;

/// <summary>
/// Cached 24×24 Lucide SVG icons for every official <see cref="EmojiCategory"/> tab,
/// matching TKCode.Arc <c>EmojiPickerTabs</c> verbatim.
/// </summary>
internal static class EmojiPickerIcons
{
    private static SvgDocument? s_nature;
    private static SvgDocument? s_food;
    private static SvgDocument? s_travel;
    private static SvgDocument? s_activities;

    // Lucide "paw-print", "apple", "plane", "volleyball" (ISC license), matching TKCode.Arc.Special/Pickers/EmojiPicker/EmojiPickerTabs.cs.
    public static SvgDocument Nature => s_nature ??= Parse(
        "M9 4a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M16 8a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M18 16a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M9 10a5 5 0 0 1 5 5v3.5a3.5 3.5 0 0 1-6.84 1.045Q6.52 17.48 4.46 16.84A3.5 3.5 0 0 1 5.5 10Z");

    public static SvgDocument Food => s_food ??= Parse(
        "M12 6.528V3a1 1 0 0 1 1-1h0 M18.237 21A15 15 0 0 0 22 11a6 6 0 0 0-10-4.472A6 6 0 0 0 2 11a15.1 15.1 0 0 0 3.763 10 3 3 0 0 0 3.648.648 5.5 5.5 0 0 1 5.178 0A3 3 0 0 0 18.237 21");

    public static SvgDocument Travel => s_travel ??= Parse(
        "M17.8 19.2 16 11l3.5-3.5C21 6 21.5 4 21 3c-1-.5-3 0-4.5 1.5L13 8 4.8 6.2c-.5-.1-.9.1-1.1.5l-.3.5c-.2.5-.1 1 .3 1.3L9 12l-2 3H4l-1 1 3 2 2 3 1-1v-3l3-2 3.5 5.3c.3.4.8.5 1.3.3l.5-.2c.4-.3.6-.7.5-1.2z");

    public static SvgDocument Activities => s_activities ??= Parse(
        "M11 7a16 16 20 0 1 10.98 4.362 M12 12a13 13 0 0 1-8.66 5 M16.83 13.634a16 16 0 0 1-9.267 7.328 M20.66 17A13 13 0 0 0 12 12a13 13 0 0 1 0-10 M8.17 15.366a16 16 0 0 1-1.713-11.69 M2 12a10 10 0 1 0 20 0a10 10 0 1 0 -20 0z");

    public static SvgDocument ForCategory(EmojiCategory category) => category switch
    {
        EmojiCategory.Recent => ArcIcons.Clock,
        EmojiCategory.Smileys => ArcIcons.Smile,
        EmojiCategory.People or EmojiCategory.Gestures => ArcIcons.Users,
        EmojiCategory.Nature => Nature,
        EmojiCategory.Food => Food,
        EmojiCategory.Travel => Travel,
        EmojiCategory.Activities => Activities,
        EmojiCategory.Objects => ArcIcons.Lightbulb,
        EmojiCategory.Symbols => ArcIcons.Heart,
        _ => ArcIcons.Flag,
    };

    private static SvgDocument Parse(string pathData) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}
