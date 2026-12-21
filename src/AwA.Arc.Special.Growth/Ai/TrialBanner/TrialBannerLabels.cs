using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="TrialBanner"/> shows or says, in English by default
/// (1:1 port of official <c>TKCode.Arc.TrialBannerLabels</c>).
/// Replace the whole object to localize or reword; lines that carry values are format functions.
/// Dates are local calendar days.
/// </summary>
public sealed class TrialBannerLabels
{
    private static readonly CultureInfo s_english = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>The English defaults.</summary>
    public static TrialBannerLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static TrialBannerLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static TrialBannerLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static TrialBannerLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        var culture = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        string dateFormat = ArcLocalization.Text(localization, "arc.TrialBanner.Date", "MMM d");
        string weekdayFormat = ArcLocalization.Text(localization, "arc.TrialBanner.Weekday", "dddd");
        CultureInfo dateCulture = string.Equals(dateFormat, "MMM d", StringComparison.Ordinal) ? s_english : culture;
        return new TrialBannerLabels
        {
            Days = days => days == 1
                ? ArcLocalization.Text(localization, "arc.TrialBanner.DaysOne", "1 day")
                : ArcLocalization.Text(localization, "arc.TrialBanner.Days", "{0} days", days.ToString(CultureInfo.InvariantCulture)),
            Date = date => date.ToString(dateFormat, dateCulture),
            Weekday = date =>
            {
                if (!string.Equals(weekdayFormat, "dddd", StringComparison.Ordinal))
                {
                    return date.ToString(weekdayFormat, culture);
                }
                return date.DayOfWeek switch
                {
                    DayOfWeek.Sunday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdaySunday", "Sunday"),
                    DayOfWeek.Monday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdayMonday", "Monday"),
                    DayOfWeek.Tuesday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdayTuesday", "Tuesday"),
                    DayOfWeek.Wednesday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdayWednesday", "Wednesday"),
                    DayOfWeek.Thursday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdayThursday", "Thursday"),
                    DayOfWeek.Friday => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdayFriday", "Friday"),
                    _ => ArcLocalization.Text(localization, "arc.TrialBanner.WeekdaySaturday", "Saturday"),
                };
            },
            EndsToday = ArcLocalization.Text(localization, "arc.TrialBanner.EndsToday", d.EndsToday),
            EndsTomorrow = ArcLocalization.Text(localization, "arc.TrialBanner.EndsTomorrow", d.EndsTomorrow),
            Region = plan => string.IsNullOrWhiteSpace(plan)
                ? ArcLocalization.Text(localization, "arc.TrialBanner.RegionNoPlan", "Trial")
                : ArcLocalization.Text(localization, "arc.TrialBanner.Region", "{0} trial", plan),
            EmptyTitle = ArcLocalization.Text(localization, "arc.TrialBanner.EmptyTitle", d.EmptyTitle),
            EmptyPill = ArcLocalization.Text(localization, "arc.TrialBanner.EmptyPill", d.EmptyPill),
            DefaultWorkspace = ArcLocalization.Text(localization, "arc.TrialBanner.DefaultWorkspace", d.DefaultWorkspace),
            ActiveTitle = (days, plan) => ArcLocalization.Text(localization, "arc.TrialBanner.ActiveTitle", "{0} left in your {1} trial", days, plan),
            ActiveDetail = (loss, date) => string.IsNullOrWhiteSpace(loss)
                ? ArcLocalization.Text(localization, "arc.TrialBanner.ActiveDetailNoLoss",
                    "Add a payment method before {0} to keep your team unlocked.", date)
                : ArcLocalization.Text(localization, "arc.TrialBanner.ActiveDetail", "Keep {0} after {1}.", loss, date),
            WarningTitle = (plan, day) => ArcLocalization.Text(localization, "arc.TrialBanner.WarningTitle", "Your {0} trial ends {1}", plan, day),
            WarningDetail = (days, loss) =>
            {
                string prefix = days <= 0
                    ? ArcLocalization.Text(localization, "arc.TrialBanner.WarningDetailPrefixLessThanDay", "Less than a day left")
                    : days == 1
                        ? ArcLocalization.Text(localization, "arc.TrialBanner.WarningDetailPrefixOneDay", "1 day left")
                        : ArcLocalization.Text(localization, "arc.TrialBanner.WarningDetailPrefixDays", "{0} days left", days);
                return string.IsNullOrWhiteSpace(loss)
                    ? ArcLocalization.Text(localization, "arc.TrialBanner.WarningDetailAddPayment", "{0} to add a payment method.", prefix)
                    : ArcLocalization.Text(localization, "arc.TrialBanner.WarningDetailKeep", "{0} to keep {1}.", prefix, loss);
            },
            ExpiredTitle = plan => ArcLocalization.Text(localization, "arc.TrialBanner.ExpiredTitle", "Your {0} trial has ended", plan),
            ExpiredDetail = (workspace, loss) => string.IsNullOrWhiteSpace(loss)
                ? ArcLocalization.Text(localization, "arc.TrialBanner.ExpiredDetailNoLoss",
                    "Add a payment method to restore paused team capabilities.")
                : ArcLocalization.Text(localization, "arc.TrialBanner.ExpiredDetail", "Add a payment method to get {0} back.", loss),
            UpgradedTitle = plan => ArcLocalization.Text(localization, "arc.TrialBanner.UpgradedTitle", "You're on {0}", plan),
            UpgradedDetail = (workspace, loss) => string.IsNullOrWhiteSpace(loss)
                ? ArcLocalization.Text(localization, "arc.TrialBanner.UpgradedDetailNoLoss",
                    "Payment method on file. {0} remains unlocked.", workspace)
                : ArcLocalization.Text(localization, "arc.TrialBanner.UpgradedDetail",
                    "Payment method on file. {0} keeps {1}.", workspace, loss),
            CardActive = (days, date) => ArcLocalization.Text(localization, "arc.TrialBanner.CardActive", "{0} left · ends {1}", days, date),
            CardWarning = (day, date) => ArcLocalization.Text(localization, "arc.TrialBanner.CardWarning", "Ends {0}, {1}", day, date),
            CardExpired = date => ArcLocalization.Text(localization, "arc.TrialBanner.CardExpired", "Ended {0}", date),
            CardUpgraded = plan => ArcLocalization.Text(localization, "arc.TrialBanner.CardUpgraded", "Upgraded to {0}", plan),
            KeepLead = ArcLocalization.Text(localization, "arc.TrialBanner.KeepLead", d.KeepLead),
            LostLead = workspace => ArcLocalization.Text(localization, "arc.TrialBanner.LostLead", "{0} lost access to:", workspace),
            KeptLead = workspace => ArcLocalization.Text(localization, "arc.TrialBanner.KeptLead", "{0} keeps:", workspace),
            PillActive = days => ArcLocalization.Text(localization, "arc.TrialBanner.PillActive", "{0} left", days),
            PillWarning = day => ArcLocalization.Text(localization, "arc.TrialBanner.PillWarning", "Ends {0}", day),
            PillExpired = ArcLocalization.Text(localization, "arc.TrialBanner.PillExpired", d.PillExpired),
            PillUpgraded = plan => ArcLocalization.Text(localization, "arc.TrialBanner.PillUpgraded", "{0}", plan),
            OpenDetails = ArcLocalization.Text(localization, "arc.TrialBanner.OpenDetails", d.OpenDetails),
            AddPayment = ArcLocalization.Text(localization, "arc.TrialBanner.AddPayment", d.AddPayment),
            TryAgain = ArcLocalization.Text(localization, "arc.TrialBanner.TryAgain", d.TryAgain),
            ComparePlans = ArcLocalization.Text(localization, "arc.TrialBanner.ComparePlans", d.ComparePlans),
            ManageBilling = ArcLocalization.Text(localization, "arc.TrialBanner.ManageBilling", d.ManageBilling),
            Snooze = ArcLocalization.Text(localization, "arc.TrialBanner.Snooze", d.Snooze),
            Dismiss = ArcLocalization.Text(localization, "arc.TrialBanner.Dismiss", d.Dismiss),
            SnoozeTomorrow = ArcLocalization.Text(localization, "arc.TrialBanner.SnoozeTomorrow", d.SnoozeTomorrow),
            SnoozeThreeDays = ArcLocalization.Text(localization, "arc.TrialBanner.SnoozeThreeDays", d.SnoozeThreeDays),
            SnoozeUntilWarning = date => ArcLocalization.Text(localization, "arc.TrialBanner.SnoozeUntilWarning",
                "Until {0}, when the warning starts", date),
            Opening = ArcLocalization.Text(localization, "arc.TrialBanner.Opening", d.Opening),
            Failed = ArcLocalization.Text(localization, "arc.TrialBanner.Failed", d.Failed),
            PlansNote = ArcLocalization.Text(localization, "arc.TrialBanner.PlansNote", d.PlansNote),
            BillingNote = ArcLocalization.Text(localization, "arc.TrialBanner.BillingNote", d.BillingNote),
            AnnounceUpgraded = (plan, simulated) => simulated
                ? ArcLocalization.Text(localization, "arc.TrialBanner.AnnounceUpgradedSimulated",
                    "Payment method added. You're on {0}. (Simulated.)", plan)
                : ArcLocalization.Text(localization, "arc.TrialBanner.AnnounceUpgraded",
                    "Payment method added. You're on {0}.", plan),
            AnnounceFailed = ArcLocalization.Text(localization, "arc.TrialBanner.AnnounceFailed", d.AnnounceFailed),
            AnnounceSnoozed = date => ArcLocalization.Text(localization, "arc.TrialBanner.AnnounceSnoozed", "Trial banner snoozed until {0}.", date),
            AnnounceDismissed = ArcLocalization.Text(localization, "arc.TrialBanner.AnnounceDismissed", d.AnnounceDismissed),
        };
    }

    /// <summary>A number of days: "1 day", "9 days".</summary>
    public Func<int, string> Days { get; init; } = days =>
        days == 1 ? "1 day" : days.ToString(CultureInfo.InvariantCulture) + " days";

    /// <summary>A date in the copy: "Nov 5".</summary>
    public Func<DateOnly, string> Date { get; init; } = date => date.ToString("MMM d", s_english);

    /// <summary>The end day in the warning copy, for an end two to six days away: "Thursday".</summary>
    public Func<DateOnly, string> Weekday { get; init; } = date => date.ToString("dddd", s_english);

    /// <summary>The end day in the warning copy when the trial ends today.</summary>
    public string EndsToday { get; init; } = "today";

    /// <summary>The end day in the warning copy when the trial ends tomorrow.</summary>
    public string EndsTomorrow { get; init; } = "tomorrow";

    /// <summary>The name of the banner and card region, from the plan: "Pro trial".</summary>
    public Func<string, string> Region { get; init; } = plan =>
        string.IsNullOrWhiteSpace(plan) ? "Trial" : plan + " trial";

    /// <summary>The title, card heading and accessible name when there is no trial to show (no days and no end date).</summary>
    public string EmptyTitle { get; init; } = "No trial in progress";

    /// <summary>The pill's label when there is no trial to show.</summary>
    public string EmptyPill { get; init; } = "No trial";

    /// <summary>The workspace in the copy when <see cref="TrialBanner.Workspace"/> is empty.</summary>
    public string DefaultWorkspace { get; init; } = "Your workspace";

    /// <summary>The banner's first line while days are left, from the days and the plan: "9 days left in your Pro trial".</summary>
    public Func<string, string, string> ActiveTitle { get; init; } = (days, plan) =>
        $"{days} left in your {plan} trial";

    /// <summary>The banner's second line while days are left, from what is lost and the end date.</summary>
    public Func<string, string, string> ActiveDetail { get; init; } = (loss, date) =>
        string.IsNullOrWhiteSpace(loss)
            ? $"Add a payment method before {date} to keep your team unlocked."
            : $"Keep {loss} after {date}.";

    /// <summary>The banner's first line in the last days, from the plan and the end day: "Your Pro trial ends Thursday".</summary>
    public Func<string, string, string> WarningTitle { get; init; } = (plan, day) =>
        $"Your {plan} trial ends {day}";

    /// <summary>The banner's second line in the last days, from the days left (0 = less than a day) and what is lost.</summary>
    public Func<int, string, string> WarningDetail { get; init; } = (days, loss) =>
    {
        string prefix = days <= 0
            ? "Less than a day left"
            : days == 1
                ? "1 day left"
                : $"{days} days left";
        return string.IsNullOrWhiteSpace(loss)
            ? prefix + " to add a payment method."
            : prefix + $" to keep {loss}.";
    };

    /// <summary>The banner's first line once the trial has ended, from the plan.</summary>
    public Func<string, string> ExpiredTitle { get; init; } = plan =>
        $"Your {plan} trial has ended";

    /// <summary>The banner's second line once the trial has ended, from the workspace and what was lost.</summary>
    public Func<string, string, string> ExpiredDetail { get; init; } = (workspace, loss) =>
        string.IsNullOrWhiteSpace(loss)
            ? "Add a payment method to restore paused team capabilities."
            : $"Add a payment method to get {loss} back.";

    /// <summary>The banner's first line once a payment method is on file, from the plan.</summary>
    public Func<string, string> UpgradedTitle { get; init; } = plan =>
        $"You're on {plan}";

    /// <summary>The banner's second line once a payment method is on file, from the workspace and what it keeps.</summary>
    public Func<string, string, string> UpgradedDetail { get; init; } = (workspace, loss) =>
        string.IsNullOrWhiteSpace(loss)
            ? $"Payment method on file. {workspace} remains unlocked."
            : $"Payment method on file. {workspace} keeps {loss}.";

    /// <summary>The card's subtitle while days are left, from the days and the end date: "9 days left · ends Nov 5".</summary>
    public Func<string, string, string> CardActive { get; init; } = (days, date) =>
        $"{days} left · ends {date}";

    /// <summary>The card's subtitle in the last days, from the end day and date: "Ends Thursday, Nov 5".</summary>
    public Func<string, string, string> CardWarning { get; init; } = (day, date) =>
        $"Ends {day}, {date}";

    /// <summary>The card's subtitle once the trial has ended, from the end date.</summary>
    public Func<string, string> CardExpired { get; init; } = date =>
        $"Ended {date}";

    /// <summary>The card's subtitle once a payment method is on file, from the plan.</summary>
    public Func<string, string> CardUpgraded { get; init; } = plan =>
        $"Upgraded to {plan}";

    /// <summary>The line above the feature list while the trial runs.</summary>
    public string KeepLead { get; init; } = "Add a payment method to keep:";

    /// <summary>The line above the feature list once the trial has ended, from the workspace.</summary>
    public Func<string, string> LostLead { get; init; } = workspace =>
        $"{workspace} lost access to:";

    /// <summary>The line above the feature list once a payment method is on file, from the workspace.</summary>
    public Func<string, string> KeptLead { get; init; } = workspace =>
        $"{workspace} keeps:";

    /// <summary>The pill's label while days are left, from the days: "9 days left".</summary>
    public Func<string, string> PillActive { get; init; } = days => days + " left";

    /// <summary>The pill's label in the last days, from the end day: "Ends Thursday".</summary>
    public Func<string, string> PillWarning { get; init; } = day => "Ends " + day;

    /// <summary>The pill's label once the trial has ended.</summary>
    public string PillExpired { get; init; } = "Trial ended";

    /// <summary>The pill's label once a payment method is on file, from the plan.</summary>
    public Func<string, string> PillUpgraded { get; init; } = plan => plan;

    /// <summary>What the pill does, after its label: it opens the card (pill variant) or the banner again (folded).</summary>
    public string OpenDetails { get; init; } = "Show trial details";

    /// <summary>The primary action.</summary>
    public string AddPayment { get; init; } = "Add payment method";

    /// <summary>The primary action after checkout failed.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The secondary action.</summary>
    public string ComparePlans { get; init; } = "Compare plans";

    /// <summary>The action once a payment method is on file.</summary>
    public string ManageBilling { get; init; } = "Manage billing";

    /// <summary>The snooze button's name.</summary>
    public string Snooze { get; init; } = "Snooze";

    /// <summary>The dismiss button's name.</summary>
    public string Dismiss { get; init; } = "Dismiss";

    /// <summary>The snooze menu's row for tomorrow.</summary>
    public string SnoozeTomorrow { get; init; } = "Until tomorrow";

    /// <summary>The snooze menu's row for three days.</summary>
    public string SnoozeThreeDays { get; init; } = "For 3 days";

    /// <summary>The snooze menu's row that waits for the warning, from the first day of the warning.</summary>
    public Func<string, string> SnoozeUntilWarning { get; init; } = date =>
        $"Until {date}, when the warning starts";

    /// <summary>The line while checkout opens.</summary>
    public string Opening { get; init; } = "Opening checkout…";

    /// <summary>The line after checkout failed.</summary>
    public string Failed { get; init; } = "Checkout didn't open. Nothing was charged.";

    /// <summary>The short note when Compare plans has no handler.</summary>
    public string PlansNote { get; init; } = "Your plans page would open here (simulated).";

    /// <summary>The short note when Manage billing has no handler.</summary>
    public string BillingNote { get; init; } = "Your billing portal would open here (simulated).";

    /// <summary>Announced when a payment method is on file, from the plan and whether the call was simulated.</summary>
    public Func<string, bool, string> AnnounceUpgraded { get; init; } = (plan, simulated) =>
        $"Payment method added. You're on {plan}." + (simulated ? " (Simulated.)" : string.Empty);

    /// <summary>Announced when checkout failed.</summary>
    public string AnnounceFailed { get; init; } = "Checkout didn't open. Try again.";

    /// <summary>Announced after a snooze, from the date it ends.</summary>
    public Func<string, string> AnnounceSnoozed { get; init; } = date =>
        $"Trial banner snoozed until {date}.";

    /// <summary>Announced after a dismiss.</summary>
    public string AnnounceDismissed { get; init; } = "Trial banner dismissed.";
}
