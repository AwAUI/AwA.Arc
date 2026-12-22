using System;
using AwAUI.Localization;

namespace AwA.Arc.Pro;

/// <summary>
/// Sections of an <see cref="EmojiPicker"/>: recently used, then the nine official Unicode emoji groups in CLDR order,
/// plus <see cref="Gestures"/> preserved for backward compatibility with custom <see cref="EmojiEntry"/> catalogs.
/// </summary>
public enum EmojiCategory
{
    /// <summary>The emoji picked most recently.</summary>
    Recent = 0,

    Smileys = 1,
    People = 2,
    Nature = 3,
    Food = 4,
    Travel = 5,
    Activities = 6,
    Objects = 7,
    Symbols = 8,
    Flags = 9,

    /// <summary>Backward-compatible category preserved for custom <see cref="EmojiEntry"/> catalogs.</summary>
    Gestures = 10,
}

/// <summary>The Fitzpatrick skin tone an <see cref="EmojiPicker"/> applies to tone-supporting emoji.</summary>
public enum EmojiSkinTone
{
    /// <summary>The default (yellow) form.</summary>
    Default = 0,

    Light = 1,
    MediumLight = 2,
    Medium = 3,
    MediumDark = 4,
    Dark = 5,
}

/// <summary>Single emoji descriptor with searchable keywords and optional skin-tone support.</summary>
public sealed record EmojiEntry(
    string Glyph,
    string Name,
    EmojiCategory Category,
    string Keywords = "",
    bool SupportsSkinTone = false);

/// <summary>Rich selection payload raised by <see cref="EmojiPicker.OnEmojiSelected"/>.</summary>
public sealed record EmojiSelectedInfo(
    string Emoji,
    string BaseEmoji,
    string Name,
    EmojiCategory Category,
    EmojiEntry Entry);

/// <summary>
/// Every word an <see cref="EmojiPicker"/> shows or announces, in English by default.
/// Replace the whole object to translate or reword the UI.
/// </summary>
public sealed class EmojiPickerLabels
{
    /// <summary>The English defaults matching official Arc.</summary>
    public static EmojiPickerLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static EmojiPickerLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static EmojiPickerLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static EmojiPickerLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new EmojiPickerLabels
        {
            Search = ArcLocalization.Text(localization, "arc.EmojiPicker.Search", d.Search),
            SearchResults = ArcLocalization.Text(localization, "arc.EmojiPicker.SearchResults", d.SearchResults),
            NoResults = ArcLocalization.Text(localization, "arc.EmojiPicker.NoResults", d.NoResults),
            ResultCount = count => count == 1
                ? ArcLocalization.Text(localization, "arc.EmojiPicker.ResultCountOne", "1 emoji found")
                : ArcLocalization.Text(localization, "arc.EmojiPicker.ResultCount", "{0} emoji found", count),
            Categories = ArcLocalization.Text(localization, "arc.EmojiPicker.Categories", d.Categories),
            Grid = ArcLocalization.Text(localization, "arc.EmojiPicker.Grid", d.Grid),
            Category = category => ArcLocalization.Text(localization, CategoryKey(category), CategoryDefault(category)),
            SkinTone = ArcLocalization.Text(localization, "arc.EmojiPicker.SkinTone", d.SkinTone),
            Tone = tone => ArcLocalization.Text(localization, ToneKey(tone), ToneDefault(tone)),
            PreviewHint = ArcLocalization.Text(localization, "arc.EmojiPicker.PreviewHint", d.PreviewHint),
            Position = (index, count) => ArcLocalization.Text(localization, "arc.EmojiPicker.Position", "{0} of {1}", index, count),
        };
    }

    static string CategoryKey(EmojiCategory category) => category switch
    {
        EmojiCategory.Recent => "arc.EmojiPicker.CategoryRecent",
        EmojiCategory.Smileys => "arc.EmojiPicker.CategorySmileys",
        EmojiCategory.People => "arc.EmojiPicker.CategoryPeople",
        EmojiCategory.Gestures => "arc.EmojiPicker.CategoryGestures",
        EmojiCategory.Nature => "arc.EmojiPicker.CategoryNature",
        EmojiCategory.Food => "arc.EmojiPicker.CategoryFood",
        EmojiCategory.Travel => "arc.EmojiPicker.CategoryTravel",
        EmojiCategory.Activities => "arc.EmojiPicker.CategoryActivities",
        EmojiCategory.Objects => "arc.EmojiPicker.CategoryObjects",
        EmojiCategory.Symbols => "arc.EmojiPicker.CategorySymbols",
        _ => "arc.EmojiPicker.CategoryFlags",
    };

    static string CategoryDefault(EmojiCategory category) => category switch
    {
        EmojiCategory.Recent => "Recently used",
        EmojiCategory.Smileys => "Smileys and emotion",
        EmojiCategory.People => "People and body",
        EmojiCategory.Gestures => "People and gestures",
        EmojiCategory.Nature => "Animals and nature",
        EmojiCategory.Food => "Food and drink",
        EmojiCategory.Travel => "Travel and places",
        EmojiCategory.Activities => "Activities",
        EmojiCategory.Objects => "Objects",
        EmojiCategory.Symbols => "Symbols",
        _ => "Flags",
    };

    static string ToneKey(EmojiSkinTone tone) => tone switch
    {
        EmojiSkinTone.Light => "arc.EmojiPicker.ToneLight",
        EmojiSkinTone.MediumLight => "arc.EmojiPicker.ToneMediumLight",
        EmojiSkinTone.Medium => "arc.EmojiPicker.ToneMedium",
        EmojiSkinTone.MediumDark => "arc.EmojiPicker.ToneMediumDark",
        EmojiSkinTone.Dark => "arc.EmojiPicker.ToneDark",
        _ => "arc.EmojiPicker.ToneDefault",
    };

    static string ToneDefault(EmojiSkinTone tone) => tone switch
    {
        EmojiSkinTone.Light => "Light",
        EmojiSkinTone.MediumLight => "Medium light",
        EmojiSkinTone.Medium => "Medium",
        EmojiSkinTone.MediumDark => "Medium dark",
        EmojiSkinTone.Dark => "Dark",
        _ => "Default",
    };

    /// <summary>The search field's placeholder and accessible label.</summary>
    public string Search { get; init; } = "Search emoji";

    /// <summary>The title of the search results section.</summary>
    public string SearchResults { get; init; } = "Search results";

    /// <summary>Empty state text when no emoji match the query.</summary>
    public string NoResults { get; init; } = "No emoji found";

    /// <summary>Match count announcement for screen readers, e.g. "12 emoji found".</summary>
    public Func<int, string> ResultCount { get; init; } = count => count == 1 ? "1 emoji found" : count + " emoji found";

    /// <summary>Accessible name of the category strip.</summary>
    public string Categories { get; init; } = "Emoji categories";

    /// <summary>Accessible name of the emoji grid.</summary>
    public string Grid { get; init; } = "Emoji";

    /// <summary>Display title of each category section.</summary>
    public Func<EmojiCategory, string> Category { get; init; } = category => category switch
    {
        EmojiCategory.Recent => "Recently used",
        EmojiCategory.Smileys => "Smileys and emotion",
        EmojiCategory.People => "People and body",
        EmojiCategory.Gestures => "People and gestures",
        EmojiCategory.Nature => "Animals and nature",
        EmojiCategory.Food => "Food and drink",
        EmojiCategory.Travel => "Travel and places",
        EmojiCategory.Activities => "Activities",
        EmojiCategory.Objects => "Objects",
        EmojiCategory.Symbols => "Symbols",
        _ => "Flags",
    };

    /// <summary>Accessible label for the skin tone button.</summary>
    public string SkinTone { get; init; } = "Skin tone";

    /// <summary>Display name of each Fitzpatrick skin tone.</summary>
    public Func<EmojiSkinTone, string> Tone { get; init; } = tone => tone switch
    {
        EmojiSkinTone.Light => "Light",
        EmojiSkinTone.MediumLight => "Medium light",
        EmojiSkinTone.Medium => "Medium",
        EmojiSkinTone.MediumDark => "Medium dark",
        EmojiSkinTone.Dark => "Dark",
        _ => "Default",
    };

    /// <summary>Preview footer hint when no emoji is active.</summary>
    public string PreviewHint { get; init; } = "Pick an emoji";

    /// <summary>Position text for screen readers, e.g. "3 of 168".</summary>
    public Func<int, int, string> Position { get; init; } = (index, count) => index + " of " + count;
}
