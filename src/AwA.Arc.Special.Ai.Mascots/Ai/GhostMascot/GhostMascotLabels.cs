using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word a <see cref="GhostMascot"/> speaks, in English by default: the status words of its accessible label and
/// the pattern that joins the assistant's name to them ("Assistant, thinking"). Replace the instance (or set its
/// properties) to translate or reword.
/// </summary>
public sealed class GhostMascotLabels
{
    /// <summary>Shared default English labels instance.</summary>
    internal static readonly GhostMascotLabels Default = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static GhostMascotLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static GhostMascotLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static GhostMascotLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new GhostMascotLabels
        {
            Idle = ArcLocalization.Text(localization, "arc.GhostMascot.Idle", d.Idle),
            Listening = ArcLocalization.Text(localization, "arc.GhostMascot.Listening", d.Listening),
            Thinking = ArcLocalization.Text(localization, "arc.GhostMascot.Thinking", d.Thinking),
            Writing = ArcLocalization.Text(localization, "arc.GhostMascot.Writing", d.Writing),
            Done = ArcLocalization.Text(localization, "arc.GhostMascot.Done", d.Done),
            Error = ArcLocalization.Text(localization, "arc.GhostMascot.Error", d.Error),
            Sleeping = ArcLocalization.Text(localization, "arc.GhostMascot.Sleeping", d.Sleeping),
            LabelFormat = ArcLocalization.Text(localization, "arc.GhostMascot.LabelFormat", d.LabelFormat),
        };
    }

    /// <summary>The status word while idle.</summary>
    public string Idle { get; set; } = "idle";

    /// <summary>The status word while listening.</summary>
    public string Listening { get; set; } = "listening";

    /// <summary>The status word while thinking.</summary>
    public string Thinking { get; set; } = "thinking";

    /// <summary>The status word while writing.</summary>
    public string Writing { get; set; } = "writing";

    /// <summary>The status word once done.</summary>
    public string Done { get; set; } = "done";

    /// <summary>The status word after an error.</summary>
    public string Error { get; set; } = "error";

    /// <summary>The status word while sleeping.</summary>
    public string Sleeping { get; set; } = "sleeping";

    /// <summary>The accessible label pattern: <c>{0}</c> is the assistant's name, <c>{1}</c> the status word.</summary>
    public string LabelFormat { get; set; } = "{0}, {1}";

    /// <summary>The status word for <paramref name="status"/>.</summary>
    public string WordFor(GhostMascotStatus status) => status switch
    {
        GhostMascotStatus.Listening => Listening,
        GhostMascotStatus.Thinking => Thinking,
        GhostMascotStatus.Writing => Writing,
        GhostMascotStatus.Done => Done,
        GhostMascotStatus.Error => Error,
        GhostMascotStatus.Sleeping => Sleeping,
        _ => Idle,
    };

    /// <summary>The accessible label for <paramref name="name"/> in <paramref name="status"/> ("Assistant, thinking").</summary>
    public string LabelFor(string name, GhostMascotStatus status)
    {
        var word = WordFor(status);
        try
        {
            return string.Format(LabelFormat ?? "{0}, {1}", name, word);
        }
        catch (FormatException)
        {
            return name + ", " + word;
        }
    }
}
