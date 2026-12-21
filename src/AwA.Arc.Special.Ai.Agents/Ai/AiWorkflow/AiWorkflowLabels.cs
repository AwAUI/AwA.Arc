using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AiWorkflow"/> shows or says, in English by default (1:1 port of <c>TKCode.Arc.AiWorkflowLabels</c>).
/// Replace the whole object to localize or reword; sentences carrying a value are format functions.
/// </summary>
public sealed class AiWorkflowLabels
{
    /// <summary>The English defaults.</summary>
    public static AiWorkflowLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AiWorkflowLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AiWorkflowLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AiWorkflowLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        var inv = CultureInfo.InvariantCulture;

        string FormatDuration(TimeSpan span)
        {
            if (span < TimeSpan.Zero)
            {
                span = TimeSpan.Zero;
            }
            long ms = (long)Math.Round(span.TotalMilliseconds, MidpointRounding.AwayFromZero);
            if (ms < 1000)
            {
                return ArcLocalization.Text(localization, "arc.AiWorkflow.DurationMilliseconds", "{0}ms", ms);
            }
            if (ms < 60_000)
            {
                long tenths = (long)Math.Round(ms / 100.0, MidpointRounding.AwayFromZero);
                if (tenths >= 600)
                {
                    return ArcLocalization.Text(localization, "arc.AiWorkflow.DurationMinutes", "{0}m {1}s", 1, "00");
                }
                long whole = tenths / 10;
                long frac = tenths % 10;
                return ArcLocalization.Text(localization, "arc.AiWorkflow.DurationSeconds", "{0}.{1}s", whole, frac);
            }
            long totalSec = (long)Math.Round(span.TotalSeconds, MidpointRounding.AwayFromZero);
            long minutes = totalSec / 60;
            long seconds = totalSec % 60;
            return ArcLocalization.Text(localization, "arc.AiWorkflow.DurationMinutes", "{0}m {1}s", minutes, seconds.ToString("00", inv));
        }

        return new AiWorkflowLabels
        {
            TestRun = ArcLocalization.Text(localization, "arc.AiWorkflow.TestRun", d.TestRun),
            Stop = ArcLocalization.Text(localization, "arc.AiWorkflow.Stop", d.Stop),
            Retry = ArcLocalization.Text(localization, "arc.AiWorkflow.Retry", d.Retry),
            AddStep = ArcLocalization.Text(localization, "arc.AiWorkflow.AddStep", d.AddStep),
            SearchPlaceholder = ArcLocalization.Text(localization, "arc.AiWorkflow.SearchPlaceholder", d.SearchPlaceholder),
            NoMatches = ArcLocalization.Text(localization, "arc.AiWorkflow.NoMatches", d.NoMatches),
            MenuName = ArcLocalization.Text(localization, "arc.AiWorkflow.MenuName", d.MenuName),
            ChooseTrigger = ArcLocalization.Text(localization, "arc.AiWorkflow.ChooseTrigger", d.ChooseTrigger),
            NoSteps = ArcLocalization.Text(localization, "arc.AiWorkflow.NoSteps", d.NoSteps),
            Remove = title => ArcLocalization.Text(localization, "arc.AiWorkflow.Remove", "Remove {0}", title),
            Running = ArcLocalization.Text(localization, "arc.AiWorkflow.Running", d.Running),
            Failed = ArcLocalization.Text(localization, "arc.AiWorkflow.Failed", d.Failed),
            Skipped = ArcLocalization.Text(localization, "arc.AiWorkflow.Skipped", d.Skipped),
            Duration = FormatDuration,
            DoneSpoken = duration => duration is { } t
                ? ArcLocalization.Text(localization, "arc.AiWorkflow.DoneSpoken", "Done in {0}", FormatDuration(t))
                : ArcLocalization.Text(localization, "arc.AiWorkflow.DoneSpokenNone", "Done"),
            NotRun = ArcLocalization.Text(localization, "arc.AiWorkflow.NotRun", d.NotRun),
            StepName = (title, app, status) => string.IsNullOrEmpty(app)
                ? ArcLocalization.Text(localization, "arc.AiWorkflow.StepNameNoApp", "{0}, {1}", title, status)
                : ArcLocalization.Text(localization, "arc.AiWorkflow.StepName", "{0}, {1}, {2}", title, app, status),
            Simulated = ArcLocalization.Text(localization, "arc.AiWorkflow.Simulated", d.Simulated),
            Ready = ArcLocalization.Text(localization, "arc.AiWorkflow.Ready", d.Ready),
            Passed = duration => ArcLocalization.Text(localization, "arc.AiWorkflow.Passed", "Passed in {0}", FormatDuration(duration)),
            FailedAt = title => ArcLocalization.Text(localization, "arc.AiWorkflow.FailedAt", "Failed at {0}", title),
            Testing = ArcLocalization.Text(localization, "arc.AiWorkflow.Testing", d.Testing),
            Stopped = ArcLocalization.Text(localization, "arc.AiWorkflow.Stopped", d.Stopped),
            Route = path => ArcLocalization.Text(localization, "arc.AiWorkflow.Route", "Took the {0} path", path),
            Paths = ArcLocalization.Text(localization, "arc.AiWorkflow.Paths", d.Paths),
            PathName = path => ArcLocalization.Text(localization, "arc.AiWorkflow.PathName", "{0} path", path),
            StepsName = ArcLocalization.Text(localization, "arc.AiWorkflow.StepsName", d.StepsName),
            Loading = ArcLocalization.Text(localization, "arc.AiWorkflow.Loading", d.Loading),
            AnnounceStarted = ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceStarted", d.AnnounceStarted),
            AnnounceStepDone = (title, duration, output) => string.IsNullOrEmpty(output)
                ? ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceStepDone", "{0} done in {1}.", title, FormatDuration(duration))
                : ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceStepDoneWithOutput", "{0} done in {1}. {2}", title, FormatDuration(duration), output),
            AnnounceStepFailed = (title, error) => ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceStepFailed", "{0} failed: {1}", title, error),
            AnnouncePassed = duration => ArcLocalization.Text(localization, "arc.AiWorkflow.AnnouncePassed", "Test run passed in {0}.", FormatDuration(duration)),
            AnnounceStopped = ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceStopped", d.AnnounceStopped),
            AnnounceSimulated = ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceSimulated", d.AnnounceSimulated),
            AnnounceAdded = title => ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceAdded", "Added {0}", title),
            AnnounceRemoved = title => ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceRemoved", "Removed {0}", title),
            AnnounceReordered = title => ArcLocalization.Text(localization, "arc.AiWorkflow.AnnounceReordered", "Moved {0}", title),
        };
    }

    public string TestRun { get; init; } = "Test run";
    public string Stop { get; init; } = "Stop";
    public string Retry { get; init; } = "Retry";
    public string AddStep { get; init; } = "Add step";
    public string SearchPlaceholder { get; init; } = "Search steps";
    public string NoMatches { get; init; } = "No steps match";
    public string MenuName { get; init; } = "Steps you can add";
    public string ChooseTrigger { get; init; } = "Choose a trigger to start the flow";
    public string NoSteps { get; init; } = "No steps yet";

    public Func<string, string> Remove { get; init; } = static title => "Remove " + title;

    public string Running { get; init; } = "Running";
    public string Failed { get; init; } = "Failed";
    public string Skipped { get; init; } = "Skipped";

    public Func<TimeSpan, string> Duration { get; init; } = AiWorkflowFormat.Duration;

    public Func<TimeSpan?, string> DoneSpoken { get; init; } =
        static d => d is { } t ? "Done in " + AiWorkflowFormat.Duration(t) : "Done";

    public string NotRun { get; init; } = "Not run";

    public Func<string, string?, string, string> StepName { get; init; } =
        static (title, app, status) => string.IsNullOrEmpty(app) ? title + ", " + status : title + ", " + app + ", " + status;

    public string Simulated { get; init; } = "Simulated";
    public string Ready { get; init; } = "Ready to test";

    public Func<TimeSpan, string> Passed { get; init; } = static d => "Passed in " + AiWorkflowFormat.Duration(d);
    public Func<string, string> FailedAt { get; init; } = static title => "Failed at " + title;

    public string Testing { get; init; } = "Testing";
    public string Stopped { get; init; } = "Stopped";

    public Func<string, string> Route { get; init; } = static path => "Took the " + path + " path";

    public string Paths { get; init; } = "Paths";
    public Func<string, string> PathName { get; init; } = static path => path + " path";
    public string StepsName { get; init; } = "Steps";
    public string Loading { get; init; } = "Loading workflow";

    public string AnnounceStarted { get; init; } = "Test run started";

    public Func<string, TimeSpan, string?, string> AnnounceStepDone { get; init; } =
        static (title, d, output) => title + " done in " + AiWorkflowFormat.Duration(d) + (string.IsNullOrEmpty(output) ? "." : ". " + output);

    public Func<string, string, string> AnnounceStepFailed { get; init; } =
        static (title, error) => title + " failed: " + error;

    public Func<TimeSpan, string> AnnouncePassed { get; init; } =
        static d => "Test run passed in " + AiWorkflowFormat.Duration(d) + ".";

    public string AnnounceStopped { get; init; } = "Test run stopped.";
    public string AnnounceSimulated { get; init; } = "Simulated, nothing was sent.";

    public Func<string, string> AnnounceAdded { get; init; } = static title => "Added " + title;
    public Func<string, string> AnnounceRemoved { get; init; } = static title => "Removed " + title;
    public Func<string, string> AnnounceReordered { get; init; } = static title => "Moved " + title;
}
