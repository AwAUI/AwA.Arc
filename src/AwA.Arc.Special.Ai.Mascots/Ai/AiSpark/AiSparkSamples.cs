namespace AwA.Arc.Special.Ai;

/// <summary>
/// The self-play sequence an <see cref="AiSpark"/> runs when its <see cref="AiSpark.Status"/> is not set (for demos and
/// marketing pages): idle 2.4 s, thinking 3.6 s, writing 4.2 s, done 2.4 s, then again. Matches official
/// <c>TKCode.Arc.AiSparkSamples</c> 1:1.
/// </summary>
public static class AiSparkSamples
{
    private static readonly (AiSparkStatus Status, double Seconds)[] s_sequence =
    [
        (AiSparkStatus.Idle, 2.4),
        (AiSparkStatus.Thinking, 3.6),
        (AiSparkStatus.Writing, 4.2),
        (AiSparkStatus.Done, 2.4),
    ];

    /// <summary>The number of steps in the sequence.</summary>
    public static int Count => s_sequence.Length;

    /// <summary>The status of step <paramref name="index"/> (wrapping).</summary>
    public static AiSparkStatus StatusAt(int index) => s_sequence[Wrap(index)].Status;

    /// <summary>How long step <paramref name="index"/> lasts in seconds (wrapping).</summary>
    public static double SecondsAt(int index) => s_sequence[Wrap(index)].Seconds;

    private static int Wrap(int index) => ((index % s_sequence.Length) + s_sequence.Length) % s_sequence.Length;
}
