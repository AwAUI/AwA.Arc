using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word an <see cref="AgentStatus"/> shows or announces, in English by default (1:1 port of official
/// <c>TKCode.Arc.AgentStatusLabels</c>). Replace the instance to translate or reword.
/// </summary>
public sealed class AgentStatusLabels
{
    /// <summary>Shared default English labels.</summary>
    public static AgentStatusLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AgentStatusLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static AgentStatusLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AgentStatusLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        var inv = CultureInfo.InvariantCulture;

        string FormatTotalText(TimeSpan duration)
        {
            long seconds = Math.Max(0, (long)Math.Floor(duration.TotalMilliseconds / 1000.0 + 0.5));
            if (seconds < 60)
            {
                return ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSeconds", "{0}s", seconds);
            }
            if (seconds < 3600)
            {
                return ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalMinutes", "{0}m {1}s", seconds / 60, seconds % 60);
            }
            return ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalHours", "{0}h {1}m", seconds / 3600, seconds / 60 % 60);
        }

        string FormatTotalSpokenText(TimeSpan duration)
        {
            long totalSeconds = Math.Max(0, (long)Math.Floor(duration.TotalMilliseconds / 1000.0 + 0.5));
            long h = totalSeconds / 3600;
            long m = totalSeconds / 60 % 60;
            long s = totalSeconds % 60;
            var parts = new List<string>(3);
            if (h > 0)
            {
                parts.Add(h == 1
                    ? ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenHourOne", "1 hour")
                    : ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenHours", "{0} hours", h));
            }
            if (m > 0)
            {
                parts.Add(m == 1
                    ? ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenMinuteOne", "1 minute")
                    : ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenMinutes", "{0} minutes", m));
            }
            if (s > 0 || parts.Count == 0)
            {
                parts.Add(s == 1
                    ? ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenSecondOne", "1 second")
                    : ArcLocalization.Text(localization, "arc.AgentStatus.FormatTotalSpokenSeconds", "{0} seconds", s));
            }
            return string.Join(" ", parts);
        }

        return new AgentStatusLabels
        {
            DefaultAgentName = ArcLocalization.Text(localization, "arc.AgentStatus.DefaultAgentName", d.DefaultAgentName),
            Ready = ArcLocalization.Text(localization, "arc.AgentStatus.Ready", d.Ready),
            Paused = ArcLocalization.Text(localization, "arc.AgentStatus.Paused", d.Paused),
            Working = ArcLocalization.Text(localization, "arc.AgentStatus.Working", d.Working),
            NeedsInput = ArcLocalization.Text(localization, "arc.AgentStatus.NeedsInput", d.NeedsInput),
            Failed = ArcLocalization.Text(localization, "arc.AgentStatus.Failed", d.Failed),
            DoneIn = (total, outcome) => string.IsNullOrEmpty(outcome)
                ? ArcLocalization.Text(localization, "arc.AgentStatus.DoneInNoOutcome", "Done in {0}", total)
                : ArcLocalization.Text(localization, "arc.AgentStatus.DoneIn", "Done in {0} · {1}", total, outcome),
            DoneInSpoken = (total, outcome) => string.IsNullOrEmpty(outcome)
                ? ArcLocalization.Text(localization, "arc.AgentStatus.DoneInSpokenNoOutcome", "done in {0}", total)
                : ArcLocalization.Text(localization, "arc.AgentStatus.DoneInSpoken", "done in {0}, {1}", total, outcome),
            StoppedAfter = total => ArcLocalization.Text(localization, "arc.AgentStatus.StoppedAfter", "Stopped after {0}", total),
            StoppedAfterSpoken = total => ArcLocalization.Text(localization, "arc.AgentStatus.StoppedAfterSpoken", "stopped after {0}", total),
            Count = (value, total) => ArcLocalization.Text(localization, "arc.AgentStatus.Count", "{0} of {1}", value, total),
            StepOf = (index, total) => ArcLocalization.Text(localization, "arc.AgentStatus.StepOf", "Step {0} of {1}", index, total),
            StepsFinished = (finished, total) => ArcLocalization.Text(localization, "arc.AgentStatus.StepsFinished", "{0} of {1} steps", finished, total),
            ProgressValueText = (finished, total) => ArcLocalization.Text(localization, "arc.AgentStatus.ProgressValueText", "{0} of {1} steps finished", finished, total),
            RunProgress = ArcLocalization.Text(localization, "arc.AgentStatus.RunProgress", d.RunProgress),
            RunDetails = agent => ArcLocalization.Text(localization, "arc.AgentStatus.RunDetails", "{0} run details", agent),
            EmptyPanel = agent => ArcLocalization.Text(localization, "arc.AgentStatus.EmptyPanel", "Nothing has run yet. Steps appear here once {0} starts.", agent),
            PillName = (agent, activity, elapsed) => elapsed is null
                ? ArcLocalization.Text(localization, "arc.AgentStatus.PillName", "{0}: {1}", agent, activity)
                : ArcLocalization.Text(localization, "arc.AgentStatus.PillNameElapsed", "{0}: {1}, {2} elapsed", agent, activity, elapsed),
            Announcement = (agent, text, notice) => string.IsNullOrEmpty(notice)
                ? ArcLocalization.Text(localization, "arc.AgentStatus.Announcement", "{0}: {1}", agent, text)
                : ArcLocalization.Text(localization, "arc.AgentStatus.AnnouncementWithNotice", "{0}: {1}. {2}", agent, text, notice),
            Pause = ArcLocalization.Text(localization, "arc.AgentStatus.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.AgentStatus.Resume", d.Resume),
            Stop = ArcLocalization.Text(localization, "arc.AgentStatus.Stop", d.Stop),
            Approve = ArcLocalization.Text(localization, "arc.AgentStatus.Approve", d.Approve),
            Deny = ArcLocalization.Text(localization, "arc.AgentStatus.Deny", d.Deny),
            Retry = ArcLocalization.Text(localization, "arc.AgentStatus.Retry", d.Retry),
            OpenRun = ArcLocalization.Text(localization, "arc.AgentStatus.OpenRun", d.OpenRun),
            Opened = ArcLocalization.Text(localization, "arc.AgentStatus.Opened", d.Opened),
            FormatTimer = span =>
            {
                long totalSeconds = Math.Max(0, (long)Math.Floor(span.TotalMilliseconds / 1000.0));
                long h = totalSeconds / 3600;
                long m = totalSeconds / 60 % 60;
                long s = totalSeconds % 60;
                string ss = s.ToString("00", inv);
                return h > 0
                    ? ArcLocalization.Text(localization, "arc.AgentStatus.FormatTimerHours", "{0}:{1}:{2}", h, m.ToString("00", inv), ss)
                    : ArcLocalization.Text(localization, "arc.AgentStatus.FormatTimer", "{0}:{1}", totalSeconds / 60, ss);
            },
            FormatTotal = FormatTotalText,
            FormatTotalSpoken = FormatTotalSpokenText,
            FormatStepDuration = duration =>
            {
                long ms = Math.Max(0, (long)Math.Round(duration.TotalMilliseconds, MidpointRounding.AwayFromZero));
                long tenths = (ms + 50) / 100;
                if (tenths >= 600)
                {
                    return FormatTotalText(duration);
                }
                string whole = (tenths / 10).ToString(inv);
                string frac = (tenths % 10).ToString(inv);
                return ArcLocalization.Text(localization, "arc.AgentStatus.FormatStepDuration", "{0}.{1}s", whole, frac);
            },
            FormatLiveStepDuration = elapsed =>
            {
                long secs = Math.Max(0, (long)Math.Floor(elapsed.TotalMilliseconds / 1000.0));
                return ArcLocalization.Text(localization, "arc.AgentStatus.FormatLiveStepDuration", "{0}s", secs);
            },
        };
    }

    /// <summary>The agent's name when neither <see cref="AgentStatus.Agent"/> nor <see cref="AgentStatus.AgentName"/> is set.</summary>
    public string DefaultAgentName { get; set; } = "Agent";

    /// <summary>The idle label, and the label once a finished run has settled.</summary>
    public string Ready { get; set; } = "Ready";

    /// <summary>The label while paused.</summary>
    public string Paused { get; set; } = "Paused";

    /// <summary>The label while working when no activity is given.</summary>
    public string Working { get; set; } = "Working";

    /// <summary>The label while input is needed when no request is given.</summary>
    public string NeedsInput { get; set; } = "Approval needed";

    /// <summary>The label after a failure when no failure is given.</summary>
    public string Failed { get; set; } = "Failed";

    /// <summary>The done label: the formatted total and the outcome (null when none), "Done in 2m 23s · 5 files touched".</summary>
    public Func<string, string?, string> DoneIn { get; set; } =
        (total, outcome) => string.IsNullOrEmpty(outcome) ? $"Done in {total}" : $"Done in {total} · {outcome}";

    /// <summary>The done announcement after the agent's name: "done in 14 seconds, 5 files touched".</summary>
    public Func<string, string?, string> DoneInSpoken { get; set; } =
        (total, outcome) => string.IsNullOrEmpty(outcome) ? $"done in {total}" : $"done in {total}, {outcome}";

    /// <summary>The stopped label: "Stopped after 7s".</summary>
    public Func<string, string> StoppedAfter { get; set; } = total => $"Stopped after {total}";

    /// <summary>The stopped announcement after the agent's name: "stopped after 7 seconds".</summary>
    public Func<string, string> StoppedAfterSpoken { get; set; } = total => $"stopped after {total}";

    /// <summary>An activity's count: "8 of 12".</summary>
    public Func<int, int, string> Count { get; set; } = (value, total) => $"{value} of {total}";

    /// <summary>The panel's step counter while the run is live: "Step 3 of 6".</summary>
    public Func<int, int, string> StepOf { get; set; } = (index, total) => $"Step {index} of {total}";

    /// <summary>The panel's step counter once the run ended: "6 of 6 steps".</summary>
    public Func<int, int, string> StepsFinished { get; set; } = (finished, total) => $"{finished} of {total} steps";

    /// <summary>The progress bar's value text: "4 of 6 steps finished".</summary>
    public Func<int, int, string> ProgressValueText { get; set; } = (finished, total) => $"{finished} of {total} steps finished";

    /// <summary>The progress bar's accessible name.</summary>
    public string RunProgress { get; set; } = "Run progress";

    /// <summary>The panel's accessible name: "Research agent run details".</summary>
    public Func<string, string> RunDetails { get; set; } = agent => $"{agent} run details";

    /// <summary>The panel's text before a run has any step.</summary>
    public Func<string, string> EmptyPanel { get; set; } = agent => $"Nothing has run yet. Steps appear here once {agent} starts.";

    /// <summary>The pill's accessible name: "Coding agent: Checking specs 8 of 12, 0:09 elapsed".</summary>
    public Func<string, string, string?, string> PillName { get; set; } =
        (agent, activity, elapsed) => elapsed is null ? $"{agent}: {activity}" : $"{agent}: {activity}, {elapsed} elapsed";

    /// <summary>A polite announcement: "Coding agent: Paused. The run holds where it is.".</summary>
    public Func<string, string, string?, string> Announcement { get; set; } =
        (agent, text, notice) => string.IsNullOrEmpty(notice) ? $"{agent}: {text}" : $"{agent}: {text}. {notice}";

    /// <summary>The Pause button.</summary>
    public string Pause { get; set; } = "Pause";

    /// <summary>The Resume button.</summary>
    public string Resume { get; set; } = "Resume";

    /// <summary>The Stop button.</summary>
    public string Stop { get; set; } = "Stop";

    /// <summary>The Approve button.</summary>
    public string Approve { get; set; } = "Approve";

    /// <summary>The Deny button.</summary>
    public string Deny { get; set; } = "Deny";

    /// <summary>The Retry button.</summary>
    public string Retry { get; set; } = "Retry";

    /// <summary>The Open run button.</summary>
    public string OpenRun { get; set; } = "Open run";

    /// <summary>The Open run button's confirmation for a moment after it was pressed.</summary>
    public string Opened { get; set; } = "Opened";

    /// <summary>The timer: active time as shown, "2:20".</summary>
    public Func<TimeSpan, string> FormatTimer { get; set; } = AgentStatusFormat.Timer;

    /// <summary>A run's total as shown in "Done in …" and "Stopped after …", "2m 23s".</summary>
    public Func<TimeSpan, string> FormatTotal { get; set; } = AgentStatusFormat.Total;

    /// <summary>A run's total in words for announcements, "2 minutes 23 seconds".</summary>
    public Func<TimeSpan, string> FormatTotalSpoken { get; set; } = AgentStatusFormat.TotalSpoken;

    /// <summary>A finished step's duration, "1.9s".</summary>
    public Func<TimeSpan, string> FormatStepDuration { get; set; } = AgentStatusFormat.StepDuration;

    /// <summary>A running or waiting step's time so far, "12s".</summary>
    public Func<TimeSpan, string> FormatLiveStepDuration { get; set; } = AgentStatusFormat.LiveStepDuration;
}
