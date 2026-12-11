using System;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>The state of the realtime stream behind a <see cref="LiveVisitors"/> card.</summary>
public enum LiveVisitorsConnection
{
    /// <summary>Connected: the status reads Live and its dot pulses.</summary>
    Live = 0,

    /// <summary>Backward-compatible alias for <see cref="Live"/>.</summary>
    Connected = 0,

    /// <summary>The connection dropped: the last data stays and the status shows a warning dot with Reconnecting.</summary>
    Reconnecting = 1,

    /// <summary>The stream is offline: the last data stays and the status shows a danger dot with Offline.</summary>
    Offline = 2,

    /// <summary>Not connected yet: placeholders hold the space of the count and the lists.</summary>
    Connecting = 3,
}

/// <summary>Category of a realtime visitor arrival or conversion ping on <see cref="LiveVisitors"/>.</summary>
public enum LiveVisitorsPingKind
{
    /// <summary>A visitor arriving: a dot with one soft ring.</summary>
    Visit = 0,

    /// <summary>A signup conversion arrival (stronger conversion dot and ring).</summary>
    Signup = 1,

    /// <summary>An upgrade conversion arrival (stronger conversion dot and ring).</summary>
    Upgrade = 2,

    /// <summary>A conversion arrival (1:1 TKCode.Arc event kind; stronger dot and ring).</summary>
    Event = 3,
}

/// <summary>
/// A page with people on it, listed by <see cref="LiveVisitors"/> with a bar scaled to the busiest page.
/// Supports both positional construction (<c>new LiveVisitorsPage("/pricing", 30)</c>), <c>with</c>-expressions,
/// and object initializers.
/// </summary>
public sealed record LiveVisitorsPage
{
    /// <summary>Creates an empty page; set <see cref="Path"/> and <see cref="Visitors"/>.</summary>
    public LiveVisitorsPage()
    {
    }

    /// <summary>Creates a page with its path and the number of people on it.</summary>
    public LiveVisitorsPage(string path, int visitors)
    {
        Path = path ?? string.Empty;
        Visitors = visitors;
    }

    /// <summary>The page's path ("/pricing"). It identifies the row, so a row keeps its place while its count changes.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>The people on the page right now.</summary>
    public int Visitors { get; set; }

    public void Deconstruct(out string path, out int visitors)
    {
        path = Path;
        visitors = Visitors;
    }
}

/// <summary>
/// A recent arrival drawn on the <see cref="LiveVisitors"/> dotted world map. A new <see cref="Id"/> pings in; an id
/// that is no longer passed fades out. Send arrivals as a rolling window of the last few seconds.
/// </summary>
public sealed record LiveVisitorsPing
{
    /// <summary>Creates an empty ping; set its id and position.</summary>
    public LiveVisitorsPing()
    {
    }

    /// <summary>Creates a ping with its id, latitude, longitude and kind (1:1 TKCode.Arc constructor).</summary>
    public LiveVisitorsPing(string id, double latitude, double longitude, LiveVisitorsPingKind kind = LiveVisitorsPingKind.Visit)
    {
        Id = id ?? string.Empty;
        Lat = latitude;
        Lon = longitude;
        Kind = kind;
    }

    /// <summary>Creates a ping with its id, city, lat, lon, kind and optional normalized age (backward-compatible constructor).</summary>
    public LiveVisitorsPing(
        string id,
        string city,
        double lat,
        double lon,
        LiveVisitorsPingKind kind,
        float age = 0f)
    {
        Id = id ?? string.Empty;
        City = city ?? string.Empty;
        Lat = lat;
        Lon = lon;
        Kind = kind;
        Age = age;
    }

    /// <summary>Identifies the arrival across updates.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Optional city name displayed on hover.</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>Latitude in degrees, north positive. The map covers 80°N to 56°S; latitudes beyond sit on its edge.</summary>
    public double Lat { get; set; }

    /// <summary>Longitude in degrees, east positive.</summary>
    public double Lon { get; set; }

    /// <summary>Alias for <see cref="Lat"/> (1:1 TKCode.Arc property name).</summary>
    public double Latitude
    {
        get => Lat;
        set => Lat = value;
    }

    /// <summary>Alias for <see cref="Lon"/> (1:1 TKCode.Arc property name).</summary>
    public double Longitude
    {
        get => Lon;
        set => Lon = value;
    }

    /// <summary>A visit, or a conversion (<see cref="LiveVisitorsPingKind.Event"/>/<see cref="LiveVisitorsPingKind.Signup"/>/<see cref="LiveVisitorsPingKind.Upgrade"/>) with a stronger ring.</summary>
    public LiveVisitorsPingKind Kind { get; set; } = LiveVisitorsPingKind.Visit;

    /// <summary>Optional initial normalized age (0–1) for legacy callers.</summary>
    public float Age { get; set; }

    internal bool IsConversion => Kind != LiveVisitorsPingKind.Visit;
}

/// <summary>
/// A recent conversion in the <see cref="LiveVisitors"/> ticker: what happened (past tense, "Signed up"), where and when.
/// Never put personal data such as an email address in it.
/// </summary>
public sealed record LiveVisitorsEvent
{
    /// <summary>Creates an empty event; set its id, label, place and time.</summary>
    public LiveVisitorsEvent()
    {
    }

    /// <summary>Creates an event with its id, label, city, ISO country code and timestamp (1:1 TKCode.Arc constructor).</summary>
    public LiveVisitorsEvent(string id, string label, string city, string country, DateTimeOffset at)
    {
        Id = id ?? string.Empty;
        Label = label ?? string.Empty;
        City = city ?? string.Empty;
        Country = country ?? string.Empty;
        At = at;
        Kind = LiveVisitorsPingKind.Event;
    }

    /// <summary>Creates an event with its id, label, country, static relative time string and kind (backward-compatible constructor).</summary>
    public LiveVisitorsEvent(
        string id,
        string label,
        string country,
        string ago,
        LiveVisitorsPingKind kind)
    {
        Id = id ?? string.Empty;
        Label = label ?? string.Empty;
        Country = country ?? string.Empty;
        Ago = ago ?? string.Empty;
        Kind = kind;
    }

    /// <summary>Identifies the event across updates; a new id slides in at the top of the ticker.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>What happened, short and in the past tense ("Signed up", "Upgraded to Pro").</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The city it came from.</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>The ISO 3166 alpha-2 country code ("DE"). It shows as a small code chip and is spelled out for screen readers.</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>Static relative time label used when <see cref="At"/> is not set.</summary>
    public string Ago { get; set; } = string.Empty;

    /// <summary>When it happened; the ticker computes and ages how long ago every second.</summary>
    public DateTimeOffset At { get; set; }

    /// <summary>The latitude of the city. With <see cref="Longitude"/>, the newest event is labelled on the map for 2s.</summary>
    public double? Latitude { get; set; }

    /// <summary>The longitude of the city.</summary>
    public double? Longitude { get; set; }

    /// <summary>Conversion category (Visit / Signup / Upgrade / Event).</summary>
    public LiveVisitorsPingKind Kind { get; set; } = LiveVisitorsPingKind.Event;

    /// <summary>Optional decorative flag image drawn in place of the country code chip.</summary>
    public Bitmap? Flag { get; set; }
}

/// <summary>Event arguments for <see cref="LiveVisitors.PausedChanged"/>.</summary>
public sealed class LiveVisitorsPausedChangedEventArgs : EventArgs
{
    public LiveVisitorsPausedChangedEventArgs(bool isPaused)
    {
        IsPaused = isPaused;
    }

    /// <summary>Whether the card is now paused.</summary>
    public bool IsPaused { get; }
}
