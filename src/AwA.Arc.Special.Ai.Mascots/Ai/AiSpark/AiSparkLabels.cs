namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word an <see cref="AiSpark"/> shows or announces, in English by default: the pill/button/inline status labels
/// and the spoken phrases the mark uses as its accessible name. Replace the instance (or set its properties) to translate
/// or reword. Matches official <c>TKCode.Arc.AiSparkLabels</c> 1:1.
/// </summary>
public sealed class AiSparkLabels
{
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
