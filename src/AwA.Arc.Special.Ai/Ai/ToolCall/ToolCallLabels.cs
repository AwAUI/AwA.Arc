using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ToolCall"/> and <see cref="ToolCallGroup"/> show or announce, in English by default
/// (1:1 port of <c>TKCode.Arc.ToolCallLabels</c>). Replace the object to localize or reword.
/// </summary>
public sealed class ToolCallLabels
{
    /// <summary>The English defaults.</summary>
    public static ToolCallLabels Default { get; } = new();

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
        var parts = new List<string>(3) { "Done" };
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
