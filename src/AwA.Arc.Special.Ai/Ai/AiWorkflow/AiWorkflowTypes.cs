using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Functional kind of one step in an <see cref="AiWorkflow"/>.</summary>
public enum AiWorkflowStepKind
{
    /// <summary>Starts the flow (a new email, a schedule, a webhook). Always the first step; it cannot be removed.</summary>
    Trigger,

    /// <summary>A model step: classify, summarize, draft or extract.</summary>
    Ai,

    /// <summary>Does something in an app: posts a message, creates an issue, adds a row.</summary>
    Action,

    /// <summary>Picks one of its paths. One per flow, as the last top-level step.</summary>
    Branch,
}

/// <summary>Runtime test status of one step in an <see cref="AiWorkflow"/>.</summary>
public enum AiWorkflowStepStatus
{
    /// <summary>Not reached yet (or no run).</summary>
    Idle,

    /// <summary>Running now: the activity line shimmers.</summary>
    Running,

    /// <summary>Finished: its duration and output preview show.</summary>
    Done,

    /// <summary>Failed: its error and Retry show.</summary>
    Failed,

    /// <summary>On a branch path the run did not take.</summary>
    Skipped,
}

/// <summary>How a test run of an <see cref="AiWorkflow"/> ended.</summary>
public enum AiWorkflowRunStatus
{
    /// <summary>Every step on the taken path finished.</summary>
    Passed,

    /// <summary>The run stopped on a failed step.</summary>
    Failed,
}

/// <summary>What changed in the steps of an <see cref="AiWorkflow"/>.</summary>
public enum AiWorkflowChangeKind
{
    /// <summary>A step was added from the add step menu or the empty state.</summary>
    Added,

    /// <summary>A step was removed with its remove button.</summary>
    Removed,

    /// <summary>A step was reordered within its step list.</summary>
    Reordered,
}

/// <summary>
/// The app a step of an <see cref="AiWorkflow"/> belongs to: a name read to screen readers and shown in the add step menu,
/// and a mark (a 24 × 24 stroked glyph) drawn in a small 20 × 20 hairline square on the rail.
/// </summary>
public sealed class AiWorkflowApp
{
    /// <summary>Creates an empty app; set <see cref="Name"/> and <see cref="Mark"/>.</summary>
    public AiWorkflowApp()
    {
    }

    /// <summary>Creates an app with an id, a name, and a mark.</summary>
    public AiWorkflowApp(string id, string name, SvgDocument? mark, bool isAccent = false)
    {
        Id = id;
        Name = name;
        Mark = mark;
        IsAccent = isAccent;
    }

    /// <summary>A short id (<c>"mail"</c>, <c>"ai"</c>, ...); built-in apps are found by it.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The name read with the step (<c>"Create issue, Tracker, Done in 700ms"</c>).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The mark: a 24 × 24 stroked glyph, drawn in foreground or accent color.</summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>Draws the mark in the accent color (the AI steps).</summary>
    public bool IsAccent { get; set; }

    public static AiWorkflowApp Mail { get; } = new("mail", "Mail", ArcIcons.Mail);
    public static AiWorkflowApp Ai { get; } = new("ai", "AI", ArcIcons.Sparkles, isAccent: true);
    public static AiWorkflowApp Chat { get; } = new("chat", "Chat", ArcIcons.MessageSquare);
    public static AiWorkflowApp Tracker { get; } = new("tracker", "Tracker", ArcIcons.CircleDot);
    public static AiWorkflowApp Docs { get; } = new("docs", "Docs", ArcIcons.FileText);
    public static AiWorkflowApp Sheets { get; } = new("sheets", "Sheets", ArcIcons.Table);
    public static AiWorkflowApp Crm { get; } = new("crm", "CRM", ArcIcons.Users);
    public static AiWorkflowApp Helpdesk { get; } = new("helpdesk", "Help desk", ArcIcons.Inbox);
    public static AiWorkflowApp Repo { get; } = new("repo", "Repo", ArcIcons.Code);
    public static AiWorkflowApp Payments { get; } = new("payments", "Payments", ArcIcons.CreditCard);
    public static AiWorkflowApp Schedule { get; } = new("schedule", "Schedule", ArcIcons.Clock);
    public static AiWorkflowApp Webhook { get; } = new("webhook", "Webhook", ArcIcons.Zap);
    public static AiWorkflowApp Branch { get; } = new("branch", "Branch", ArcIcons.GitBranch);

    /// <summary>Every built-in app.</summary>
    public static IReadOnlyList<AiWorkflowApp> BuiltIn { get; } =
        [Mail, Ai, Chat, Tracker, Docs, Sheets, Crm, Helpdesk, Repo, Payments, Schedule, Webhook, Branch];

    /// <summary>
    /// Returns the built-in app matching <paramref name="id"/> (case-insensitive by id or name),
    /// or a new custom app named after <paramref name="id"/> with no mark.
    /// </summary>
    public static AiWorkflowApp Parse(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return new AiWorkflowApp(string.Empty, string.Empty, null);
        }
        for (int i = 0; i < BuiltIn.Count; i++)
        {
            var app = BuiltIn[i];
            if (string.Equals(app.Id, id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(app.Name, id, StringComparison.OrdinalIgnoreCase))
            {
                return app;
            }
        }
        if (string.Equals(id, "Arc AI", StringComparison.OrdinalIgnoreCase))
        {
            return new AiWorkflowApp("arc-ai", "Arc AI", ArcIcons.Sparkles, isAccent: true);
        }
        if (string.Equals(id, "Router", StringComparison.OrdinalIgnoreCase))
        {
            return new AiWorkflowApp("router", "Router", ArcIcons.GitBranch);
        }
        if (string.Equals(id, "Database", StringComparison.OrdinalIgnoreCase))
        {
            return new AiWorkflowApp("database", "Database", ArcIcons.Server);
        }
        return new AiWorkflowApp(id, id, null);
    }
}

/// <summary>
/// The output preview of a step of an <see cref="AiWorkflow"/>, rendered inline in small muted text under the step,
/// aligned with its title.
/// </summary>
public abstract class AiWorkflowOutput
{
    /// <summary>The output in one line of plain text (read in the run's announcements).</summary>
    public abstract string Summary { get; }
}

/// <summary>An email: the sender and subject on one line and a two-line preview.</summary>
public sealed class AiWorkflowEmailOutput : AiWorkflowOutput
{
    public string From { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Preview { get; set; } = string.Empty;
    public override string Summary => From + ": " + Subject;
}

/// <summary>A label a model chose: a hairline chip with an accent dot, monospace confidence, and streamed reason.</summary>
public sealed class AiWorkflowLabelOutput : AiWorkflowOutput
{
    public string Label { get; set; } = string.Empty;
    public double? Confidence { get; set; }
    public string? Reason { get; set; }
    public override string Summary => Label;
}

/// <summary>The path a branch took. Return it from a branch step to pick the path.</summary>
public sealed class AiWorkflowRouteOutput : AiWorkflowOutput
{
    public string PathId { get; set; } = string.Empty;
    public string? Note { get; set; }
    public override string Summary => Note ?? PathId;
}

/// <summary>A posted chat message.</summary>
public sealed class AiWorkflowMessageOutput : AiWorkflowOutput
{
    public string Channel { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public override string Summary => Channel + ": " + Text;
}

/// <summary>A created or updated record: an issue key, a row, a ticket, or a page.</summary>
public sealed class AiWorkflowRecordOutput : AiWorkflowOutput
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Meta { get; set; }
    public override string Summary => Id + " " + Title;
}

/// <summary>Free text, such as a drafted reply; it streams in fast word chunks.</summary>
public sealed class AiWorkflowTextOutput : AiWorkflowOutput
{
    public string Text { get; set; } = string.Empty;
    public override string Summary => Text;
}

/// <summary>One path of a branch step: a label for its tab and the steps that run when the branch picks it.</summary>
public sealed class AiWorkflowBranchPath
{
    /// <summary>The id an <see cref="AiWorkflowRouteOutput"/> names.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The tab's label (<c>"Urgent"</c>).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The steps on this path, in order.</summary>
    public List<AiWorkflowStep> Steps { get; set; } = [];

    internal AiWorkflowBranchPath DeepClone() => new()
    {
        Id = Id,
        Label = Label,
        Steps = [.. Steps.Select(static s => s.DeepClone())],
    };
}

/// <summary>
/// One automation node in an <see cref="AiWorkflow"/>. Preserves 100% backward compatibility with the positional
/// 7-parameter record constructor while supporting full <c>TKCode.Arc</c> rich metadata (<see cref="App"/>,
/// <see cref="Detail"/>, <see cref="Activity"/>, <see cref="Output"/>, <see cref="EstimatedDuration"/>,
/// <see cref="Error"/>, and <see cref="Paths"/>).
/// </summary>
public sealed record AiWorkflowStep(
    string Id,
    AiWorkflowStepKind Kind,
    string Title,
    string AppName,
    string? OutputPreview = null,
    string? Duration = null,
    AiWorkflowStepStatus Status = AiWorkflowStepStatus.Idle)
{
    /// <summary>Parameterless constructor for object-initializer usage matching <c>TKCode.Arc</c>.</summary>
    public AiWorkflowStep()
        : this(string.Empty, AiWorkflowStepKind.Action, string.Empty, string.Empty)
    {
    }

    /// <summary>The app this step belongs to (mark, display name, and accent flag).</summary>
    public AiWorkflowApp? App { get; init; }

    /// <summary>One line of detail beside/under the title (<c>"Support team"</c>).</summary>
    public string? Detail { get; init; }

    /// <summary>What the step says while it runs; the detail line crossfades to it and shimmers.</summary>
    public string? Activity { get; init; }

    /// <summary>Structured output shown by a simulated run.</summary>
    public AiWorkflowOutput? Output { get; init; }

    /// <summary>How long a simulated run takes (600 ms when null and <see cref="Duration"/> is empty).</summary>
    public TimeSpan? EstimatedDuration { get; init; }

    /// <summary>A simulated run fails with this message on its first attempt; Retry then passes.</summary>
    public string? Error { get; init; }

    /// <summary>A branch's paths (each with its own ordered steps).</summary>
    public List<AiWorkflowBranchPath> Paths { get; init; } = [];

    internal AiWorkflowApp? ResolveApp()
    {
        if (App is not null)
        {
            return App;
        }
        return string.IsNullOrWhiteSpace(AppName) ? null : AiWorkflowApp.Parse(AppName);
    }

    internal string ResolveAppName()
        => !string.IsNullOrWhiteSpace(App?.Name) ? App!.Name : AppName;

    internal TimeSpan? ResolveDuration()
        => EstimatedDuration ?? AiWorkflowFormat.ParseDuration(Duration);

    internal AiWorkflowOutput? ResolveOutput()
    {
        if (Output is not null)
        {
            return Output;
        }
        return string.IsNullOrEmpty(OutputPreview) ? null : new AiWorkflowTextOutput { Text = OutputPreview };
    }

    internal AiWorkflowStep DeepClone() => this with
    {
        Paths = Paths is { Count: > 0 } ? [.. Paths.Select(static p => p.DeepClone())] : [],
    };
}

/// <summary>
/// An entry of the add step menu of an <see cref="AiWorkflow"/>: the same shape as a step without an id.
/// Triggers are offered in the empty state; everything else is in the menu.
/// </summary>
public sealed class AiWorkflowCatalogItem
{
    public AiWorkflowStepKind Kind { get; set; } = AiWorkflowStepKind.Action;
    public AiWorkflowApp? App { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string? Activity { get; set; }
    public AiWorkflowOutput? Output { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Error { get; set; }
    public List<AiWorkflowBranchPath> Paths { get; set; } = [];

    /// <summary>Makes a step from the catalog entry with the given id.</summary>
    public AiWorkflowStep ToStep(string id) => new(
        id,
        Kind,
        Title,
        App?.Name ?? string.Empty,
        Output?.Summary,
        Duration is { } d ? AiWorkflowFormat.Duration(d) : null,
        AiWorkflowStepStatus.Idle)
    {
        App = App,
        Detail = Detail,
        Activity = Activity,
        Output = Output,
        EstimatedDuration = Duration,
        Error = Error,
        Paths = Paths is { Count: > 0 } ? [.. Paths.Select(static p => p.DeepClone())] : [],
    };
}

/// <summary>Context passed to <see cref="AiWorkflow.RunStep"/> for each step.</summary>
public sealed class AiWorkflowRunStepContext
{
    internal AiWorkflowRunStepContext(
        CancellationToken cancellation,
        IReadOnlyDictionary<string, AiWorkflowOutput> previous,
        int attempt)
    {
        Cancellation = cancellation;
        Previous = previous;
        Attempt = attempt;
    }

    /// <summary>Cancelled on Stop, a new run, or when the workflow unmounts.</summary>
    public CancellationToken Cancellation { get; }

    /// <summary>Outputs of the steps that ran before this step, keyed by step id.</summary>
    public IReadOnlyDictionary<string, AiWorkflowOutput> Previous { get; }

    /// <summary>1 on the first try, 2 after the first Retry, and so on.</summary>
    public int Attempt { get; }
}

/// <summary>
/// Runs one step of an <see cref="AiWorkflow"/> for real and returns its output (or null).
/// Throw an exception to fail the step with the exception message. Return an <see cref="AiWorkflowRouteOutput"/>
/// from a branch step to pick its path.
/// </summary>
public delegate Task<AiWorkflowOutput?> AiWorkflowStepRunner(AiWorkflowStep step, AiWorkflowRunStepContext context);

/// <summary>Event payload when a step is added, removed, or reordered in an <see cref="AiWorkflow"/>.</summary>
public sealed record AiWorkflowStepsChangedEvent(
    IReadOnlyList<AiWorkflowStep> Steps,
    AiWorkflowChangeKind Kind,
    AiWorkflowStep Step);

/// <summary>Event payload when a test run of an <see cref="AiWorkflow"/> passes or stops on a failed step.</summary>
public sealed record AiWorkflowRunCompletedEvent(
    AiWorkflowRunStatus Status,
    TimeSpan Duration,
    IReadOnlyDictionary<string, AiWorkflowOutput> Outputs,
    string? FailedStepId);
