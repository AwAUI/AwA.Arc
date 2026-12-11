using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AiTranslate"/> shows or announces, in English by default.
/// 1:1 port of official <c>TKCode.Arc.AiTranslateLabels</c> plus Copy / Copied labels.
/// </summary>
public sealed class AiTranslateLabels
{
    /// <summary>The English defaults.</summary>
    public static AiTranslateLabels Default { get; } = new();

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
