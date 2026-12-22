using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ReasoningBlock"/> displays or announces, in English by default
/// (1:1 port of <c>TKCode.Arc.ReasoningBlockLabels</c>). Replace the object to localize or reword.
/// </summary>
public sealed class ReasoningBlockLabels
{
    /// <summary>The English defaults.</summary>
    public static ReasoningBlockLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ReasoningBlockLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ReasoningBlockLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ReasoningBlockLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ReasoningBlockLabels
        {
            Thinking = ArcLocalization.Text(localization, "arc.ReasoningBlock.Thinking", d.Thinking),
            Thought = ArcLocalization.Text(localization, "arc.ReasoningBlock.Thought", d.Thought),
            ThoughtProcess = ArcLocalization.Text(localization, "arc.ReasoningBlock.ThoughtProcess", d.ThoughtProcess),
            Stopped = ArcLocalization.Text(localization, "arc.ReasoningBlock.Stopped", d.Stopped),
            Interrupted = ArcLocalization.Text(localization, "arc.ReasoningBlock.Interrupted", d.Interrupted),
            Ready = ArcLocalization.Text(localization, "arc.ReasoningBlock.Ready", d.Ready),
            Duration = seconds =>
            {
                long s = Math.Max(0, seconds);
                return s < 60
                    ? ArcLocalization.Text(localization, "arc.ReasoningBlock.DurationSeconds", "for {0}s", s)
                    : ArcLocalization.Text(localization, "arc.ReasoningBlock.DurationMinutes", "for {0}m {1}s", s / 60, s % 60);
            },
            After = seconds =>
            {
                long s = Math.Max(0, seconds);
                return s < 60
                    ? ArcLocalization.Text(localization, "arc.ReasoningBlock.AfterSeconds", "after {0}s", s)
                    : ArcLocalization.Text(localization, "arc.ReasoningBlock.AfterMinutes", "after {0}m {1}s", s / 60, s % 60);
            },
            Done = ArcLocalization.Text(localization, "arc.ReasoningBlock.Done", d.Done),
            StoppedStatus = ArcLocalization.Text(localization, "arc.ReasoningBlock.StoppedStatus", d.StoppedStatus),
            Stop = ArcLocalization.Text(localization, "arc.ReasoningBlock.Stop", d.Stop),
            Retry = ArcLocalization.Text(localization, "arc.ReasoningBlock.Retry", d.Retry),
            Replay = ArcLocalization.Text(localization, "arc.ReasoningBlock.Replay", d.Replay),
            CopyReasoning = ArcLocalization.Text(localization, "arc.ReasoningBlock.CopyReasoning", d.CopyReasoning),
            Copied = ArcLocalization.Text(localization, "arc.ReasoningBlock.Copied", d.Copied),
            CopyFailed = ArcLocalization.Text(localization, "arc.ReasoningBlock.CopyFailed", d.CopyFailed),
            Show = ArcLocalization.Text(localization, "arc.ReasoningBlock.Show", d.Show),
            Hide = ArcLocalization.Text(localization, "arc.ReasoningBlock.Hide", d.Hide),
            ErrorFallback = ArcLocalization.Text(localization, "arc.ReasoningBlock.ErrorFallback", d.ErrorFallback),
        };
    }

    /// <summary>The head label while the model thinks.</summary>
    public string Thinking { get; init; } = "Thinking";

    /// <summary>The head label once thinking finishes with a known duration ("Thought for 7s").</summary>
    public string Thought { get; init; } = "Thought";

    /// <summary>The head label of a finished block whose duration is not known.</summary>
    public string ThoughtProcess { get; init; } = "Thought process";

    /// <summary>The head label when the user stopped thinking ("Stopped after 4s").</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The head label when thinking failed.</summary>
    public string Interrupted { get; init; } = "Thinking interrupted";

    /// <summary>The head label when status is explicitly <see cref="ReasoningStatus.Idle"/>.</summary>
    public string Ready { get; init; } = "Reasoning ready";

    /// <summary>The time phrase after "Thinking" and "Thought", from whole seconds: "for 7s", "for 1m 5s".</summary>
    public Func<long, string> Duration { get; init; } = static seconds => "for " + FormatWholeTime(seconds);

    /// <summary>The time phrase after "Stopped", from whole seconds: "after 4s".</summary>
    public Func<long, string> After { get; init; } = static seconds => "after " + FormatWholeTime(seconds);

    /// <summary>The footer status text of a finished block.</summary>
    public string Done { get; init; } = "Done";

    /// <summary>The footer status text of a stopped block.</summary>
    public string StoppedStatus { get; init; } = "Stopped";

    /// <summary>The Stop button label while thinking.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The Retry button label when failed.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The optional Replay button label when settled.</summary>
    public string Replay { get; init; } = "Replay";

    /// <summary>The accessible name of the footer Copy button.</summary>
    public string CopyReasoning { get; init; } = "Copy reasoning";

    /// <summary>Screen-reader announcement after copying succeeds.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>Screen-reader announcement when copying fails.</summary>
    public string CopyFailed { get; init; } = "Copy failed";

    /// <summary>The accessible action phrase on the head button when collapsed.</summary>
    public string Show { get; init; } = "Show reasoning";

    /// <summary>The accessible action phrase on the head button when expanded.</summary>
    public string Hide { get; init; } = "Hide reasoning";

    /// <summary>Fallback error message when <see cref="ReasoningBlock.ErrorText"/> is empty.</summary>
    public string ErrorFallback { get; init; } = "The reasoning stream stopped unexpectedly.";

    internal static string FormatWholeTime(long seconds)
    {
        long s = Math.Max(0, seconds);
        if (s < 60)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{s}s");
        }
        return string.Create(CultureInfo.InvariantCulture, $"{s / 60}m {s % 60}s");
    }
}
