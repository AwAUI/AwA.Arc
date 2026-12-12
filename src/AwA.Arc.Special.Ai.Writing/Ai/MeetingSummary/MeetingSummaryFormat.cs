using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Pure formatting helpers and realistic sample data for <see cref="MeetingSummary"/>.</summary>
internal static class MeetingSummaryFormat
{
    /// <summary>A transcript timestamp: "2:14", "17:05", from an hour on "1:02:07".</summary>
    public static string Timestamp(TimeSpan at)
    {
        long total = Math.Max(0L, (long)Math.Floor(at.TotalSeconds));
        long h = total / 3600L;
        long m = (total / 60L) % 60L;
        long s = total % 60L;
        return h > 0L
            ? string.Create(CultureInfo.InvariantCulture, $"{h}:{m:00}:{s:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{total / 60L}:{s:00}");
    }

    /// <summary>The first name: everything before the first space.</summary>
    public static string FirstName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;
        string trimmed = name.Trim();
        int space = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed[..space];
    }

    /// <summary>Up to two uppercase initials for an attendee avatar.</summary>
    public static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        }
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    /// <summary>Builds the header metadata string: platform, date/start time, and duration.</summary>
    public static string HeaderMeta(MeetingSummaryData data, MeetingSummaryLabels labels)
    {
        var parts = new List<string>(3);
        if (!string.IsNullOrWhiteSpace(data.Platform))
        {
            parts.Add(data.Platform);
        }
        if (data.StartsAt is { } startsAt)
        {
            parts.Add(labels.StartsAt(startsAt));
        }
        else if (!string.IsNullOrWhiteSpace(data.DateLabel))
        {
            parts.Add(data.DateLabel);
        }
        if (data.DurationMinutes > 0)
        {
            parts.Add(labels.Duration(data.DurationMinutes));
        }
        else if (!string.IsNullOrWhiteSpace(data.DurationLabel))
        {
            parts.Add(data.DurationLabel);
        }
        return string.Join(" · ", parts);
    }

    /// <summary>Builds the footer credit string: "Summarized by {model} · {words}".</summary>
    public static string FooterCredit(string? modelName, int transcriptWords, MeetingSummaryLabels labels)
    {
        var parts = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(modelName))
        {
            parts.Add(labels.SummarizedBy(modelName));
        }
        if (transcriptWords > 0)
        {
            parts.Add(labels.Words(transcriptWords));
        }
        return string.Join(" · ", parts);
    }

    /// <summary>Formats an action item's due label ("Due Fri" or "Due Oct 31").</summary>
    public static string? DueLabel(MeetingActionItem item, MeetingSummaryLabels labels)
    {
        if (item.DueDate is { } date)
        {
            return labels.Due(date);
        }
        if (string.IsNullOrWhiteSpace(item.Due))
        {
            return null;
        }
        return item.Due.StartsWith("Due ", StringComparison.OrdinalIgnoreCase)
            ? item.Due
            : "Due " + item.Due;
    }

    /// <summary>The notes as plain text for the clipboard: title, then each section as a list.</summary>
    public static string PlainText(MeetingSummaryData data, MeetingSummaryLabels labels, Func<MeetingActionItem, bool> isDone)
    {
        var text = new StringBuilder();
        text.Append(data.Title);

        void AppendSection(string heading, IReadOnlyList<string> lines)
        {
            if (lines.Count == 0) return;
            text.Append("\n\n").Append(heading);
            for (int i = 0; i < lines.Count; i++)
            {
                text.Append('\n').Append(lines[i]);
            }
        }

        var sumLines = new List<string>(data.Summary.Count);
        for (int i = 0; i < data.Summary.Count; i++)
        {
            sumLines.Add("- " + data.Summary[i].Text);
        }
        AppendSection(labels.Summary, sumLines);

        var decLines = new List<string>(data.Decisions.Count);
        for (int i = 0; i < data.Decisions.Count; i++)
        {
            decLines.Add("- " + data.Decisions[i].Text);
        }
        AppendSection(labels.Decisions, decLines);

        var actLines = new List<string>(data.ActionItems.Count);
        for (int i = 0; i < data.ActionItems.Count; i++)
        {
            var item = data.ActionItems[i];
            var sb = new StringBuilder();
            sb.Append(isDone(item) ? "- [x] " : "- [ ] ").Append(item.Text);
            var owner = data.Attendee(item.OwnerId);
            if (owner is not null)
            {
                sb.Append(" (").Append(owner.Name).Append(')');
            }
            string? due = DueLabel(item, labels);
            if (!string.IsNullOrEmpty(due))
            {
                sb.Append(", ").Append(due);
            }
            actLines.Add(sb.ToString());
        }
        AppendSection(labels.ActionItems, actLines);

        return text.ToString();
    }

    /// <summary>Empty meeting payload used when no data is supplied (shows the no-transcript state).</summary>
    public static readonly MeetingSummaryData EmptyMeeting = new(
        "Untitled meeting",
        string.Empty,
        string.Empty,
        [],
        [],
        [],
        [])
    {
        Platform = string.Empty,
    };

    /// <summary>Default realistic meeting notes (backward-compatible with AwA.Arc sample data).</summary>
    public static readonly MeetingSummaryData DefaultMeeting = new(
        "Q3 Design System & SDK Sync",
        "Oct 29 · 10:00 AM",
        "32 min",
        [
            new("maya", "Maya Lin", "Design"),
            new("alex", "Alex Rivera", "Platform"),
            new("sam", "Sam Patel", "Product"),
        ],
        [
            new("sum-1", "Reviewed v2.4 component token coverage and confirmed dark-mode contrast meets AA across all AI cards.", new("maya", "04:18", "All 17 special AI cards passed AA contrast on both neutral and slate dark themes.")),
            new("sum-2", "Benchmarked AOT trimming size after migrating to source-generated serialization; binary shrank by 31%.", new("alex", "14:52", "Turning on IsAotCompatible cut the published API image down by roughly a third.")),
        ],
        [
            new("dec-1", "Freeze public component props by Friday and ship the preview NuGet package Monday morning.", new("sam", "21:05", "Let's lock the prop names Friday EOD so docs and demos stay in sync.")),
            new("dec-2", "Default all animated AI widgets to respect reduced-motion tokens automatically.", new("maya", "25:40", "If motion is reduced or off, every mascot and chart holds a clean resting pose.")),
        ],
        [
            new("act-1", "Publish updated interactive gallery snippets for Special.Ai", "maya", "Fri", false, new("maya", "27:10", "I'll push the updated gallery examples before noon Friday.")),
            new("act-2", "Run cross-platform AOT smoke tests on macOS and Linux", "alex", "Thu", true, new("alex", "28:34", "Linux x64 smoke suite is already green; running macOS next.")),
            new("act-3", "Draft changelog announcement for enterprise customers", "sam", "Mon", false, new("sam", "30:12", "I'll circulate the draft changelog right after the freeze.")),
        ])
    {
        Platform = "Video call",
        DurationMinutes = 32,
        TranscriptWords = 4812,
    };

    /// <summary>Creates a default simulation backed by <see cref="DefaultMeeting"/>.</summary>
    public static MeetingSummarySimulation CreateDefaultSimulation() => new()
    {
        Meeting = DefaultMeeting,
        ModelName = "Claude Sonnet 4",
        FirstReferenceNumber = 411,
        ReferenceFormats = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["issues"] = "ARC-{0}",
            ["linear"] = "ARC-{0}",
            ["docs"] = "DOC-{0}",
        },
    };
}
