using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ToolCall"/> and <see cref="ToolCallGroup"/> show or announce, in English by default
/// (1:1 port of <c>TKCode.Arc.ToolCallLabels</c>). Replace the object to localize or reword.
/// </summary>
public sealed class ToolCallLabels
{
    /// <summary>The English defaults.</summary>
    public static ToolCallLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ToolCallLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ToolCallLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ToolCallLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        var inv = CultureInfo.InvariantCulture;

        string FormatDuration(TimeSpan duration)
        {
            long ms = Math.Max(0L, (long)Math.Round(duration.TotalMilliseconds, MidpointRounding.AwayFromZero));
            if (ms < 1000L)
            {
                return ArcLocalization.Text(localization, "arc.ToolCall.DurationMilliseconds", "{0}ms", ms);
            }
            long tenths = (ms + 50L) / 100L;
            if (tenths < 600L)
            {
                return ArcLocalization.Text(localization, "arc.ToolCall.DurationSeconds", "{0}.{1}s",
                    (tenths / 10L).ToString(inv), (tenths % 10L).ToString(inv));
            }
            long totalSeconds = (ms + 500L) / 1000L;
            long minutes = totalSeconds / 60L;
            long seconds = totalSeconds % 60L;
            return ArcLocalization.Text(localization, "arc.ToolCall.DurationMinutes", "{0}m {1}s",
                minutes, seconds.ToString("00", inv));
        }

        return new ToolCallLabels
        {
            Input = ArcLocalization.Text(localization, "arc.ToolCall.Input", d.Input),
            Output = ArcLocalization.Text(localization, "arc.ToolCall.Output", d.Output),
            Error = ArcLocalization.Text(localization, "arc.ToolCall.Error", d.Error),
            CopyInput = ArcLocalization.Text(localization, "arc.ToolCall.CopyInput", d.CopyInput),
            CopyOutput = ArcLocalization.Text(localization, "arc.ToolCall.CopyOutput", d.CopyOutput),
            CopyError = ArcLocalization.Text(localization, "arc.ToolCall.CopyError", d.CopyError),
            Copied = ArcLocalization.Text(localization, "arc.ToolCall.Copied", d.Copied),
            CopyFailed = ArcLocalization.Text(localization, "arc.ToolCall.CopyFailed", d.CopyFailed),
            ShowMoreLines = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.ShowMoreLinesOne", "Show 1 more line")
                : ArcLocalization.Text(localization, "arc.ToolCall.ShowMoreLines", "Show {0} more lines", n),
            ShowMoreRows = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.ShowMoreRowsOne", "Show 1 more row")
                : ArcLocalization.Text(localization, "arc.ToolCall.ShowMoreRows", "Show {0} more rows", n),
            ShowLess = ArcLocalization.Text(localization, "arc.ToolCall.ShowLess", d.ShowLess),
            EmptyTitle = ArcLocalization.Text(localization, "arc.ToolCall.EmptyTitle", d.EmptyTitle),
            Retry = ArcLocalization.Text(localization, "arc.ToolCall.Retry", d.Retry),
            Allow = ArcLocalization.Text(localization, "arc.ToolCall.Allow", d.Allow),
            Deny = ArcLocalization.Text(localization, "arc.ToolCall.Deny", d.Deny),
            ActionName = (action, title) => ArcLocalization.Text(localization, "arc.ToolCall.ActionName", "{0}: {1}", action, title),
            DeniedMeta = ArcLocalization.Text(localization, "arc.ToolCall.DeniedMeta", d.DeniedMeta),
            ApprovalPlaceholder = ArcLocalization.Text(localization, "arc.ToolCall.ApprovalPlaceholder", d.ApprovalPlaceholder),
            DeniedPlaceholder = ArcLocalization.Text(localization, "arc.ToolCall.DeniedPlaceholder", d.DeniedPlaceholder),
            RunningPlaceholder = ArcLocalization.Text(localization, "arc.ToolCall.RunningPlaceholder", d.RunningPlaceholder),
            EmptyOutput = ArcLocalization.Text(localization, "arc.ToolCall.EmptyOutput", d.EmptyOutput),
            Results = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.ResultsOne", "1 result")
                : ArcLocalization.Text(localization, "arc.ToolCall.Results", "{0} results", n),
            Rows = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.RowsOne", "1 row")
                : ArcLocalization.Text(localization, "arc.ToolCall.Rows", "{0} rows", n),
            Fields = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.FieldsOne", "1 field")
                : ArcLocalization.Text(localization, "arc.ToolCall.Fields", "{0} fields", n),
            Items = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.ItemsOne", "1 item")
                : ArcLocalization.Text(localization, "arc.ToolCall.Items", "{0} items", n),
            Duration = FormatDuration,
            RunningStatus = ArcLocalization.Text(localization, "arc.ToolCall.RunningStatus", d.RunningStatus),
            DoneStatus = (summary, duration) =>
            {
                bool hasSummary = !string.IsNullOrEmpty(summary);
                bool hasDuration = !string.IsNullOrEmpty(duration);
                string done = ArcLocalization.Text(localization, "arc.ToolCall.DoneStatus", "Done");
                if (hasSummary && hasDuration)
                {
                    return ArcLocalization.Text(localization, "arc.ToolCall.DoneStatusBoth", "{0}, {1}, {2}", done, summary, duration);
                }
                if (hasSummary)
                {
                    return ArcLocalization.Text(localization, "arc.ToolCall.DoneStatusSummary", "{0}, {1}", done, summary);
                }
                if (hasDuration)
                {
                    return ArcLocalization.Text(localization, "arc.ToolCall.DoneStatusDuration", "{0}, {1}", done, duration);
                }
                return done;
            },
            FailedStatus = message => string.IsNullOrEmpty(message)
                ? ArcLocalization.Text(localization, "arc.ToolCall.FailedStatus", "Failed")
                : ArcLocalization.Text(localization, "arc.ToolCall.FailedStatusWithMessage", "Failed: {0}", message),
            ApprovalStatus = ArcLocalization.Text(localization, "arc.ToolCall.ApprovalStatus", d.ApprovalStatus),
            DeniedStatus = ArcLocalization.Text(localization, "arc.ToolCall.DeniedStatus", d.DeniedStatus),
            RowName = (tool, title, status) => string.IsNullOrEmpty(tool)
                ? ArcLocalization.Text(localization, "arc.ToolCall.RowNameNoTool", "{0} {1}", title, status)
                : ArcLocalization.Text(localization, "arc.ToolCall.RowName", "{0}: {1} {2}", tool, title, status),
            AnnounceRunning = (tool, title) => string.IsNullOrEmpty(tool)
                ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceRunningNoTool", "{0}", title)
                : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceRunning", "{0}: {1}", tool, title),
            AnnounceSuccess = (tool, title, summary) =>
            {
                bool hasTool = !string.IsNullOrEmpty(tool);
                bool hasSummary = !string.IsNullOrEmpty(summary);
                if (!hasTool)
                {
                    return hasSummary
                        ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceSuccessNoTool", "{0}, {1}", title, summary)
                        : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceSuccessNoToolDone", "{0}, done", title);
                }
                return hasSummary
                    ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceSuccess", "{0}: {1}, {2}", tool, title, summary)
                    : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceSuccessDone", "{0}: {1}, done", tool, title);
            },
            AnnounceError = (tool, title, message) =>
            {
                bool hasTool = !string.IsNullOrEmpty(tool);
                bool hasMessage = !string.IsNullOrEmpty(message);
                if (!hasTool)
                {
                    return hasMessage
                        ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceErrorNoToolWithMessage", "{0}. {1}", title, message)
                        : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceErrorNoTool", "{0}", title);
                }
                return hasMessage
                    ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceErrorWithMessage", "{0}: {1}. {2}", tool, title, message)
                    : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceError", "{0}: {1}", tool, title);
            },
            AnnounceApproval = (tool, title) => string.IsNullOrEmpty(tool)
                ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceApprovalNoTool", "{0}, needs approval", title)
                : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceApproval", "{0}: {1}, needs approval", tool, title),
            AnnounceDenied = (tool, title) => string.IsNullOrEmpty(tool)
                ? ArcLocalization.Text(localization, "arc.ToolCall.AnnounceDeniedNoTool", "{0}, denied", title)
                : ArcLocalization.Text(localization, "arc.ToolCall.AnnounceDenied", "{0}: {1}, denied", tool, title),
            SimulatedNote = ArcLocalization.Text(localization, "arc.ToolCall.SimulatedNote", d.SimulatedNote),
            Using = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.UsingOne", "Using 1 tool")
                : ArcLocalization.Text(localization, "arc.ToolCall.Using", "Using {0} tools", n),
            Used = n => n == 1
                ? ArcLocalization.Text(localization, "arc.ToolCall.UsedOne", "Used 1 tool")
                : ArcLocalization.Text(localization, "arc.ToolCall.Used", "Used {0} tools", n),
            WaitingForApproval = ArcLocalization.Text(localization, "arc.ToolCall.WaitingForApproval", d.WaitingForApproval),
            Failed = n => ArcLocalization.Text(localization, "arc.ToolCall.Failed", "{0} failed", n),
        };
    }

    /// <summary>The Input section heading.</summary>
    public string Input { get; init; } = "Input";

    /// <summary>The Output section heading.</summary>
    public string Output { get; init; } = "Output";

    /// <summary>The Output section heading when the call failed.</summary>
    public string Error { get; init; } = "Error";

    /// <summary>The Input copy button accessible name.</summary>
    public string CopyInput { get; init; } = "Copy input";

    /// <summary>The Output copy button accessible name.</summary>
    public string CopyOutput { get; init; } = "Copy output";

    /// <summary>The Error copy button accessible name.</summary>
    public string CopyError { get; init; } = "Copy error";

    /// <summary>Announcement suffix after a successful copy ("Copy input: Copied").</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>Announcement suffix when clipboard copy failed.</summary>
    public string CopyFailed { get; init; } = "Copy failed";

    /// <summary>Fold button label for a JSON or text block with <c>n</c> hidden lines.</summary>
    public Func<int, string> ShowMoreLines { get; init; } = static n => n == 1 ? "Show 1 more line" : $"Show {n} more lines";

    /// <summary>Fold button label for a list or table with <c>n</c> hidden rows.</summary>
    public Func<int, string> ShowMoreRows { get; init; } = static n => n == 1 ? "Show 1 more row" : $"Show {n} more rows";

    /// <summary>Fold button label once everything is expanded.</summary>
    public string ShowLess { get; init; } = "Show less";

    /// <summary>Title of a row with no call (empty state).</summary>
    public string EmptyTitle { get; init; } = "No tool call";

    /// <summary>Retry button text on a failed call.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Allow button text on a call waiting for approval.</summary>
    public string Allow { get; init; } = "Allow";

    /// <summary>Deny button text on a call waiting for approval.</summary>
    public string Deny { get; init; } = "Deny";

    /// <summary>Action button accessible name ("Allow: Post a status note to #finance-ops").</summary>
    public Func<string, string, string> ActionName { get; init; } = static (action, title) => $"{action}: {title}";

    /// <summary>Quiet meta of a denied call.</summary>
    public string DeniedMeta { get; init; } = "Denied";

    /// <summary>Output placeholder while waiting for approval.</summary>
    public string ApprovalPlaceholder { get; init; } = "This call runs once you allow it.";

    /// <summary>Output placeholder for a denied call.</summary>
    public string DeniedPlaceholder { get; init; } = "This call did not run.";

    /// <summary>Output placeholder while running.</summary>
    public string RunningPlaceholder { get; init; } = "Waiting for the result.";

    /// <summary>Output placeholder when a successful call returned nothing.</summary>
    public string EmptyOutput { get; init; } = "No output.";

    /// <summary>Derived summary of a list output with <c>n</c> entries.</summary>
    public Func<int, string> Results { get; init; } = static n => n == 1 ? "1 result" : $"{n} results";

    /// <summary>Derived summary of a table output with <c>n</c> rows.</summary>
    public Func<int, string> Rows { get; init; } = static n => n == 1 ? "1 row" : $"{n} rows";

    /// <summary>Derived summary of a JSON object with <c>n</c> keys.</summary>
    public Func<int, string> Fields { get; init; } = static n => n == 1 ? "1 field" : $"{n} fields";

    /// <summary>Derived summary of a JSON array with <c>n</c> elements.</summary>
    public Func<int, string> Items { get; init; } = static n => n == 1 ? "1 item" : $"{n} items";

    /// <summary>Duration formatter: "760ms" under 1s, "1.2s" from 1s, "1m 05s" from 1m.</summary>
    public Func<TimeSpan, string> Duration { get; init; } = ToolCallFormat.FormatDuration;

    /// <summary>Status words for a running call.</summary>
    public string RunningStatus { get; init; } = "Running";

    /// <summary>Status words for a successful call, combining summary and duration.</summary>
    public Func<string?, string?, string> DoneStatus { get; init; } = static (summary, duration) =>
    {
        var parts = new System.Collections.Generic.List<string>(3) { "Done" };
        if (!string.IsNullOrEmpty(summary)) parts.Add(summary);
        if (!string.IsNullOrEmpty(duration)) parts.Add(duration);
        return string.Join(", ", parts);
    };

    /// <summary>Status words for a failed call.</summary>
    public Func<string?, string> FailedStatus { get; init; } = static message =>
        string.IsNullOrEmpty(message) ? "Failed" : $"Failed: {message}";

    /// <summary>Status words for a call waiting for approval.</summary>
    public string ApprovalStatus { get; init; } = "Needs approval";

    /// <summary>Status words for a denied call.</summary>
    public string DeniedStatus { get; init; } = "Denied";

    /// <summary>Row accessible name from tool, phrase, and status words.</summary>
    public Func<string, string, string, string> RowName { get; init; } = static (tool, title, status) =>
        string.IsNullOrEmpty(tool) ? $"{title} {status}" : $"{tool}: {title} {status}";

    /// <summary>Live announcement when a call starts running.</summary>
    public Func<string, string, string> AnnounceRunning { get; init; } = static (tool, title) => Named(tool, title);

    /// <summary>Live announcement when a call succeeds.</summary>
    public Func<string, string, string?, string> AnnounceSuccess { get; init; } = static (tool, title, summary) =>
        Named(tool, title) + ", " + (string.IsNullOrEmpty(summary) ? "done" : summary);

    /// <summary>Live announcement when a call fails.</summary>
    public Func<string, string, string?, string> AnnounceError { get; init; } = static (tool, title, message) =>
        string.IsNullOrEmpty(message) ? Named(tool, title) : $"{Named(tool, title)}. {message}";

    /// <summary>Live announcement when a call waits for approval.</summary>
    public Func<string, string, string> AnnounceApproval { get; init; } = static (tool, title) =>
        Named(tool, title) + ", needs approval";

    /// <summary>Live announcement when a call is denied.</summary>
    public Func<string, string, string> AnnounceDenied { get; init; } = static (tool, title) =>
        Named(tool, title) + ", denied";

    /// <summary>Appended when a simulation handles an unhandled Allow or Retry action.</summary>
    public string SimulatedNote { get; init; } = "This is sample data, so the call is only simulated.";

    /// <summary>Group header while the agent is working with <c>n</c> calls so far.</summary>
    public Func<int, string> Using { get; init; } = static n => n == 1 ? "Using 1 tool" : $"Using {n} tools";

    /// <summary>Group header once the agent stopped with <c>n</c> calls.</summary>
    public Func<int, string> Used { get; init; } = static n => n == 1 ? "Used 1 tool" : $"Used {n} tools";

    /// <summary>Group header while any call waits for approval (wins over Using/Used).</summary>
    public string WaitingForApproval { get; init; } = "Waiting for approval";

    /// <summary>Group meta when <c>n</c> calls failed.</summary>
    public Func<int, string> Failed { get; init; } = static n => $"{n} failed";

    private static string Named(string tool, string title) => string.IsNullOrEmpty(tool) ? title : $"{tool}: {title}";
}
