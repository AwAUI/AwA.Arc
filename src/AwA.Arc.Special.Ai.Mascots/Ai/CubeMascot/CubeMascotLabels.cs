using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word a <see cref="CubeMascot"/> speaks, in English by default: the status words and the pattern that joins
/// them with the assistant's name into the accessible label ("Assistant, thinking"). Replace the instance (or set its
/// properties) to translate or reword.
/// </summary>
public sealed class CubeMascotLabels
{
    /// <summary>Shared default English labels instance.</summary>
    internal static readonly CubeMascotLabels Default = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static CubeMascotLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static CubeMascotLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static CubeMascotLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new CubeMascotLabels
        {
            Idle = ArcLocalization.Text(localization, "arc.CubeMascot.Idle", d.Idle),
            Thinking = ArcLocalization.Text(localization, "arc.CubeMascot.Thinking", d.Thinking),
            Writing = ArcLocalization.Text(localization, "arc.CubeMascot.Writing", d.Writing),
            Done = ArcLocalization.Text(localization, "arc.CubeMascot.Done", d.Done),
            Error = ArcLocalization.Text(localization, "arc.CubeMascot.Error", d.Error),
            LabelFormat = ArcLocalization.Text(localization, "arc.CubeMascot.LabelFormat", d.LabelFormat),
        };
    }

    /// <summary>The status word while idle.</summary>
    public string Idle { get; set; } = "idle";

    /// <summary>The status word while thinking.</summary>
    public string Thinking { get; set; } = "thinking";

    /// <summary>The status word while writing.</summary>
    public string Writing { get; set; } = "writing";

    /// <summary>The status word once done.</summary>
    public string Done { get; set; } = "done";

    /// <summary>The status word after an error.</summary>
    public string Error { get; set; } = "error";

    /// <summary>The accessible label pattern: {0} is the assistant's name, {1} the status word.</summary>
    public string LabelFormat { get; set; } = "{0}, {1}";

    /// <summary>The status word for <paramref name="status"/>.</summary>
    public string WordFor(CubeMascotStatus status) => status switch
    {
        CubeMascotStatus.Thinking => Thinking,
        CubeMascotStatus.Writing => Writing,
        CubeMascotStatus.Done => Done,
        CubeMascotStatus.Error => Error,
        _ => Idle,
    };

    /// <summary>The accessible label for <paramref name="name"/> in <paramref name="status"/> ("Assistant, thinking").</summary>
    public string LabelFor(string name, CubeMascotStatus status)
    {
        var word = WordFor(status);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, LabelFormat ?? "{0}, {1}", name, word);
        }
        catch (FormatException)
        {
            return name + ", " + word;
        }
    }
}
