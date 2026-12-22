using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AiTranslate"/> shows or announces, in English by default.
/// 1:1 port of official <c>TKCode.Arc.AiTranslateLabels</c> plus Copy / Copied labels.
/// </summary>
public sealed class AiTranslateLabels
{
    /// <summary>The English defaults.</summary>
    public static AiTranslateLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AiTranslateLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AiTranslateLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AiTranslateLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new AiTranslateLabels
        {
            Translate = ArcLocalization.Text(localization, "arc.AiTranslate.Translate", d.Translate),
            TranslateTo = ArcLocalization.Text(localization, "arc.AiTranslate.TranslateTo", d.TranslateTo),
            Original = ArcLocalization.Text(localization, "arc.AiTranslate.Original", d.Original),
            ShowOriginal = ArcLocalization.Text(localization, "arc.AiTranslate.ShowOriginal", d.ShowOriginal),
            ShowTranslation = ArcLocalization.Text(localization, "arc.AiTranslate.ShowTranslation", d.ShowTranslation),
            Retry = ArcLocalization.Text(localization, "arc.AiTranslate.Retry", d.Retry),
            Failed = ArcLocalization.Text(localization, "arc.AiTranslate.Failed", d.Failed),
            ShowingOriginal = ArcLocalization.Text(localization, "arc.AiTranslate.ShowingOriginal", d.ShowingOriginal),
            Copy = ArcLocalization.Text(localization, "arc.AiTranslate.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.AiTranslate.Copied", d.Copied),
            TranslatingTo = language => ArcLocalization.Text(localization, "arc.AiTranslate.TranslatingTo", "Translating to {0}", language),
            TranslatedFrom = language => ArcLocalization.Text(localization, "arc.AiTranslate.TranslatedFrom", "Translated from {0}", language),
            Simulated = ArcLocalization.Text(localization, "arc.AiTranslate.Simulated", d.Simulated),
            Detected = language => ArcLocalization.Text(localization, "arc.AiTranslate.Detected", "Detected · {0}", language),
            WrittenIn = language => ArcLocalization.Text(localization, "arc.AiTranslate.WrittenIn", "Written in {0}", language),
            Missing = language => ArcLocalization.Text(localization, "arc.AiTranslate.Missing", "No {0} translation is available.", language),
            Region = name => string.IsNullOrEmpty(name)
                ? ArcLocalization.Text(localization, "arc.AiTranslate.Region", "Message")
                : ArcLocalization.Text(localization, "arc.AiTranslate.RegionFrom", "Message from {0}", name),
            LanguageName = language => language switch
            {
                AiTranslateLanguage.German => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNameGerman", "German"),
                AiTranslateLanguage.French => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNameFrench", "French"),
                AiTranslateLanguage.Spanish => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNameSpanish", "Spanish"),
                AiTranslateLanguage.Japanese => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNameJapanese", "Japanese"),
                AiTranslateLanguage.Portuguese => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNamePortuguese", "Portuguese"),
                _ => ArcLocalization.Text(localization, "arc.AiTranslate.LanguageNameEnglish", "English"),
            },
            NativeName = language => language switch
            {
                AiTranslateLanguage.German => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNameGerman", "Deutsch"),
                AiTranslateLanguage.French => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNameFrench", "Français"),
                AiTranslateLanguage.Spanish => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNameSpanish", "Español"),
                AiTranslateLanguage.Japanese => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNameJapanese", "日本語"),
                AiTranslateLanguage.Portuguese => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNamePortuguese", "Português"),
                _ => ArcLocalization.Text(localization, "arc.AiTranslate.NativeNameEnglish", "English"),
            },
        };
    }

    /// <summary>The picker's label while the original is on screen.</summary>
    public string Translate { get; init; } = "Translate";

    /// <summary>The accessible name of the language selector.</summary>
    public string TranslateTo { get; init; } = "Translate to";

    /// <summary>The note for the source language.</summary>
    public string Original { get; init; } = "Original";

    /// <summary>The toggle while a translation is on screen.</summary>
    public string ShowOriginal { get; init; } = "Show original";

    /// <summary>The toggle while the original is on screen and a translation is remembered.</summary>
    public string ShowTranslation { get; init; } = "Show translation";

    /// <summary>The button after a failure.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The status after a failure.</summary>
    public string Failed { get; init; } = "Couldn't translate";

    /// <summary>The status while the original is on screen after a translation.</summary>
    public string ShowingOriginal { get; init; } = "Showing original";

    /// <summary>Copy button accessible label.</summary>
    public string Copy { get; init; } = "Copy text";

    /// <summary>Copy button accessible label while showing confirmation.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>The status while a translation streams, from the language's English name: "Translating to German".</summary>
    public Func<string, string> TranslatingTo { get; init; } = static language => "Translating to " + language;

    /// <summary>The status of a finished translation, from the source language's English name: "Translated from French".</summary>
    public Func<string, string> TranslatedFrom { get; init; } = static language => "Translated from " + language;

    /// <summary>Added to every announcement while the translations are simulated.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was sent";

    /// <summary>The chip when the language was detected from the text: "Detected · French".</summary>
    public Func<string, string> Detected { get; init; } = static language => "Detected · " + language;

    /// <summary>The chip when the app passed the language: "Written in French".</summary>
    public Func<string, string> WrittenIn { get; init; } = static language => "Written in " + language;

    /// <summary>The failure when no ready translation exists for a language and no translator is set.</summary>
    public Func<string, string> Missing { get; init; } = static language => "No " + language + " translation is available.";

    /// <summary>The card's accessible name, from the author's name (null without a byline).</summary>
    public Func<string?, string> Region { get; init; } = static name => string.IsNullOrEmpty(name) ? "Message" : "Message from " + name;

    /// <summary>A language's English name for statuses and the chip: "German".</summary>
    public Func<AiTranslateLanguage, string> LanguageName { get; init; } = static language => language switch
    {
        AiTranslateLanguage.German => "German",
        AiTranslateLanguage.French => "French",
        AiTranslateLanguage.Spanish => "Spanish",
        AiTranslateLanguage.Japanese => "Japanese",
        AiTranslateLanguage.Portuguese => "Portuguese",
        _ => "English",
    };

    /// <summary>A language's own name for the language pills: "Deutsch".</summary>
    public Func<AiTranslateLanguage, string> NativeName { get; init; } = static language => language switch
    {
        AiTranslateLanguage.German => "Deutsch",
        AiTranslateLanguage.French => "Français",
        AiTranslateLanguage.Spanish => "Español",
        AiTranslateLanguage.Japanese => "日本語",
        AiTranslateLanguage.Portuguese => "Português",
        _ => "English",
    };
}
