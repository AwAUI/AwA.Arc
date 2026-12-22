using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="TldrToggle"/> shows or announces, in English by default (1:1 port of official
/// <c>TKCode.Arc.TldrToggleLabels</c>). Replace the whole object to localize or reword.
/// </summary>
public sealed class TldrToggleLabels
{
    /// <summary>The English defaults.</summary>
    public static TldrToggleLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static TldrToggleLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static TldrToggleLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static TldrToggleLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new TldrToggleLabels
        {
            Full = ArcLocalization.Text(localization, "arc.TldrToggle.Full", d.Full),
            Summary = ArcLocalization.Text(localization, "arc.TldrToggle.Summary", d.Summary),
            KeyPoints = ArcLocalization.Text(localization, "arc.TldrToggle.KeyPoints", d.KeyPoints),
            ModeGroup = ArcLocalization.Text(localization, "arc.TldrToggle.ModeGroup", d.ModeGroup),
            Length = ArcLocalization.Text(localization, "arc.TldrToggle.Length", d.Length),
            LengthValue = (mode, length) => mode == TldrMode.KeyPoints
                ? ArcLocalization.Text(localization, "arc.TldrToggle.LengthValuePoints", "{0} points",
                    TldrToggleToken.PointCountFor(length))
                : ArcLocalization.Text(localization, "arc.TldrToggle.LengthValueWords", "~{0} words",
                    TldrToggleToken.TargetWordsFor(length)),
            ReadingTime = minutes => ArcLocalization.Text(localization, "arc.TldrToggle.ReadingTime", "{0} min read", minutes),
            Reading = ArcLocalization.Text(localization, "arc.TldrToggle.Reading", d.Reading),
            Thinking = ArcLocalization.Text(localization, "arc.TldrToggle.Thinking", d.Thinking),
            Writing = ArcLocalization.Text(localization, "arc.TldrToggle.Writing", d.Writing),
            FullArticle = ArcLocalization.Text(localization, "arc.TldrToggle.FullArticle", d.FullArticle),
            Words = words => words == 1
                ? ArcLocalization.Text(localization, "arc.TldrToggle.WordsOne", "1 word")
                : ArcLocalization.Text(localization, "arc.TldrToggle.Words", "{0} words", words),
            Points = points => points == 1
                ? ArcLocalization.Text(localization, "arc.TldrToggle.PointsOne", "1 key point")
                : ArcLocalization.Text(localization, "arc.TldrToggle.Points", "{0} key points", points),
            Stopped = ArcLocalization.Text(localization, "arc.TldrToggle.Stopped", d.Stopped),
            Failed = ArcLocalization.Text(localization, "arc.TldrToggle.Failed", d.Failed),
            Stop = ArcLocalization.Text(localization, "arc.TldrToggle.Stop", d.Stop),
            Regenerate = ArcLocalization.Text(localization, "arc.TldrToggle.Regenerate", d.Regenerate),
            Copy = ArcLocalization.Text(localization, "arc.TldrToggle.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.TldrToggle.Copied", d.Copied),
            TryAgain = ArcLocalization.Text(localization, "arc.TldrToggle.TryAgain", d.TryAgain),
            FailedMessage = ArcLocalization.Text(localization, "arc.TldrToggle.FailedMessage", d.FailedMessage),
            StoppedEarly = ArcLocalization.Text(localization, "arc.TldrToggle.StoppedEarly", d.StoppedEarly),
            Empty = ArcLocalization.Text(localization, "arc.TldrToggle.Empty", d.Empty),
            JumpTo = (number, point) => ArcLocalization.Text(localization, "arc.TldrToggle.JumpTo", "Jump to paragraph {0}: {1}", number, point),
            JumpTip = number => ArcLocalization.Text(localization, "arc.TldrToggle.JumpTip", "Jump to paragraph {0}", number),
            Summarizing = model => string.IsNullOrWhiteSpace(model)
                ? ArcLocalization.Text(localization, "arc.TldrToggle.Summarizing", "Summarizing")
                : ArcLocalization.Text(localization, "arc.TldrToggle.SummarizingWith", "Summarizing with {0}", model),
            SummaryReady = words => ArcLocalization.Text(localization, "arc.TldrToggle.SummaryReady", "Summary ready, {0} words", words),
            PointsReady = points => ArcLocalization.Text(localization, "arc.TldrToggle.PointsReady", "{0} key points ready", points),
            Simulated = ArcLocalization.Text(localization, "arc.TldrToggle.Simulated", d.Simulated),
            ReductionPill = (articleWords, summaryWords) =>
            {
                if (articleWords <= 0 || summaryWords <= 0 || summaryWords >= articleWords) return string.Empty;
                int pct = Math.Clamp((int)Math.Round((1.0 - summaryWords / (double)articleWords) * 100.0), 1, 99);
                double savedSeconds = (articleWords - summaryWords) * 60.0 / TldrToggleToken.WordsPerMinute;
                if (savedSeconds >= 60.0)
                {
                    int mins = Math.Max(1, (int)Math.Round(savedSeconds / 60.0));
                    return ArcLocalization.Text(localization, "arc.TldrToggle.ReductionPillMinutes",
                        "-{0}% · ~{1} min saved", pct, mins);
                }
                int secs = Math.Max(5, (int)(Math.Round(savedSeconds / 5.0) * 5.0));
                return ArcLocalization.Text(localization, "arc.TldrToggle.ReductionPillSeconds",
                    "-{0}% · ~{1}s saved", pct, secs);
            },
        };
    }

    /// <summary>The mode switch's segment for the article.</summary>
    public string Full { get; init; } = "Full";

    /// <summary>The mode switch's segment for the summary.</summary>
    public string Summary { get; init; } = "Summary";

    /// <summary>The mode switch's segment for the key points.</summary>
    public string KeyPoints { get; init; } = "Key points";

    /// <summary>The accessible name of the mode switch.</summary>
    public string ModeGroup { get; init; } = "Reading mode";

    /// <summary>The length slider's label.</summary>
    public string Length { get; init; } = "Length";

    /// <summary>The length slider's value, shown and spoken: "~60 words" for a summary, "4 points" for key points.</summary>
    public Func<TldrMode, int, string> LengthValue { get; init; } = static (mode, length) => mode == TldrMode.KeyPoints
        ? TldrToggleToken.PointCountFor(length).ToString(CultureInfo.InvariantCulture) + " points"
        : "~" + TldrToggleToken.TargetWordsFor(length).ToString(CultureInfo.InvariantCulture) + " words";

    /// <summary>The worked-out reading time from whole minutes: "5 min read".</summary>
    public Func<int, string> ReadingTime { get; init; } = static minutes =>
        minutes.ToString(CultureInfo.InvariantCulture) + " min read";

    /// <summary>The shimmering line in the body while the model thinks.</summary>
    public string Reading { get; init; } = "Reading the article";

    /// <summary>The footer while the model thinks.</summary>
    public string Thinking { get; init; } = "Thinking";

    /// <summary>The footer's shimmering label while text arrives.</summary>
    public string Writing { get; init; } = "Writing";

    /// <summary>The footer in Full mode.</summary>
    public string FullArticle { get; init; } = "Full article";

    /// <summary>The footer of a finished summary, from its words: "58 words".</summary>
    public Func<int, string> Words { get; init; } = static words =>
        words == 1 ? "1 word" : words.ToString(CultureInfo.InvariantCulture) + " words";

    /// <summary>The footer of a finished list, from its points: "4 key points".</summary>
    public Func<int, string> Points { get; init; } = static points =>
        points == 1 ? "1 key point" : points.ToString(CultureInfo.InvariantCulture) + " key points";

    /// <summary>The footer of a stopped result.</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The footer of a failed result.</summary>
    public string Failed { get; init; } = "Failed";

    /// <summary>The Stop button while a result streams.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The name and tooltip of the regenerate button.</summary>
    public string Regenerate { get; init; } = "Regenerate";

    /// <summary>The name of the copy button.</summary>
    public string Copy { get; init; } = "Copy";

    /// <summary>The label shown while the copy confirmation holds.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>The button of a failed result.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The message of a failure that carries none.</summary>
    public string FailedMessage { get; init; } = "The summary could not be made.";

    /// <summary>The body of a result stopped before any text arrived.</summary>
    public string StoppedEarly { get; init; } = "Stopped before any text arrived.";

    /// <summary>The body of an article with no paragraphs.</summary>
    public string Empty { get; init; } = "This article has no text to summarize yet.";

    /// <summary>The name of a key point's jump link, from the paragraph's number and the point.</summary>
    public Func<int, string, string> JumpTo { get; init; } = static (number, point) =>
        "Jump to paragraph " + number.ToString(CultureInfo.InvariantCulture) + ": " + point;

    /// <summary>The tooltip of a key point's jump link: "Jump to paragraph 3".</summary>
    public Func<int, string> JumpTip { get; init; } = static number =>
        "Jump to paragraph " + number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Announced when a run starts, from the model's name.</summary>
    public Func<string, string> Summarizing { get; init; } = static model =>
        string.IsNullOrWhiteSpace(model) ? "Summarizing" : "Summarizing with " + model;

    /// <summary>Announced when a summary is done, from its words.</summary>
    public Func<int, string> SummaryReady { get; init; } = static words =>
        "Summary ready, " + words.ToString(CultureInfo.InvariantCulture) + " words";

    /// <summary>Announced when a list is done, from its points.</summary>
    public Func<int, string> PointsReady { get; init; } = static points =>
        points.ToString(CultureInfo.InvariantCulture) + " key points ready";

    /// <summary>Added to announcements and error text while the built-in simulation runs.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was sent";

    /// <summary>
    /// Formats the word/reading-time reduction pill shown when a summary or key-points view compresses the full article.
    /// </summary>
    public Func<int, int, string> ReductionPill { get; init; } = static (articleWords, summaryWords) =>
    {
        if (articleWords <= 0 || summaryWords <= 0 || summaryWords >= articleWords)
        {
            return string.Empty;
        }
        int pct = Math.Clamp((int)Math.Round((1.0 - summaryWords / (double)articleWords) * 100.0), 1, 99);
        double savedSeconds = (articleWords - summaryWords) * 60.0 / TldrToggleToken.WordsPerMinute;
        if (savedSeconds >= 60.0)
        {
            int mins = Math.Max(1, (int)Math.Round(savedSeconds / 60.0));
            return FormattableString.Invariant($"-{pct}% · ~{mins} min saved");
        }
        int secs = Math.Max(5, (int)(Math.Round(savedSeconds / 5.0) * 5.0));
        return FormattableString.Invariant($"-{pct}% · ~{secs}s saved");
    };
}
