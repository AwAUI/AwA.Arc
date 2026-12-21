using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Live phase of a <see cref="ChargeSession"/>.</summary>
public enum ChargeSessionState
{
    /// <summary>Power flows and the pack fills toward the limit.</summary>
    Charging,

    /// <summary>Charging was stopped; the flow drains and the session waits for <see cref="ChargeSession.Resume"/>.</summary>
    Stopped,

    /// <summary>The pack reached the limit (or the limit was set at or under the charge).</summary>
    Complete,

    /// <summary>Legacy compatibility value (not produced by the live session state machine).</summary>
    Tapering,

    /// <summary>Legacy compatibility value (see <see cref="Stopped"/>).</summary>
    Paused,
}

/// <summary>The session's figures at one moment: what <see cref="ChargeSession.StateChanged"/> reports.</summary>
/// <param name="Charge">State of charge in percent.</param>
/// <param name="EnergyAdded">Energy added this session in kWh.</param>
/// <param name="Cost">Cost of the energy added, in the session currency.</param>
/// <param name="Limit">The charge limit in percent.</param>
public sealed record ChargeSessionDetail(double Charge, double EnergyAdded, decimal Cost, double Limit);

/// <summary>Arguments of <see cref="ChargeSession.StateChanged"/>.</summary>
public sealed class ChargeSessionStateChangedEventArgs : EventArgs
{
    public ChargeSessionStateChangedEventArgs(
        ChargeSessionState state,
        ChargeSessionState previousState,
        bool isNewSession,
        ChargeSessionDetail detail)
    {
        State = state;
        PreviousState = previousState;
        IsNewSession = isNewSession;
        Detail = detail;
    }

    /// <summary>The new state.</summary>
    public ChargeSessionState State { get; }

    /// <summary>The state before the change.</summary>
    public ChargeSessionState PreviousState { get; }

    /// <summary>Whether a new session started (charge back to the start, energy and cost back to zero).</summary>
    public bool IsNewSession { get; }

    /// <summary>Charge, energy, cost and limit at the moment of the change.</summary>
    public ChargeSessionDetail Detail { get; }
}

/// <summary>Arguments of <see cref="ChargeSession.LimitChanged"/>.</summary>
public sealed class ChargeSessionLimitChangedEventArgs : EventArgs
{
    public ChargeSessionLimitChangedEventArgs(double limit)
    {
        Limit = limit;
    }

    /// <summary>The settled limit in percent.</summary>
    public double Limit { get; }
}

/// <summary>
/// Every word a <see cref="ChargeSession"/> shows or announces, in English by default. Replace the instance (or set its
/// properties) to translate or reword; texts with numbers are functions so that the word order can change.
/// </summary>
public sealed class ChargeSessionLabels
{
    /// <summary>Default shared English labels instance.</summary>
    public static ChargeSessionLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ChargeSessionLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ChargeSessionLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ChargeSessionLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ChargeSessionLabels
        {
            Charging = ArcLocalization.Text(localization, "arc.ChargeSession.Charging", d.Charging),
            Stopped = ArcLocalization.Text(localization, "arc.ChargeSession.Stopped", d.Stopped),
            Complete = ArcLocalization.Text(localization, "arc.ChargeSession.Complete", d.Complete),
            Stop = ArcLocalization.Text(localization, "arc.ChargeSession.Stop", d.Stop),
            Resume = ArcLocalization.Text(localization, "arc.ChargeSession.Resume", d.Resume),
            NewSession = ArcLocalization.Text(localization, "arc.ChargeSession.NewSession", d.NewSession),
            CurveTitle = ArcLocalization.Text(localization, "arc.ChargeSession.CurveTitle", d.CurveTitle),
            CurveReading = (power, charge) => ArcLocalization.Text(
                localization, "arc.ChargeSession.CurveReading", "{0} at {1}", power, charge),
            Percent = value => ArcLocalization.Text(localization, "arc.ChargeSession.Percent", "{0}%", value),
            Power = value => ArcLocalization.Text(localization, "arc.ChargeSession.Power", "{0} kW", value),
            Energy = value => ArcLocalization.Text(localization, "arc.ChargeSession.Energy", "{0} kWh", value),
            PowerStat = ArcLocalization.Text(localization, "arc.ChargeSession.PowerStat", d.PowerStat),
            EnergyStat = ArcLocalization.Text(localization, "arc.ChargeSession.EnergyStat", d.EnergyStat),
            TimeStat = limit => ArcLocalization.Text(localization, "arc.ChargeSession.TimeStat", "Time to {0}", limit),
            CostStat = ArcLocalization.Text(localization, "arc.ChargeSession.CostStat", d.CostStat),
            TimePaused = ArcLocalization.Text(localization, "arc.ChargeSession.TimePaused", d.TimePaused),
            TimeDone = ArcLocalization.Text(localization, "arc.ChargeSession.TimeDone", d.TimeDone),
            Time = minutes =>
            {
                if (minutes < 1)
                {
                    return ArcLocalization.Text(localization, "arc.ChargeSession.TimeUnderMinute", "Under 1 min");
                }
                int whole = (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
                return whole < 60
                    ? ArcLocalization.Text(localization, "arc.ChargeSession.TimeMinutes", "{0} min", whole)
                    : ArcLocalization.Text(localization, "arc.ChargeSession.TimeHoursMinutes", "{0} h {1} min",
                        whole / 60, (whole % 60).ToString("00", CultureInfo.CurrentCulture));
            },
            Remaining = minutes =>
            {
                if (minutes < 1)
                {
                    return ArcLocalization.Text(localization, "arc.ChargeSession.RemainingUnderMinute", "under a minute");
                }
                int whole = (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
                if (whole < 60)
                {
                    return whole == 1
                        ? ArcLocalization.Text(localization, "arc.ChargeSession.RemainingOneMinute", "about 1 minute")
                        : ArcLocalization.Text(localization, "arc.ChargeSession.RemainingMinutes", "about {0} minutes", whole);
                }
                int hours = whole / 60;
                int rest = whole % 60;
                if (rest == 0)
                {
                    return hours == 1
                        ? ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutOneHour", "about 1 hour")
                        : ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutHours", "about {0} hours", hours);
                }
                if (rest == 1)
                {
                    return hours == 1
                        ? ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutOneHourOneMinute", "about 1 hour 1 minute")
                        : ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutHoursOneMinute", "about {0} hours 1 minute", hours);
                }
                return hours == 1
                    ? ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutOneHourMinutes", "about 1 hour {0} minutes", rest)
                    : ArcLocalization.Text(localization, "arc.ChargeSession.RemainingAboutHoursMinutes", "about {0} hours {1} minutes", hours, rest);
            },
            Hint = ArcLocalization.Text(localization, "arc.ChargeSession.Hint", d.Hint),
            Limit = ArcLocalization.Text(localization, "arc.ChargeSession.Limit", d.Limit),
            LimitValue = (limit, remaining) => remaining is null
                ? ArcLocalization.Text(localization, "arc.ChargeSession.LimitValue", "Charge limit {0}", limit)
                : ArcLocalization.Text(localization, "arc.ChargeSession.LimitValueWithRemaining",
                    "Charge limit {0}, {1} to go", limit, remaining),
            StoppedAnnouncement = (charge, energy, cost) => ArcLocalization.Text(
                localization, "arc.ChargeSession.StoppedAnnouncement", "Stopped at {0}. {1} added, costing {2}.",
                charge, energy, cost),
            ResumedAnnouncement = limit => ArcLocalization.Text(
                localization, "arc.ChargeSession.ResumedAnnouncement", "Charging again, up to {0}.", limit),
            CompleteAnnouncement = (charge, energy, cost) => ArcLocalization.Text(
                localization, "arc.ChargeSession.CompleteAnnouncement", "Reached {0}. {1} added, costing {2}.",
                charge, energy, cost),
            NewSessionAnnouncement = (start, limit) => ArcLocalization.Text(
                localization, "arc.ChargeSession.NewSessionAnnouncement", "New session from {0}, up to {1}.", start, limit),
            LimitAnnouncement = (limit, remaining) =>
            {
                if (remaining is null)
                {
                    return ArcLocalization.Text(localization, "arc.ChargeSession.LimitAnnouncement", "Limit set to {0}.", limit);
                }
                string capitalized = remaining.Length > 0
                    ? char.ToUpperInvariant(remaining[0]) + remaining[1..]
                    : remaining;
                return ArcLocalization.Text(localization, "arc.ChargeSession.LimitAnnouncementWithRemaining",
                    "Limit set to {0}. {1} to go at full power.", limit, capitalized);
            },
        };
    }

    /// <summary>The status line while charging.</summary>
    public string Charging { get; set; } = "Charging";

    /// <summary>The status line after Stop.</summary>
    public string Stopped { get; set; } = "Stopped";

    /// <summary>The status line once the limit is reached.</summary>
    public string Complete { get; set; } = "Limit reached";

    /// <summary>The action button while charging.</summary>
    public string Stop { get; set; } = "Stop charging";

    /// <summary>The action button after Stop.</summary>
    public string Resume { get; set; } = "Resume charging";

    /// <summary>The action button once the limit is reached.</summary>
    public string NewSession { get; set; } = "Start new session";

    /// <summary>The heading over the curve, also its accessible name.</summary>
    public string CurveTitle { get; set; } = "Charge curve";

    /// <summary>The reading beside the curve heading: power and charge, "150 kW at 40%".</summary>
    public Func<string, string, string> CurveReading { get; set; } = static (power, charge) => $"{power} at {charge}";

    /// <summary>A percentage: the whole number, "80%".</summary>
    public Func<string, string> Percent { get; set; } = static value => $"{value}%";

    /// <summary>A power: the number, "150 kW".</summary>
    public Func<string, string> Power { get; set; } = static value => $"{value} kW";

    /// <summary>An energy: the number with one decimal, "22.8 kWh".</summary>
    public Func<string, string> Energy { get; set; } = static value => $"{value} kWh";

    /// <summary>The power stat's name.</summary>
    public string PowerStat { get; set; } = "Power";

    /// <summary>The energy stat's name.</summary>
    public string EnergyStat { get; set; } = "Energy added";

    /// <summary>The time stat's name: the limit, "Time to 80%".</summary>
    public Func<string, string> TimeStat { get; set; } = static limit => $"Time to {limit}";

    /// <summary>The cost stat's name.</summary>
    public string CostStat { get; set; } = "Cost";

    /// <summary>The time stat while stopped.</summary>
    public string TimePaused { get; set; } = "Paused";

    /// <summary>The time stat once the limit is reached.</summary>
    public string TimeDone { get; set; } = "Done";

    /// <summary>
    /// The time stat while charging: minutes at full power, "Under 1 min", "23 min", "1 h 05 min".
    /// </summary>
    public Func<double, string> Time { get; set; } = static minutes =>
    {
        if (minutes < 1)
        {
            return "Under 1 min";
        }
        int whole = (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
        return whole < 60 ? $"{whole} min" : $"{whole / 60} h {whole % 60:00} min";
    };

    /// <summary>
    /// The time left in words for the limit's value text and announcement.
    /// </summary>
    public Func<double, string> Remaining { get; set; } = static minutes =>
    {
        if (minutes < 1)
        {
            return "under a minute";
        }
        int whole = (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
        if (whole < 60)
        {
            return whole == 1 ? "about 1 minute" : $"about {whole} minutes";
        }
        int hours = whole / 60;
        int rest = whole % 60;
        string h = hours == 1 ? "1 hour" : $"{hours} hours";
        return rest switch
        {
            0 => $"about {h}",
            1 => $"about {h} 1 minute",
            _ => $"about {h} {rest} minutes",
        };
    };

    /// <summary>The hint under the card, which also describes the limit marker.</summary>
    public string Hint { get; set; } = "Drag on the battery or the curve to choose where charging stops.";

    /// <summary>The limit marker's accessible name.</summary>
    public string Limit { get; set; } = "Charge limit";

    /// <summary>
    /// The limit marker's value text: the limit and, while it is above the charge, the time left in words (else null).
    /// </summary>
    public Func<string, string?, string> LimitValue { get; set; } =
        static (limit, remaining) => remaining is null ? $"Charge limit {limit}" : $"Charge limit {limit}, {remaining} to go";

    /// <summary>Announced on Stop.</summary>
    public Func<string, string, string, string> StoppedAnnouncement { get; set; } =
        static (charge, energy, cost) => $"Stopped at {charge}. {energy} added, costing {cost}.";

    /// <summary>Announced on Resume or when a raised limit restarts charging.</summary>
    public Func<string, string> ResumedAnnouncement { get; set; } = static limit => $"Charging again, up to {limit}.";

    /// <summary>Announced when the limit is reached.</summary>
    public Func<string, string, string, string> CompleteAnnouncement { get; set; } =
        static (charge, energy, cost) => $"Reached {charge}. {energy} added, costing {cost}.";

    /// <summary>Announced on Start new session.</summary>
    public Func<string, string, string> NewSessionAnnouncement { get; set; } =
        static (start, limit) => $"New session from {start}, up to {limit}.";

    /// <summary>Announced when a limit change settles.</summary>
    public Func<string, string?, string> LimitAnnouncement { get; set; } = static (limit, remaining) =>
        remaining is null
            ? $"Limit set to {limit}."
            : $"Limit set to {limit}. {char.ToUpperInvariant(remaining[0])}{remaining[1..]} to go at full power.";
}

/// <summary>
/// One invented charging setup for <see cref="ChargeSession"/>: the names and numbers a card is configured with.
/// </summary>
public sealed record ChargeSessionSample(
    string Title,
    string Location,
    double Capacity,
    double MaxPower,
    double StartCharge,
    double DefaultLimit,
    double TaperAt,
    decimal Rate,
    string Currency,
    string Locale)
{
    /// <summary>Copies the setup onto <paramref name="card"/> and starts a new session with it.</summary>
    public void ApplyTo(ChargeSession card)
    {
        ArgumentNullException.ThrowIfNull(card);
        card.Title = Title;
        card.Location = Location;
        card.Capacity = Capacity;
        card.MaxPower = MaxPower;
        card.StartCharge = StartCharge;
        card.TaperAt = TaperAt;
        card.Rate = Rate;
        card.Currency = Currency;
        card.Locale = Locale;
        card.Limit = DefaultLimit;
        card.StartNewSession();
    }
}

/// <summary>Invented setups for the <see cref="ChargeSession"/> demos and tests.</summary>
public static class ChargeSessionSamples
{
    /// <summary>A rapid public charger: the card's defaults (82 kWh, 180 kW, from 28% to 80%, USD).</summary>
    public static ChargeSessionSample RapidPoint { get; } =
        new("Bay 6 rapid point", "Lantern Quay depot, 180 kW", 82, 180, 28, 80, 55, 0.39m, "USD", "en-US");

    /// <summary>A depot charger for a delivery van, priced in euros with German number formats.</summary>
    public static ChargeSessionSample FleetVan { get; } =
        new("Fleet van 14", "Westbrook yard, 50 kW", 64, 50, 15, 90, 55, 0.31m, "EUR", "de-DE");

    /// <summary>A small device on a desk dock: tenths of a kWh and a very long time to the limit.</summary>
    public static ChargeSessionSample LaptopDock { get; } =
        new("Studio laptop dock", "Desk 3, 0.1 kW", 0.1, 0.1, 20, 100, 80, 0.30m, "GBP", "en-GB");
}
