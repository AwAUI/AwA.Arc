using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Health state of an upstream AI provider or historical day.</summary>
public enum ProviderStatusHealth
{
    /// <summary>Working normally: a check in the success color.</summary>
    Operational = 0,

    /// <summary>Working, but slower or with some errors: a triangle in the warning color.</summary>
    Degraded = 1,

    /// <summary>Failing: a cross in the danger color.</summary>
    Outage = 2,
}

/// <summary>Lifecycle stage of an incident update, in the order a status page posts them.</summary>
public enum ProviderStatusStage
{
    /// <summary>The provider is looking into it.</summary>
    Investigating = 0,

    /// <summary>The cause is known and a fix is under way.</summary>
    Identified = 1,

    /// <summary>A fix is out and the provider is watching the results.</summary>
    Monitoring = 2,

    /// <summary>It is over.</summary>
    Resolved = 3,
}

/// <summary>
/// Single day entry in a provider's 30-day or 90-day uptime bar.
/// Supports both legacy positional construction (<c>new ProviderStatusDay("Day 1", 99.6, ProviderStatusHealth.Degraded)</c>)
/// and official TKCode.Arc object-initializer construction (<c>new ProviderStatusDay { Date = ..., Uptime = 99.82, Note = ... }</c>).
/// </summary>
public sealed record ProviderStatusDay
{
    /// <summary>Creates an empty day entry; set <see cref="Date"/>, <see cref="Uptime"/>, <see cref="Health"/>, and <see cref="Note"/>.</summary>
    public ProviderStatusDay()
    {
    }

    /// <summary>Backward-compatible positional constructor for a single day entry.</summary>
    public ProviderStatusDay(string dateLabel, double uptime, ProviderStatusHealth health)
    {
        DateLabel = dateLabel ?? string.Empty;
        Uptime = uptime;
        Health = health;
    }

    /// <summary>The day (UTC). When <see cref="DateOnly.MinValue"/>, falls back to sequential alignment using <see cref="DateLabel"/>.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Optional preformatted date label (e.g. "Day 1" or "Oct 28").</summary>
    public string? DateLabel { get; set; }

    /// <summary>The day's uptime from 0 to 100, or null when there is no data for it.</summary>
    public double? Uptime { get; set; }

    /// <summary>The day's health; null derives it from <see cref="Uptime"/> (below 99.9 degraded, below 99 outage).</summary>
    public ProviderStatusHealth? Health { get; set; }

    /// <summary>A line for the day's tooltip, such as what happened.</summary>
    public string? Note { get; set; }

    /// <summary>Number of recorded incidents on this day (shown in the hover tooltip when greater than 0).</summary>
    public int IncidentCount { get; set; }

    /// <summary>Optional human-readable incident duration for this day (e.g. "38 min", shown in the hover tooltip).</summary>
    public string? IncidentDuration { get; set; }

    /// <summary>Deconstructs into the legacy 3-tuple shape.</summary>
    public void Deconstruct(out string dateLabel, out double uptime, out ProviderStatusHealth health)
    {
        dateLabel = DateLabel ?? (Date != default ? ProviderStatusLabels.Default.Date(Date) : string.Empty);
        uptime = Uptime ?? 100.0;
        health = ProviderStatusFormat.HealthOf(this) ?? ProviderStatusHealth.Operational;
    }
}

/// <summary>
/// Timestamped incident timeline entry.
/// Supports both legacy positional construction and official TKCode.Arc object-initializer syntax.
/// </summary>
public sealed record ProviderStatusUpdate
{
    /// <summary>Creates an empty update.</summary>
    public ProviderStatusUpdate()
    {
    }

    /// <summary>Backward-compatible positional constructor.</summary>
    public ProviderStatusUpdate(ProviderStatusStage stage, string atText, string message)
    {
        Stage = stage;
        AtText = atText ?? string.Empty;
        Message = message ?? string.Empty;
    }

    /// <summary>Where the incident stood.</summary>
    public ProviderStatusStage Stage { get; set; }

    /// <summary>When it was posted (shown as HH:mm UTC); <see cref="AtText"/> takes its place when set.</summary>
    public DateTimeOffset? At { get; set; }

    /// <summary>A preformatted time to show instead of <see cref="At"/>.</summary>
    public string? AtText { get; set; }

    /// <summary>What the provider said.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Deconstructs into the legacy 3-tuple shape.</summary>
    public void Deconstruct(out ProviderStatusStage stage, out string atText, out string message)
    {
        stage = Stage;
        atText = ProviderStatusFormat.TimeOf(this, ProviderStatusLabels.Default);
        message = Message;
    }
}

/// <summary>
/// Active or recently resolved provider incident: a title, its updates, optional external status page URL, and optional affected regions.
/// </summary>
public sealed record ProviderStatusIncident
{
    /// <summary>Creates an empty incident.</summary>
    public ProviderStatusIncident()
    {
    }

    /// <summary>Backward-compatible positional constructor.</summary>
    public ProviderStatusIncident(string id, string title, IReadOnlyList<ProviderStatusUpdate> updates)
    {
        Id = id ?? string.Empty;
        Title = title ?? string.Empty;
        Updates = updates ?? [];
    }

    /// <summary>A stable key for the incident.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>What is wrong, in a few words ("Elevated error rates").</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The updates in any order; the card shows them newest first.</summary>
    public IReadOnlyList<ProviderStatusUpdate> Updates { get; set; } = [];

    /// <summary>The incident on the provider's status page; the Status page link opens it when nothing handles <see cref="ProviderStatus.IncidentOpened"/>.</summary>
    public Uri? Url { get; set; }

    /// <summary>Optional list of affected inference regions (e.g. "us-east-1", "eu-west-1") shown in the expanded incident drawer.</summary>
    public IReadOnlyList<string>? AffectedRegions { get; set; }

    /// <summary>Deconstructs into the legacy 3-tuple shape.</summary>
    public void Deconstruct(out string id, out string title, out IReadOnlyList<ProviderStatusUpdate> updates)
    {
        id = Id;
        title = Title;
        updates = Updates;
    }
}

/// <summary>
/// One upstream AI provider row in <see cref="ProviderStatus"/>: mark/monogram, name, detail, health, median latency,
/// daily uptime history, optional region, and optional active/recent incident.
/// </summary>
public sealed record ProviderStatusItem
{
    /// <summary>Creates an empty provider item.</summary>
    public ProviderStatusItem()
    {
    }

    /// <summary>Backward-compatible positional constructor.</summary>
    public ProviderStatusItem(
        string id,
        string name,
        string detail,
        ProviderStatusHealth health,
        double? latencyMs,
        IReadOnlyList<ProviderStatusDay> days,
        ProviderStatusIncident? incident = null)
    {
        Id = id ?? string.Empty;
        Name = name ?? string.Empty;
        Detail = detail ?? string.Empty;
        Health = health;
        LatencyMs = latencyMs;
        Days = days ?? [];
        Incident = incident;
    }

    /// <summary>A stable key: the row is reused while it stays, and <see cref="ProviderStatus.ExpandedId"/> names it.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The provider's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional 24 × 24 stroked SVG mark drawn at 16 px in the text or <see cref="MarkColor"/> color.
    /// Null shows the name's first letter in a tinted rounded square monogram.
    /// </summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>Optional color for the mark or the monogram's tint; null uses Foreground (mark) or SurfaceMuted (monogram).</summary>
    public Color? MarkColor { get; set; }

    /// <summary>A short line under the name, such as the models you call.</summary>
    public string? Detail { get; set; }

    /// <summary>Optional primary inference region (e.g. "us-east-1", "eu-central-1") shown in expanded details.</summary>
    public string? Region { get; set; }

    /// <summary>The provider's health now.</summary>
    public ProviderStatusHealth Health { get; set; }

    /// <summary>The median latency in milliseconds (shown as "412 ms" or "1.92 s"); null shows a dash.</summary>
    public double? LatencyMs { get; set; }

    /// <summary>Daily history, oldest first. The bar shows the last 30 or 90 days and pads missing days as No data; the last day is Today.</summary>
    public IReadOnlyList<ProviderStatusDay> Days { get; set; } = [];

    /// <summary>An open or just resolved incident. Its row becomes a button that opens the updates.</summary>
    public ProviderStatusIncident? Incident { get; set; }

    /// <summary>Deconstructs into the legacy 7-tuple shape.</summary>
    public void Deconstruct(
        out string id,
        out string name,
        out string detail,
        out ProviderStatusHealth health,
        out double? latencyMs,
        out IReadOnlyList<ProviderStatusDay> days,
        out ProviderStatusIncident? incident)
    {
        id = Id;
        name = Name;
        detail = Detail ?? string.Empty;
        health = Health;
        latencyMs = LatencyMs;
        days = Days;
        incident = Incident;
    }
}

/// <summary>Arguments of <see cref="ProviderStatus.ExpandedChanged"/>.</summary>
public sealed class ProviderStatusExpandedEventArgs : EventArgs
{
    public ProviderStatusExpandedEventArgs(string? expandedId)
    {
        ExpandedId = expandedId;
    }

    /// <summary>The provider whose incident is now open, or null when none is.</summary>
    public string? ExpandedId { get; }
}

/// <summary>Arguments of <see cref="ProviderStatus.IncidentOpened"/>.</summary>
public sealed class ProviderStatusIncidentEventArgs : EventArgs
{
    public ProviderStatusIncidentEventArgs(ProviderStatusItem provider, ProviderStatusIncident incident)
    {
        Provider = provider;
        Incident = incident;
    }

    /// <summary>The provider whose Status page link was pressed.</summary>
    public ProviderStatusItem Provider { get; }

    /// <summary>Its incident.</summary>
    public ProviderStatusIncident Incident { get; }

    /// <summary>Set true by a handler to indicate the incident link was handled.</summary>
    public bool Handled { get; set; }
}
