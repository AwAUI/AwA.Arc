using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="PixelMascot"/> says, in English by default: the accessible label for each status, where
/// <c>{0}</c> is the assistant's name. Replace the whole object to localize or reword.
/// </summary>
public sealed class PixelMascotLabels
{
    /// <summary>The English defaults.</summary>
    public static PixelMascotLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static PixelMascotLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static PixelMascotLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static PixelMascotLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new PixelMascotLabels
        {
            Idle = ArcLocalization.Text(localization, "arc.PixelMascot.Idle", d.Idle),
            Thinking = ArcLocalization.Text(localization, "arc.PixelMascot.Thinking", d.Thinking),
            Writing = ArcLocalization.Text(localization, "arc.PixelMascot.Writing", d.Writing),
            Done = ArcLocalization.Text(localization, "arc.PixelMascot.Done", d.Done),
            Error = ArcLocalization.Text(localization, "arc.PixelMascot.Error", d.Error),
        };
    }

    /// <summary>The label while idle ("Assistant is idle").</summary>
    public string Idle { get; init; } = "{0} is idle";

    /// <summary>The label while thinking ("Assistant is thinking").</summary>
    public string Thinking { get; init; } = "{0} is thinking";

    /// <summary>The label while writing ("Assistant is writing").</summary>
    public string Writing { get; init; } = "{0} is writing";

    /// <summary>The label once done ("Assistant is done").</summary>
    public string Done { get; init; } = "{0} is done";

    /// <summary>The label after a failure ("Assistant ran into an error").</summary>
    public string Error { get; init; } = "{0} ran into an error";

    /// <summary>The label for a status, with the assistant's name filled in.</summary>
    public string Describe(string name, PixelMascotStatus status)
    {
        var template = status switch
        {
            PixelMascotStatus.Thinking => Thinking,
            PixelMascotStatus.Writing => Writing,
            PixelMascotStatus.Done => Done,
            PixelMascotStatus.Error => Error,
            _ => Idle,
        };
        return string.Format(CultureInfo.CurrentCulture, template, name);
    }

    /// <summary>Allocation-free canonical short display name for a <see cref="PixelMascotStatus"/>.</summary>
    public static string ShortName(PixelMascotStatus status) => status switch
    {
        PixelMascotStatus.Thinking => "Thinking",
        PixelMascotStatus.Writing => "Writing",
        PixelMascotStatus.Done => "Done",
        PixelMascotStatus.Error => "Error",
        _ => "Idle",
    };
}
