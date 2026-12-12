using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A connected app a <see cref="StarterPrompt"/> uses, such as a mail, code, docs, issues, or calendar integration.
/// Its mark shows in a tinted square on the card and its name reads beside it and in the card's accessible name.
/// </summary>
public sealed class StarterPromptApp
{
    /// <summary>Creates an app with no name and no mark; set both.</summary>
    public StarterPromptApp()
    {
    }

    /// <summary>Creates an app with a name and an optional 24×24 stroked mark (null shows the first letter of <paramref name="name"/>).</summary>
    public StarterPromptApp(string name, SvgDocument? mark = null)
    {
        Name = name ?? string.Empty;
        Mark = mark;
    }

    /// <summary>The app's name as people know it ("Mail"); shown on the card and read by screen readers.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The app's mark: a 24×24 stroked glyph drawn in a tinted square. Null shows the first letter of the name.</summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>A mail integration (Lucide <c>mail</c>).</summary>
    public static StarterPromptApp Mail { get; } = new("Mail", ArcIcons.Mail);

    /// <summary>A code repository integration (Lucide <c>git-branch</c>).</summary>
    public static StarterPromptApp Repository { get; } = new("Repository", ArcIcons.GitBranch);

    /// <summary>A documents and wiki integration (Lucide <c>file-text</c>).</summary>
    public static StarterPromptApp Docs { get; } = new("Docs", ArcIcons.FileText);

    /// <summary>An issue tracker integration (Lucide <c>circle-dot</c>).</summary>
    public static StarterPromptApp Issues { get; } = new("Issues", ArcIcons.CircleDot);

    /// <summary>A calendar integration (Lucide <c>calendar</c>).</summary>
    public static StarterPromptApp Calendar { get; } = new("Calendar", ArcIcons.Calendar);

    /// <summary>Resolves a preset or custom <see cref="StarterPromptApp"/> from a legacy <see cref="StarterPrompt.AppName"/> string.</summary>
    public static StarterPromptApp? FromName(string? appName)
    {
        if (string.IsNullOrWhiteSpace(appName)) return null;
        return appName.Trim() switch
        {
            var s when string.Equals(s, "Mail", StringComparison.OrdinalIgnoreCase) => Mail,
            var s when string.Equals(s, "Repository", StringComparison.OrdinalIgnoreCase) => Repository,
            var s when string.Equals(s, "Docs", StringComparison.OrdinalIgnoreCase) => Docs,
            var s when string.Equals(s, "Issues", StringComparison.OrdinalIgnoreCase) => Issues,
            var s when string.Equals(s, "Calendar", StringComparison.OrdinalIgnoreCase) => Calendar,
            var s => new StarterPromptApp(s, null),
        };
    }
}

/// <summary>Category filter tab for <see cref="StarterPrompts"/>.</summary>
public sealed record StarterPromptCategory(string Id, string Label, SvgDocument? Icon = null)
{
    /// <summary>Backward-compatible 2-argument constructor.</summary>
    public StarterPromptCategory(string id, string label) : this(id, label, null)
    {
    }
}

/// <summary>
/// One suggested starter prompt card inside <see cref="StarterPrompts"/>:
/// a short verb-first <see cref="Title"/>, an optional quiet <see cref="Description"/>,
/// and the full <see cref="Prompt"/> that is placed in the composer when the card is picked.
/// </summary>
public sealed record StarterPrompt(
    string Id,
    string Category,
    string Title,
    string Prompt,
    string? Description = null,
    string? AppName = null,
    StarterPromptApp? App = null)
{
    /// <summary>Parameterless constructor for object-initializer usage.</summary>
    public StarterPrompt() : this(string.Empty, string.Empty, string.Empty, string.Empty)
    {
    }

    /// <summary>Resolves the connected app from <see cref="App"/> or legacy <see cref="AppName"/>.</summary>
    internal StarterPromptApp? ResolveApp() => App ?? StarterPromptApp.FromName(AppName);
}

/// <summary>Where the composer of a <see cref="StarterPrompts"/> is with its message.</summary>
public enum StarterPromptsSendStatus
{
    /// <summary>Nothing is being sent.</summary>
    Idle,

    /// <summary>The message is on its way; the send button is Stop and Escape stops it.</summary>
    Sending,

    /// <summary>The message was sent: a check and "Sent", and the composer is empty again.</summary>
    Sent,

    /// <summary>The person stopped the send; the text is kept.</summary>
    Stopped,

    /// <summary>The send failed: an alert icon, the message and Retry; the text is kept.</summary>
    Failed,
}

/// <summary>
/// Context passed to <see cref="StarterPrompts.OnSubmitAsync"/> when the composer submits a message.
/// Assign <see cref="Sending"/> to attach a real async task honoring <see cref="CancellationToken"/>;
/// leave <see cref="Sending"/> null to simulate the send.
/// </summary>
public sealed class StarterPromptsSubmitContext
{
    public StarterPromptsSubmitContext(string message, StarterPrompt? prompt, CancellationToken cancellationToken)
    {
        Message = message;
        Prompt = prompt;
        CancellationToken = cancellationToken;
    }

    /// <summary>The composer's trimmed message text.</summary>
    public string Message { get; }

    /// <summary>The starter prompt the message came from, or null when written manually.</summary>
    public StarterPrompt? Prompt { get; }

    /// <summary>Cancelled when the person presses Stop or Escape, or when the control unmounts.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>The in-flight send task. Throw from it to enter <see cref="StarterPromptsSendStatus.Failed"/>; leave null to simulate.</summary>
    public Task? Sending { get; set; }
}

/// <summary>Built-in starter catalogs and category presets matching the official Arc StarterPrompts reference.</summary>
public static class StarterPromptsPresets
{
    /// <summary>Four canonical categories (Write, Code, Analyze, Plan) with Lucide icons.</summary>
    public static IReadOnlyList<StarterPromptCategory> DefaultCategories { get; } =
    [
        new("write", "Write", ArcIcons.PenLine),
        new("code", "Code", ArcIcons.Code),
        new("analyze", "Analyze", ArcIcons.ChartBar),
        new("plan", "Plan", ArcIcons.ListTodo),
    ];

    /// <summary>
    /// Full 24-starter reference catalog across Write, Code, Analyze, and Plan (6 starters each),
    /// matching the official <c>TKCode.Arc.StarterPrompts</c> showcase fixture.
    /// </summary>
    public static IReadOnlyList<StarterPrompt> DefaultPrompts { get; } =
    [
        // Write (6)
        new("launch-email", "write", "Draft the launch email",
            "Draft a launch email for the 1,200 customers in the beta list. Lead with the two features they asked for most, keep it under 150 words and end with one clear call to action.",
            "For the 1,200 beta customers", "Mail", StarterPromptApp.Mail),
        new("tighten-post", "write", "Tighten this blog post",
            "Edit the blog post I paste next so it reads in about 4 minutes. Keep my voice, cut repetition, and list the three biggest changes you made.",
            "Cut it to a 4 minute read"),
        new("reply-threads", "write", "Answer the open threads",
            "Draft replies to the 6 open customer threads in my inbox. Match each sender's tone, answer the question they asked first, and flag any that need a refund decision.",
            "6 customer emails waiting", "Mail", StarterPromptApp.Mail),
        new("release-notes", "write", "Write the release notes",
            "Write release notes from the changes merged last week. Group them into New, Improved and Fixed, use plain words, and leave out internal refactors.",
            "From last week's merged changes", "Repository", StarterPromptApp.Repository),
        new("team-update", "write", "Write the weekly update",
            "Turn this week's project notes into a team update with three sections: wins, risks and asks. Keep each item to one sentence.",
            "Wins, risks and asks", "Docs", StarterPromptApp.Docs),
        new("job-post", "write", "Draft a job post",
            "Draft a job post for a senior product designer on a small, remote team. Describe the work in the first 90 days, the must-haves and what we offer, without buzzwords.",
            "Senior product designer"),

        // Code (6)
        new("review-pr", "code", "Review my open pull request",
            "Review my open pull request. Point out bugs, missing tests and unclear names first, then smaller style notes, each with the file and line.",
            "Find bugs before review", "Repository", StarterPromptApp.Repository),
        new("explain-code", "code", "Explain this function",
            "Explain the function I paste next line by line in plain words, then describe one input that would make it fail.",
            "Line by line, in plain words"),
        new("write-tests", "code", "Write tests for the parser",
            "Write unit tests for the date parser I paste next. Cover empty input, time zones, leap days and invalid formats, and name each test after the behavior it checks.",
            "Cover the edge cases"),
        new("fix-issue", "code", "Fix the top bug",
            "Look at the oldest open crash report in the tracker, explain the likely cause, and propose a minimal fix with a test that reproduces it.",
            "The oldest open crash report", "Issues", StarterPromptApp.Issues),
        new("sql-query", "code", "Write a SQL query",
            "Write a SQL query for weekly active users by plan for the last 12 weeks, from an events table with user_id, plan and created_at. Explain any assumptions.",
            "Weekly active users by plan"),
        new("refactor", "code", "Refactor a long component",
            "Refactor the component I paste next into smaller pieces without changing what it renders. Show the new files and explain why each split helps.",
            "Split it without changing behavior"),

        // Analyze (6)
        new("churn", "analyze", "Find why customers churned",
            "Read last quarter's exit survey answers and group the reasons customers left into five themes, with a count and one representative quote for each.",
            "From last quarter's exit survey", "Docs", StarterPromptApp.Docs),
        new("metrics", "analyze", "Summarize this week's metrics",
            "Summarize this week's product metrics I paste next: what moved more than 5%, the likely reason, and one question worth asking the team.",
            "What moved and why"),
        new("compare-plans", "analyze", "Compare our pricing plans",
            "Compare our three pricing plans against the usage data I paste next. Which limits do customers hit first, and which plan looks underpriced?",
            "Against what customers use"),
        new("bug-trends", "analyze", "Spot trends in bug reports",
            "Look at the bug reports filed in the last 30 days and tell me which areas of the product get the most reports, and whether any of them is getting worse.",
            "The last 30 days", "Issues", StarterPromptApp.Issues),
        new("survey", "analyze", "Read the survey results",
            "Analyze the 412 survey answers I paste next. Give me the three strongest findings, any surprising splits by plan, and what we should not conclude from it.",
            "412 answers, sample data"),
        new("meeting-load", "analyze", "Audit my meeting load",
            "Look at my calendar for the last two weeks and show how my time split between meetings, focus time and one-on-ones, and which recurring meetings I could drop.",
            "Where the week went", "Calendar", StarterPromptApp.Calendar),

        // Plan (6)
        new("plan-week", "plan", "Plan my week",
            "Plan my week around the Thursday deadline. Block focus time for the proposal, keep my recurring meetings, and leave Friday afternoon free.",
            "Around the Thursday deadline", "Calendar", StarterPromptApp.Calendar),
        new("roadmap", "plan", "Draft a Q1 roadmap",
            "Draft a Q1 roadmap with three themes and two bets under each, with the problem, the expected outcome and a rough size for every bet.",
            "Three themes, six bets", "Docs", StarterPromptApp.Docs),
        new("launch-plan", "plan", "Plan the launch",
            "Plan a two week launch for the new reporting feature as a checklist of issues: owners, due dates, and what blocks what.",
            "Two weeks, step by step", "Issues", StarterPromptApp.Issues),
        new("offsite", "plan", "Plan a team offsite",
            "Plan a two day offsite for eight people. Suggest an agenda that mixes planning and downtime, and list what to book three weeks ahead.",
            "Eight people, two days"),
        new("onboarding", "plan", "Plan a new hire's first week",
            "Plan the first week for an engineer starting Monday: meetings to set up, the codebase tour, a first small task and who to pair with each day.",
            "An engineer starting Monday", "Calendar", StarterPromptApp.Calendar),
        new("migration", "plan", "Break down the migration",
            "Break the database migration into small steps we can ship one at a time, each with a rollback plan and a check that it worked.",
            "Into small, safe steps", "Repository", StarterPromptApp.Repository),
    ];

    /// <summary>Compact 6-starter engineering preset.</summary>
    public static IReadOnlyList<StarterPrompt> CompactEngineeringPrompts { get; } =
    [
        new("p-1", "write", "Draft release notes",
            "Draft concise release notes highlighting streaming improvements and zero-allocation path drawing.",
            "Summarize shipped PRs into a crisp changelog", "Docs", StarterPromptApp.Docs),
        new("p-2", "code", "Audit async cancellation",
            "Inspect our HTTP client pipeline for missing CancellationToken propagation and suggest minimal fixes.",
            "Find uncancelled tasks and dangling timers", "Repository", StarterPromptApp.Repository),
        new("p-3", "analyze", "Compare Q3 latency cohorts",
            "Break down p50, p95, and p99 edge latencies by region and call out the top two regressions.",
            "Spot regional anomalies in edge telemetry", "Telemetry"),
        new("p-4", "write", "Reply to enterprise inquiry",
            "Write a warm, direct reply answering security compliance questions and offering a 20-minute walkthrough.",
            "Answer SOC 2 and deployment questions", "Mail", StarterPromptApp.Mail),
        new("p-5", "code", "Generate unit test matrix",
            "Generate xUnit v3 test cases covering boundary inputs, null states, and reduced-motion fallbacks.",
            "Cover edge cases and invariant formatting", "Repository", StarterPromptApp.Repository),
        new("p-6", "analyze", "Synthesize user interviews",
            "Cluster the last 8 onboarding call transcripts into top friction themes with direct quotes.",
            "Extract recurring onboarding blockers", "Docs", StarterPromptApp.Docs),
    ];

    internal static SvgDocument FallbackCategoryIcon(string? category) => (category ?? string.Empty).ToLowerInvariant() switch
    {
        "write" => ArcIcons.PenLine,
        "code" => ArcIcons.Code,
        "analyze" => ArcIcons.ChartBar,
        "plan" => ArcIcons.ListTodo,
        _ => ArcIcons.Sparkles,
    };
}
