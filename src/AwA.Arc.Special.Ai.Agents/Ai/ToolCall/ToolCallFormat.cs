using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>What a <see cref="ToolCallGroup"/> header displays: label, shimmer flag, quiet meta, and failure flag.</summary>
public readonly record struct ToolCallGroupHeader(string Label, bool Shimmers, string? Meta, bool MetaIsFailure);

/// <summary>
/// Pure arithmetic and wording helpers for <see cref="ToolCall"/> and <see cref="ToolCallGroup"/>
/// (1:1 port of <c>TKCode.Arc.ToolCallFormat</c>).
/// </summary>
public static class ToolCallFormat
{
    private const long TenthsPerMinute = 600;

    /// <summary>
    /// Formats a duration: <c>"760ms"</c> under 1 second (whole milliseconds), <c>"1.2s"</c> from 1 second
    /// (one decimal, <c>".0"</c> kept: 2970 ms reads <c>"3.0s"</c>), <c>"1m 05s"</c> from 1 minute.
    /// </summary>
    public static string FormatDuration(TimeSpan duration)
    {
        long ms = Math.Max(0L, (long)Math.Round(duration.TotalMilliseconds, MidpointRounding.AwayFromZero));
        if (ms < 1000L)
        {
            return ms.ToString(CultureInfo.InvariantCulture) + "ms";
        }
        long tenths = (ms + 50L) / 100L;
        if (tenths < TenthsPerMinute)
        {
            long whole = tenths / 10L;
            long frac = tenths % 10L;
            return FormattableString.Invariant($"{whole}.{frac}s");
        }
        long totalSeconds = (ms + 500L) / 1000L;
        long minutes = totalSeconds / 60L;
        long seconds = totalSeconds % 60L;
        return FormattableString.Invariant($"{minutes}m {seconds:00}s");
    }

    /// <summary>Whether a reason line shows under the title (Error or Approval with a non-empty message).</summary>
    public static bool ShowsNote(ToolCallStatus status, string? message)
        => status is ToolCallStatus.Error or ToolCallStatus.Approval && !string.IsNullOrEmpty(message);

    /// <summary>Whether the row displays inline action buttons (Retry, or Deny + Allow).</summary>
    public static bool ShowsActions(ToolCallStatus status)
        => status is ToolCallStatus.Error or ToolCallStatus.Approval;

    /// <summary>
    /// Row meta pieces: (summary, duration) for Success, ("Denied", null) for Denied, nothing for other statuses.
    /// <paramref name="compact"/> keeps only the duration (or summary if no duration); <paramref name="tight"/> hides meta.
    /// </summary>
    public static (string? Summary, string? Duration) Meta(
        ToolCallItem item,
        ToolCallLabels labels,
        bool compact = false,
        bool tight = false,
        ToolCallStatus? statusOverride = null)
    {
        if (tight)
        {
            return (null, null);
        }
        var status = statusOverride ?? item.Status;
        switch (status)
        {
            case ToolCallStatus.Success:
            {
                string? summary = item.SummaryText(labels);
                string? duration = item.EffectiveDuration is { } d ? labels.Duration(d) : null;
                if (compact && duration is not null)
                {
                    return (null, duration);
                }
                return (summary, duration);
            }
            case ToolCallStatus.Denied:
                return (labels.DeniedMeta, null);
            default:
                return (null, null);
        }
    }

    /// <summary>Row meta joined into a single string (<c>"4 results · 1.2s"</c>), or null when empty.</summary>
    public static string? MetaText(
        ToolCallItem item,
        ToolCallLabels labels,
        bool compact = false,
        bool tight = false,
        ToolCallStatus? statusOverride = null)
    {
        var (summary, duration) = Meta(item, labels, compact, tight, statusOverride);
        if (summary is null)
        {
            return duration;
        }
        return duration is null ? summary : summary + " · " + duration;
    }

    /// <summary>Status words read after a row's title by screen readers.</summary>
    public static string StatusWords(ToolCallItem item, ToolCallLabels labels, ToolCallStatus? statusOverride = null)
    {
        var status = statusOverride ?? item.Status;
        return status switch
        {
            ToolCallStatus.Running => labels.RunningStatus,
            ToolCallStatus.Success => labels.DoneStatus(item.SummaryText(labels), item.EffectiveDuration is { } d ? labels.Duration(d) : null),
            ToolCallStatus.Error => labels.FailedStatus(item.Message),
            ToolCallStatus.Approval => labels.ApprovalStatus,
            _ => labels.DeniedStatus,
        };
    }

    /// <summary>Accessible name of a row: <c>"Tool: phrase status words"</c>.</summary>
    public static string RowName(ToolCallItem item, ToolCallLabels labels, ToolCallStatus? statusOverride = null)
    {
        var status = statusOverride ?? item.Status;
        return labels.RowName(item.ToolName, item.TitleFor(status), StatusWords(item, labels, status));
    }

    /// <summary>Polite live announcement spoken when a call reaches <paramref name="statusOverride"/> (or its current status).</summary>
    public static string Announcement(ToolCallItem item, ToolCallLabels labels, ToolCallStatus? statusOverride = null)
    {
        var status = statusOverride ?? item.Status;
        string title = item.TitleFor(status);
        return status switch
        {
            ToolCallStatus.Running => labels.AnnounceRunning(item.ToolName, title),
            ToolCallStatus.Success => labels.AnnounceSuccess(item.ToolName, title, item.SummaryText(labels)),
            ToolCallStatus.Error => labels.AnnounceError(item.ToolName, title, item.Message),
            ToolCallStatus.Approval => labels.AnnounceApproval(item.ToolName, title),
            _ => labels.AnnounceDenied(item.ToolName, title),
        };
    }

    /// <summary>Sum of successful calls' durations (failed, waiting, denied, and running calls are excluded).</summary>
    public static TimeSpan TotalDuration(IReadOnlyList<ToolCallItem> items)
    {
        var total = TimeSpan.Zero;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.Status == ToolCallStatus.Success && item.EffectiveDuration is { } d)
            {
                total += d;
            }
        }
        return total;
    }

    /// <summary>Number of failed calls.</summary>
    public static int FailedCount(IReadOnlyList<ToolCallItem> items)
    {
        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Status == ToolCallStatus.Error) count++;
        }
        return count;
    }

    /// <summary>Whether the agent counts as working: <paramref name="isActive"/> when set, otherwise any call running.</summary>
    public static bool IsActive(IReadOnlyList<ToolCallItem> items, bool? isActive)
    {
        if (isActive.HasValue)
        {
            return isActive.Value;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Status == ToolCallStatus.Running) return true;
        }
        return false;
    }

    /// <summary>
    /// Computes the group header:
    /// Label: "Waiting for approval" (wins) &gt; "Using N tools" (shimmering while active) &gt; "Used N tools".
    /// Meta: "K failed" while any call failed &gt; total successful duration once settled &gt; null.
    /// </summary>
    public static ToolCallGroupHeader Header(IReadOnlyList<ToolCallItem> items, bool? isActive, ToolCallLabels labels)
    {
        bool active = IsActive(items, isActive);
        bool waiting = false;
        bool running = false;
        int failed = 0;
        for (int i = 0; i < items.Count; i++)
        {
            switch (items[i].Status)
            {
                case ToolCallStatus.Approval: waiting = true; break;
                case ToolCallStatus.Running: running = true; break;
                case ToolCallStatus.Error: failed++; break;
            }
        }

        string label;
        bool shimmers = false;
        if (waiting)
        {
            label = labels.WaitingForApproval;
        }
        else if (active)
        {
            label = labels.Using(items.Count);
            shimmers = true;
        }
        else
        {
            label = labels.Used(items.Count);
        }

        if (failed > 0)
        {
            return new ToolCallGroupHeader(label, shimmers, labels.Failed(failed), true);
        }

        string? meta = null;
        if (!active && !running && !waiting)
        {
            var total = TotalDuration(items);
            if (total > TimeSpan.Zero)
            {
                meta = labels.Duration(total);
            }
        }
        return new ToolCallGroupHeader(label, shimmers, meta, false);
    }

    /// <summary>Whether every call has settled (Success or Denied) and the agent is no longer active.</summary>
    public static bool IsSettled(IReadOnlyList<ToolCallItem> items, bool? isActive)
    {
        if (items.Count == 0 || IsActive(items, isActive))
        {
            return false;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Status is not (ToolCallStatus.Success or ToolCallStatus.Denied))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Whether the status requires a human decision (Error or Approval).</summary>
    public static bool NeedsDecision(ToolCallStatus status)
        => status is ToolCallStatus.Error or ToolCallStatus.Approval;

    /// <summary>Whether a group starts expanded by default (any Running, Approval, or Error call, or <paramref name="isActive"/> true).</summary>
    public static bool OpensByDefault(IReadOnlyList<ToolCallItem> items, bool? isActive)
    {
        if (isActive == true) return true;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Status is ToolCallStatus.Running or ToolCallStatus.Approval or ToolCallStatus.Error)
            {
                return true;
            }
        }
        return false;
    }
}
