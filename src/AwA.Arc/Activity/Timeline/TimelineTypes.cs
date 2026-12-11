using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Semantic color tone for a <see cref="TimelineItem"/> or <see cref="TimelineEvent"/>.</summary>
public enum TimelineTone
{
    /// <summary>Quiet neutral node on the surface (default).</summary>
    Default = 0,

    /// <summary>Official TKCode.Arc alias for <see cref="Default"/>.</summary>
    Neutral = Default,

    /// <summary>Accent / brand highlight tone.</summary>
    Accent = 1,

    /// <summary>Positive / completed outcome tone. Always state the outcome in the title too.</summary>
    Success = 2,

    /// <summary>Caution / degraded outcome tone.</summary>
    Warning = 3,

    /// <summary>Error / failure outcome tone. Always state the outcome in the title too.</summary>
    Danger = 4,
}

/// <summary>Visual marker style rendered in the left timeline gutter.</summary>
public enum TimelineMarkerKind
{
    /// <summary>Automatically selects Avatar &gt; Icon &gt; Pulsing Live &gt; Dot.</summary>
    Auto = 0,

    /// <summary>Crisp filled dot centered on the rail with a surface halo.</summary>
    Dot = 1,

    /// <summary>Crisp hollow ring centered on the rail.</summary>
    Ring = 2,

    /// <summary>28px (22px compact) circular badge hosting a Lucide icon with 12% tone tint and 10% hairline ring.</summary>
    Icon = 3,

    /// <summary>Active pulsing live beacon rendered on a retained <see cref="DrawingSurface"/> with zero DOM rebuilds.</summary>
    Pulse = 4,
}

/// <summary>Vertical connector rail style between consecutive timeline rows.</summary>
public enum TimelineRailStyle
{
    /// <summary>Crisp 1px solid vertical connector (TKCode.Arc default).</summary>
    Solid = 0,

    /// <summary>Crisp 1px dashed vertical connector for tentative or branch milestones.</summary>
    Dashed = 1,

    /// <summary>Subtle dotted translucent connector for upcoming / pending steps.</summary>
    Pending = 2,
}

/// <summary>Layout density for <see cref="Timeline"/> rows and gutters.</summary>
public enum TimelineDensity
{
    /// <summary>Standard Arc spacing (28px marker, 12px trigger padding, 12px day gap).</summary>
    Default = 0,

    /// <summary>Tighter vertical rhythm (22px marker, 6px trigger vertical padding, 8px day gap).</summary>
    Compact = 1,
}

/// <summary>How event timestamps are displayed in the right-hand time column.</summary>
public enum TimelineTimestampFormat
{
    /// <summary>Arc default: relative ("Now", "9m", "2h") within 12 hours today, otherwise clock time ("9:41 AM").</summary>
    Relative = 0,

    /// <summary>Always show absolute clock time (or full weekday/date for older events).</summary>
    Absolute = 1,

    /// <summary>Show compact relative label alongside the clock time.</summary>
    Both = 2,
}

/// <summary>
/// Legacy single event entry in a <see cref="Timeline"/>. Preserved 100% unchanged for backward compatibility.
/// </summary>
public sealed record TimelineItem(
    string Title,
    string? Description = null,
    string? Timestamp = null,
    TimelineTone Tone = TimelineTone.Default,
    SvgDocument? Icon = null);

/// <summary>
/// One update in a <see cref="Timeline"/> (1:1 with TKCode.Arc <c>TimelineEvent</c>): who did what and when,
/// with optional context (<see cref="Meta"/>), collapsible <see cref="Detail"/> payload, avatar or Lucide icon,
/// semantic tone, rail style, category, and optional live pulsing marker.
/// </summary>
public sealed class TimelineEvent
{
    /// <summary>Creates an empty timeline event.</summary>
    public TimelineEvent()
    {
    }

    /// <summary>Creates a timeline event (TKCode.Arc 1:1 constructor).</summary>
    public TimelineEvent(string id, DateTimeOffset at, string title, string? actor = null)
    {
        Id = id;
        At = at;
        Title = title;
        Actor = actor;
    }

    /// <summary>Stable identity (expansion state and keying follow it).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>When the event occurred. Events in <see cref="Timeline.Events"/> are sorted newest-first.</summary>
    public DateTimeOffset At { get; set; }

    /// <summary>Who performed the action, rendered first in foreground medium weight.</summary>
    public string? Actor { get; set; }

    /// <summary>What happened, completing the actor: "merged Checkout redesign into main".</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Short context under the title, such as a pull request, commit SHA, or build number.</summary>
    public string? Meta { get; set; }

    /// <summary>
    /// Collapsible detail revealed in place when the row is expanded: plain text or any AwAUI <see cref="Node"/>.
    /// Rows without a detail are non-interactive and mount zero detail subtrees.
    /// </summary>
    public object? Detail { get; set; }

    /// <summary>Portrait image URL for a person event.</summary>
    public string? Avatar { get; set; }

    /// <summary>Lucide <see cref="SvgDocument"/> icon for a system event (used when there is no avatar).</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Semantic tone of the event marker. Always state the outcome in <see cref="Title"/> too.</summary>
    public TimelineTone Tone { get; set; } = TimelineTone.Neutral;

    /// <summary>Optional category tag used by the category filter bar (e.g. "Deploy", "Security", "Review").</summary>
    public string? Category { get; set; }

    /// <summary>Explicit marker style override; <see cref="TimelineMarkerKind.Auto"/> chooses Avatar &gt; Icon &gt; Pulse &gt; Dot.</summary>
    public TimelineMarkerKind MarkerKind { get; set; } = TimelineMarkerKind.Auto;

    /// <summary>Connector rail style drawn below this row (ignored on the last row of a day/feed).</summary>
    public TimelineRailStyle RailStyle { get; set; } = TimelineRailStyle.Solid;

    /// <summary>When true, renders a pulsing active/live beacon via a retained <see cref="DrawingSurface"/>.</summary>
    public bool IsLive { get; set; }

    /// <summary>Optional pre-formatted timestamp string override (used by legacy <see cref="TimelineItem"/> adaptation).</summary>
    public string? Timestamp { get; set; }

    /// <summary>Whether the row has a detail payload and can expand.</summary>
    public bool HasDetail => Detail is not null && Detail is not string { Length: 0 };

    /// <summary>Whether this event renders an active pulsing marker.</summary>
    internal bool EffectiveIsLive => IsLive || MarkerKind == TimelineMarkerKind.Pulse;
}

/// <summary>Arguments raised when a <see cref="Timeline"/> row opens or closes.</summary>
public readonly record struct TimelineExpandedChangedEventArgs(TimelineEvent Item, bool IsExpanded);

/// <summary>Diagnostic snapshot of mounted vs lazy-unmounted subtrees in a <see cref="Timeline"/>.</summary>
public readonly record struct TimelineSubtreeStats(
    int MountedRows,
    int MountedDayHeaders,
    int MountedDetails,
    int CollapsedDetails,
    int LiveMarkers,
    int MountedRails,
    int TotalFilteredEvents,
    int TotalEvents);
