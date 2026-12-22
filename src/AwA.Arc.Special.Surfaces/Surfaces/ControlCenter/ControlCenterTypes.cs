using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>Which detail of a <see cref="ControlCenter"/> is open.</summary>
public enum ControlCenterDetail
{
    /// <summary>No detail: the tiles and meters are showing.</summary>
    None,

    /// <summary>The Focus detail: mode switch, session-length dial and session buttons.</summary>
    Focus,

    /// <summary>The Notifications detail: the master switch, one switch per channel and who is always let through.</summary>
    Notifications,
}

/// <summary>What changed in a <see cref="ControlCenter"/>.</summary>
public enum ControlCenterChangeReason
{
    /// <summary>A focus session started (from the tile or Start session).</summary>
    FocusStarted,

    /// <summary>The running session got a new mode or length (Update session).</summary>
    FocusUpdated,

    /// <summary>The session ended (from the tile or End session).</summary>
    FocusEnded,

    /// <summary>Notifications were turned on or off (the tile or the master switch).</summary>
    NotificationsToggled,

    /// <summary>A channel's switch changed.</summary>
    ChannelToggled,

    /// <summary>Presenting was turned on or off.</summary>
    PresentingToggled,

    /// <summary>The alert volume changed (once per whole percent while dragging).</summary>
    VolumeChanged,

    /// <summary>The text size changed (once per step while dragging).</summary>
    TextSizeChanged,
}

/// <summary>
/// A focus mode of a <see cref="ControlCenter"/>: one segment of the mode switch in the Focus detail, with the icon the
/// Focus tile shows while a session in this mode runs, a one-line description under the switch and the session length the
/// dial jumps to when the mode is picked.
/// </summary>
public sealed record ControlCenterFocusMode(
    string Id,
    string Label,
    string Description,
    int DefaultMinutes,
    SvgDocument? Icon = null);

/// <summary>
/// A notification channel of a <see cref="ControlCenter"/>: a row with its own switch in the Notifications detail. Its
/// on/off state survives turning all notifications off and on again.
/// </summary>
public sealed record ControlCenterChannel(
    string Id,
    string Label,
    string? Description = null,
    bool DefaultOn = true);

/// <summary>
/// Someone whose messages are always let through during a focus session, shown as an avatar in the footer of the
/// Notifications detail. Without an <see cref="Avatar"/> bitmap the avatar shows the initials on a generated OKLCH gradient.
/// </summary>
public sealed record ControlCenterPerson(
    string Id,
    string Name,
    Bitmap? Avatar = null);

/// <summary>A running focus session: the mode, its length and the moment it ends.</summary>
public sealed record ControlCenterFocusSession(string ModeId, int Minutes, DateTimeOffset Until);

/// <summary>
/// Snapshot of everything a <see cref="ControlCenter"/> controls, reported after every change.
/// Keeps the original 5 positional properties first for full backwards compatibility.
/// </summary>
public sealed record ControlCenterState(
    int Volume,
    int TextSize,
    bool AreNotificationsOn,
    bool IsPresenting,
    string? ActiveFocusModeId,
    ControlCenterFocusSession? Focus = null,
    IReadOnlyDictionary<string, bool>? Channels = null)
{
    /// <summary>Alias matching official TKCode.Arc <c>NotificationsOn</c>.</summary>
    public bool NotificationsOn => AreNotificationsOn;

    /// <summary>Alias matching official TKCode.Arc <c>Presenting</c>.</summary>
    public bool Presenting => IsPresenting;
}

/// <summary>
/// The words and formats of a <see cref="ControlCenter"/>: tile titles and states, meter labels, detail titles, button
/// names and the accessible names and value texts. Replace the object (or set its properties) to translate or reword;
/// sentences with numbers or times are delegates.
/// </summary>
public sealed class ControlCenterLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ControlCenterLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ControlCenterLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ControlCenterLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ControlCenterLabels();
        return new ControlCenterLabels
        {
            PanelName = ArcLocalization.Text(localization, "arc.ControlCenter.PanelName", d.PanelName),
            FocusTitle = ArcLocalization.Text(localization, "arc.ControlCenter.FocusTitle", d.FocusTitle),
            NotificationsTitle = ArcLocalization.Text(localization, "arc.ControlCenter.NotificationsTitle", d.NotificationsTitle),
            PresentingTitle = ArcLocalization.Text(localization, "arc.ControlCenter.PresentingTitle", d.PresentingTitle),
            Off = ArcLocalization.Text(localization, "arc.ControlCenter.Off", d.Off),
            NotificationsPaused = ArcLocalization.Text(localization, "arc.ControlCenter.NotificationsPaused", d.NotificationsPaused),
            PresentingOn = ArcLocalization.Text(localization, "arc.ControlCenter.PresentingOn", d.PresentingOn),
            VolumeLabel = ArcLocalization.Text(localization, "arc.ControlCenter.VolumeLabel", d.VolumeLabel),
            TextSizeLabel = ArcLocalization.Text(localization, "arc.ControlCenter.TextSizeLabel", d.TextSizeLabel),
            TextPreview = ArcLocalization.Text(localization, "arc.ControlCenter.TextPreview", d.TextPreview),
            FocusSettingsName = ArcLocalization.Text(localization, "arc.ControlCenter.FocusSettingsName", d.FocusSettingsName),
            ChannelSettingsName = ArcLocalization.Text(localization, "arc.ControlCenter.ChannelSettingsName", d.ChannelSettingsName),
            Close = ArcLocalization.Text(localization, "arc.ControlCenter.Close", d.Close),
            ModeGroupName = ArcLocalization.Text(localization, "arc.ControlCenter.ModeGroupName", d.ModeGroupName),
            SessionLengthName = ArcLocalization.Text(localization, "arc.ControlCenter.SessionLengthName", d.SessionLengthName),
            MinutesUnit = ArcLocalization.Text(localization, "arc.ControlCenter.MinutesUnit", d.MinutesUnit),
            StartSession = ArcLocalization.Text(localization, "arc.ControlCenter.StartSession", d.StartSession),
            UpdateSession = ArcLocalization.Text(localization, "arc.ControlCenter.UpdateSession", d.UpdateSession),
            EndSession = ArcLocalization.Text(localization, "arc.ControlCenter.EndSession", d.EndSession),
            AllNotifications = ArcLocalization.Text(localization, "arc.ControlCenter.AllNotifications", d.AllNotifications),
            AllNotificationsDescription = ArcLocalization.Text(localization, "arc.ControlCenter.AllNotificationsDescription", d.AllNotificationsDescription),
            FormatTime = time => time.ToString(
                ArcLocalization.Text(localization, "arc.ControlCenter.FormatTime", "h:mm tt"), CultureInfo.InvariantCulture),
            Until = time => ArcLocalization.Text(localization, "arc.ControlCenter.Until", "Until {0}", time),
            ChannelCount = (on, total) => ArcLocalization.Text(
                localization, "arc.ControlCenter.ChannelCount", "{0} of {1} channels", on, total),
            Percent = value => ArcLocalization.Text(
                localization, "arc.ControlCenter.Percent", "{0}%", value.ToString(CultureInfo.InvariantCulture)),
            DialValueText = (minutes, time) => ArcLocalization.Text(
                localization, "arc.ControlCenter.DialValueText", "{0} minutes, until {1}",
                minutes.ToString(CultureInfo.InvariantCulture), time),
            PeopleSentence = names => names.Count switch
            {
                0 => string.Empty,
                1 => ArcLocalization.Text(localization, "arc.ControlCenter.PeopleSentenceOne", "Always let through: {0}", names[0]),
                2 => ArcLocalization.Text(localization, "arc.ControlCenter.PeopleSentenceTwo", "Always let through: {0} and {1}", names[0], names[1]),
                3 => ArcLocalization.Text(localization, "arc.ControlCenter.PeopleSentenceThree", "Always let through: {0}, {1} and {2}",
                    names[0], names[1], names[2]),
                _ => ArcLocalization.Text(localization, "arc.ControlCenter.PeopleSentenceMore", "Always let through: {0}, {1} and {2} more",
                    names[0], names[1], (names.Count - 2).ToString(CultureInfo.InvariantCulture)),
            },
        };
    }

    /// <summary>The panel's accessible name ("Quick settings").</summary>
    public string PanelName { get; set; } = "Quick settings";

    /// <summary>The Focus tile's title while no session runs, and the Focus detail's title ("Focus").</summary>
    public string FocusTitle { get; set; } = "Focus";

    /// <summary>The Notifications tile's title and the Notifications detail's title ("Notifications").</summary>
    public string NotificationsTitle { get; set; } = "Notifications";

    /// <summary>The Presenting tile's title ("Presenting").</summary>
    public string PresentingTitle { get; set; } = "Presenting";

    /// <summary>The state line of a tile that is off ("Off").</summary>
    public string Off { get; set; } = "Off";

    /// <summary>The Notifications tile's state line while notifications are off ("Paused").</summary>
    public string NotificationsPaused { get; set; } = "Paused";

    /// <summary>The Presenting tile's state line while presenting ("Popups held back").</summary>
    public string PresentingOn { get; set; } = "Popups held back";

    /// <summary>The volume meter's label ("Alert volume").</summary>
    public string VolumeLabel { get; set; } = "Alert volume";

    /// <summary>The text-size meter's label ("Text size").</summary>
    public string TextSizeLabel { get; set; } = "Text size";

    /// <summary>The sample that grows and shrinks with the text size ("Aa").</summary>
    public string TextPreview { get; set; } = "Aa";

    /// <summary>The Focus tile's chevron ("Focus session settings").</summary>
    public string FocusSettingsName { get; set; } = "Focus session settings";

    /// <summary>The Notifications tile's chevron ("Notification channels").</summary>
    public string ChannelSettingsName { get; set; } = "Notification channels";

    /// <summary>The detail's close button ("Close").</summary>
    public string Close { get; set; } = "Close";

    /// <summary>The accessible name of the mode switch ("Mode").</summary>
    public string ModeGroupName { get; set; } = "Mode";

    /// <summary>The accessible name of the dial ("Session length").</summary>
    public string SessionLengthName { get; set; } = "Session length";

    /// <summary>The unit after the dial's number ("min").</summary>
    public string MinutesUnit { get; set; } = "min";

    /// <summary>The button that starts a session ("Start session").</summary>
    public string StartSession { get; set; } = "Start session";

    /// <summary>The button that applies a new mode or length to the running session ("Update session").</summary>
    public string UpdateSession { get; set; } = "Update session";

    /// <summary>The button that ends the running session ("End session").</summary>
    public string EndSession { get; set; } = "End session";

    /// <summary>The master switch's label in the Notifications detail ("Every notification").</summary>
    public string AllNotifications { get; set; } = "Every notification";

    /// <summary>The master switch's second line ("Master switch for every channel").</summary>
    public string AllNotificationsDescription { get; set; } = "Master switch for every channel";

    /// <summary>
    /// Formats a clock time: the end of a session. The default is the short en-US time without a leading zero
    /// ("12:13 PM"), whatever the current culture.
    /// </summary>
    public Func<DateTimeOffset, string> FormatTime { get; set; } =
        static time => time.ToString("h:mm tt", CultureInfo.InvariantCulture);

    /// <summary>The line with the end of a session, given the formatted time ("Until 12:13 PM").</summary>
    public Func<string, string> Until { get; set; } = static time => $"Until {time}";

    /// <summary>The Notifications tile's state line: channels on, channels in all ("2 of 3 channels").</summary>
    public Func<int, int, string> ChannelCount { get; set; } = static (on, total) => $"{on} of {total} channels";

    /// <summary>A meter's value ("64%").</summary>
    public Func<int, string> Percent { get; set; } = static value => value.ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>The dial's value text for assistive technology: minutes and the formatted end ("50 minutes, until 12:13 PM").</summary>
    public Func<int, string, string> DialValueText { get; set; } =
        static (minutes, time) => $"{minutes.ToString(CultureInfo.InvariantCulture)} minutes, until {time}";

    /// <summary>
    /// The footer of the Notifications detail, given the first names of the people ("Always let through: Mara, Oskar and
    /// Ines"; four or more: "Always let through: Mara, Oskar and 2 more").
    /// </summary>
    public Func<IReadOnlyList<string>, string> PeopleSentence { get; set; } = DefaultPeopleSentence;

    private static string DefaultPeopleSentence(IReadOnlyList<string> names)
    {
        string who;
        switch (names.Count)
        {
            case 0:
                return "";
            case 1:
                who = names[0];
                break;
            case 2:
                who = $"{names[0]} and {names[1]}";
                break;
            case 3:
                who = $"{names[0]}, {names[1]} and {names[2]}";
                break;
            default:
                who = $"{names[0]}, {names[1]} and {(names.Count - 2).ToString(CultureInfo.InvariantCulture)} more";
                break;
        }
        return "Always let through: " + who;
    }
}

/// <summary>Lucide glyphs the control center draws that are not in the Core <see cref="ArcIcons"/> subset.</summary>
public static class ControlCenterIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_cache = new(StringComparer.Ordinal);

    private static SvgDocument Get(string name, string pathData)
        => s_cache.GetOrAdd(name, _ => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>"));

    /// <summary>Lucide "headphones": the Focus tile while no session runs.</summary>
    public static SvgDocument Headphones => Get(
        "headphones",
        "M3 14h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a9 9 0 0 1 18 0v7a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3");

    /// <summary>Lucide "users-round".</summary>
    public static SvgDocument UsersRound => Get(
        "users-round",
        "M18 21a8 8 0 0 0-16 0 M5 8a5 5 0 1 0 10 0a5 5 0 1 0 -10 0z M22 20c0-3.37-2-6.5-4-8a5 5 0 0 0-.45-8.3");

    /// <summary>Lucide "sunset".</summary>
    public static SvgDocument Sunset => Get(
        "sunset",
        "M12 10V2 M4.93 10.93l1.41 1.41 M2 18h2 M20 18h2 M19.07 10.93l-1.41 1.41 M22 22H2 M16 6l-4 4-4-4 M16 18a4 4 0 0 0-8 0");

    /// <summary>Lucide "presentation": the Presenting tile.</summary>
    public static SvgDocument Presentation => Get(
        "presentation",
        "M2 3h20 M21 3v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V3 M7 21l5-5 5 5");

    /// <summary>Lucide "volume-x": volume 0.</summary>
    public static SvgDocument VolumeX => Get(
        "volume-x",
        "M11 4.702a.7.7 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.7.7 0 0 0 11 19.298z M16.5 14.5l5-5 M16.5 9.5l5 5");

    /// <summary>Lucide "volume-1": volume 1 to 49.</summary>
    public static SvgDocument Volume1 => Get(
        "volume-1",
        "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z M16 9a5 5 0 0 1 0 6");

    /// <summary>The volume glyph for a volume: muted at 0, one wave below 50, two waves from 50.</summary>
    public static SvgDocument Volume(int value) => value <= 0 ? VolumeX : value < 50 ? Volume1 : ArcIcons.Volume2;
}

/// <summary>
/// Invented sample content for <see cref="ControlCenter"/> demos and tests: three focus modes, three channels and three
/// people, none of them real.
/// </summary>
public static class ControlCenterSamples
{
    /// <summary>The sample panel name ("Studio controls").</summary>
    public const string PanelName = "Studio controls";

    /// <summary>The volume the sample panel starts at (64).</summary>
    public const int Volume = 64;

    /// <summary>Lucide "headphones", for your own focus modes.</summary>
    public static SvgDocument HeadphonesIcon => ControlCenterIcons.Headphones;

    /// <summary>Lucide "users-round", for your own focus modes.</summary>
    public static SvgDocument UsersRoundIcon => ControlCenterIcons.UsersRound;

    /// <summary>Lucide "sunset", for your own focus modes.</summary>
    public static SvgDocument SunsetIcon => ControlCenterIcons.Sunset;

    /// <summary>Three focus modes: Drafting (50 min), Reviewing (30 min) and Recharge (90 min).</summary>
    public static IReadOnlyList<ControlCenterFocusMode> FocusModes() =>
    [
        new("drafting", "Drafting", "Long stretches for writing and sketching", 50, ControlCenterIcons.Headphones),
        new("review", "Reviewing", "Short block to read and comment on work", 30, ControlCenterIcons.UsersRound),
        new("recharge", "Recharge", "Step away from the screen and stretch", 90, ControlCenterIcons.Sunset),
    ];

    /// <summary>Three channels: Comments and Calendar nudges on, Shared folders off.</summary>
    public static IReadOnlyList<ControlCenterChannel> Channels() =>
    [
        new("comments", "Comments", "Notes left on your files", DefaultOn: true),
        new("calendar", "Calendar nudges", "Ten minutes before an event", DefaultOn: true),
        new("uploads", "Shared folders", "New uploads from clients", DefaultOn: false),
    ];

    /// <summary>Three people with initials avatars: Mara Lind, Oskar Vey and Ines Paz.</summary>
    public static IReadOnlyList<ControlCenterPerson> People() =>
    [
        new("mara", "Mara Lind"),
        new("oskar", "Oskar Vey"),
        new("ines", "Ines Paz"),
    ];
}
