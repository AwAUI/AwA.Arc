using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AiWorkflow"/> shows or says, in English by default (1:1 port of <c>TKCode.Arc.AiWorkflowLabels</c>).
/// Replace the whole object to localize or reword; sentences carrying a value are format functions.
/// </summary>
public sealed class AiWorkflowLabels
{
    /// <summary>The English defaults.</summary>
    public static AiWorkflowLabels Default { get; } = new();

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
