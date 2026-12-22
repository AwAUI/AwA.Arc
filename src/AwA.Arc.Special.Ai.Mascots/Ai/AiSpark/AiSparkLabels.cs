using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word an <see cref="AiSpark"/> shows or announces, in English by default: the pill/button/inline status labels
/// and the spoken phrases the mark uses as its accessible name. Replace the instance (or set its properties) to translate
/// or reword. Matches official <c>TKCode.Arc.AiSparkLabels</c> 1:1.
/// </summary>
public sealed class AiSparkLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AiSparkLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static AiSparkLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AiSparkLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new AiSparkLabels();
        return new AiSparkLabels
        {
            Ready = ArcLocalization.Text(localization, "arc.AiSpark.Ready", d.Ready),
            Thinking = ArcLocalization.Text(localization, "arc.AiSpark.Thinking", d.Thinking),
            Writing = ArcLocalization.Text(localization, "arc.AiSpark.Writing", d.Writing),
            Done = ArcLocalization.Text(localization, "arc.AiSpark.Done", d.Done),
            Error = ArcLocalization.Text(localization, "arc.AiSpark.Error", d.Error),
            ReadyPhrase = ArcLocalization.Text(localization, "arc.AiSpark.ReadyPhrase", d.ReadyPhrase),
            ThinkingPhrase = ArcLocalization.Text(localization, "arc.AiSpark.ThinkingPhrase", d.ThinkingPhrase),
            WritingPhrase = ArcLocalization.Text(localization, "arc.AiSpark.WritingPhrase", d.WritingPhrase),
            DonePhrase = ArcLocalization.Text(localization, "arc.AiSpark.DonePhrase", d.DonePhrase),
            ErrorPhrase = ArcLocalization.Text(localization, "arc.AiSpark.ErrorPhrase", d.ErrorPhrase),
        };
    }

    /// <summary>The label while idle.</summary>
    public string Ready { get; set; } = "Ready";

    /// <summary>The label while thinking.</summary>
    public string Thinking { get; set; } = "Thinking";

    /// <summary>The label while writing / generating.</summary>
    public string Writing { get; set; } = "Writing";

    /// <summary>The label once done.</summary>
    public string Done { get; set; } = "Done";

    /// <summary>The label after an error.</summary>
    public string Error { get; set; } = "Couldn't finish";

    /// <summary>The accessible name while idle.</summary>
    public string ReadyPhrase { get; set; } = "AI is ready";

    /// <summary>The accessible name while thinking.</summary>
    public string ThinkingPhrase { get; set; } = "AI is thinking";

    /// <summary>The accessible name while writing / generating.</summary>
    public string WritingPhrase { get; set; } = "AI is writing";

    /// <summary>The accessible name once done.</summary>
    public string DonePhrase { get; set; } = "AI is done";

    /// <summary>The accessible name after an error.</summary>
    public string ErrorPhrase { get; set; } = "AI couldn't finish";

    /// <summary>The visible label for <paramref name="status"/>.</summary>
    public string LabelFor(AiSparkStatus status) => status switch
    {
        AiSparkStatus.Thinking => Thinking,
        AiSparkStatus.Writing => Writing,
        AiSparkStatus.Done => Done,
        AiSparkStatus.Error => Error,
        _ => Ready,
    };

    /// <summary>The spoken accessible phrase for <paramref name="status"/>.</summary>
    public string PhraseFor(AiSparkStatus status) => status switch
    {
        AiSparkStatus.Thinking => ThinkingPhrase,
        AiSparkStatus.Writing => WritingPhrase,
        AiSparkStatus.Done => DonePhrase,
        AiSparkStatus.Error => ErrorPhrase,
        _ => ReadyPhrase,
    };
}
