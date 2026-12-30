using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Kind of work represented by an <see cref="AgentTimelineSpan"/>.</summary>
public enum AgentTimelineSpanKind
{
    /// <summary>The model is reasoning or writing: a tint of the agent's color.</summary>
    Thinking,

    /// <summary>A tool call: the agent's solid color.</summary>
    Tool,

    /// <summary>Blocked on other agents: hatched, and left out of the parallel speedup.</summary>
    Waiting,
}

/// <summary>Completion outcome of an <see cref="AgentTimelineSpan"/>.</summary>
public enum AgentTimelineSpanStatus
{
    /// <summary>It ended normally.</summary>
    Ok,

    /// <summary>It failed (a tool call that errored or timed out): a cross and a Failed note once it ends.</summary>
    Failed,
}

/// <summary>Playback phase of <see cref="AgentTimeline"/>, shown as the word in its status line.</summary>
public enum AgentTimelinePhase
{
    /// <summary>Paused at the start of the run.</summary>
    Ready,

    /// <summary>The replay is playing.</summary>
    Running,

    /// <summary>Paused part way through the run.</summary>
    Paused,

    /// <summary>At the end of the run: the status line shows the summary.</summary>
    Finished,

    /// <summary>Following a run in progress (<see cref="AgentTimeline.IsLive"/>).</summary>
    Live,
}

/// <summary>A playback action a user took on an <see cref="AgentTimeline"/>.</summary>
public enum AgentTimelinePlaybackAction
{
    /// <summary>Play (or resume, or replay from the end).</summary>
    Play,

    /// <summary>Pause.</summary>
    Pause,

    /// <summary>Start over from zero and play.</summary>
    Restart,

    /// <summary>Move to a time on the axis (dragging, clicking or a scrubber key); the replay pauses.</summary>
    Seek,

    /// <summary>A new playback speed.</summary>
    Speed,
}

/// <summary>One orchestrated agent row inside <see cref="AgentTimeline"/>.</summary>
public sealed record AgentTimelineAgent(
    string Id,
    string Name,
    string Model = "",
    Color? Color = null)
{
    /// <summary>What the agent is for, in a few words; read by screen readers with the row's spans. Optional.</summary>
    public string? Role { get; init; }

    /// <summary>A blended price in US dollars per million tokens, used for cost calculation; null leaves its tokens out of cost.</summary>
    public double? Price { get; init; }

    /// <summary>Optional 24x24 stroked SVG mark shown next to <see cref="Model"/>; defaults to <see cref="ArcIcons.Sparkles"/>.</summary>
    public SvgDocument? ModelMark { get; init; }

    /// <summary>Optional tint color for <see cref="ModelMark"/>; defaults to theme secondary ink.</summary>
    public Color? ModelMarkColor { get; init; }

    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>
/// One timed activity span on an agent row inside <see cref="AgentTimeline"/>: thinking, a tool call, or waiting,
/// from <see cref="Start"/> to <see cref="End"/> in seconds from the start of the run.
/// Set <see cref="End"/> to <see cref="double.NaN"/> (or use <see cref="Open"/>) for an open span that grows to
/// current time in a live run.
/// </summary>
public sealed record AgentTimelineSpan(
    string Id,
    string AgentId,
    string Label,
    AgentTimelineSpanKind Kind,
    double Start,
    double End,
    int Tokens = 0,
    AgentTimelineSpanStatus Status = AgentTimelineSpanStatus.Ok,
    string? Detail = null)
{
    /// <summary>The tool's name for a tool call (e.g. "Web search"); shown with <see cref="ToolMark"/> in the inspector card.</summary>
    public string? Tool { get; init; }

    /// <summary>The tool's 24x24 stroked SVG mark. Null uses <see cref="ArcIcons.Wrench"/>.</summary>
    public SvgDocument? ToolMark { get; init; }

    /// <summary>Explicit cost in US dollars for this span; null computes cost from <see cref="Tokens"/> and the agent's <see cref="AgentTimelineAgent.Price"/>.</summary>
    public double? Cost { get; init; }

    /// <summary>True for the call that retried a failed one: shows a retry icon once it ends.</summary>
    public bool IsRetry { get; init; }

    /// <summary>True while the span has no finite end yet (grows to current time in live mode).</summary>
    public bool IsOpen => !double.IsFinite(End);

    /// <summary>Creates an open (in-progress) span for live streaming (<see cref="End"/> is <see cref="double.NaN"/>).</summary>
    public static AgentTimelineSpan Open(
        string id,
        string agentId,
        string label,
        AgentTimelineSpanKind kind,
        double start,
        int tokens = 0,
        AgentTimelineSpanStatus status = AgentTimelineSpanStatus.Ok,
        string? detail = null,
        string? tool = null,
        SvgDocument? toolMark = null,
        double? cost = null,
        bool isRetry = false)
        => new(id, agentId, label, kind, start, double.NaN, tokens, status, detail)
        {
            Tool = tool,
            ToolMark = toolMark,
            Cost = cost,
            IsRetry = isRetry,
        };

    /// <inheritdoc />
    public override string ToString() => Label;
}

/// <summary>
/// Directed handoff connector between two agents (or two spans, for backward compatibility) at a moment of the run.
/// Drawn as a thin elbow connector with a 7 px corner and a port dot where it meets the upper row.
/// </summary>
public sealed record AgentTimelineHandoff(
    string FromSpanId,
    string ToSpanId,
    double At,
    string? Label = null)
{
    /// <summary>Alias for <see cref="FromSpanId"/> when referencing an agent ID directly (TKCode.Arc style).</summary>
    public string From => FromSpanId;

    /// <summary>Alias for <see cref="ToSpanId"/> when referencing an agent ID directly (TKCode.Arc style).</summary>
    public string To => ToSpanId;

    /// <inheritdoc />
    public override string ToString() => $"{FromSpanId} -> {ToSpanId} @ {At:0.##}s";
}

/// <summary>The totals of a run, as the finished status line and closing announcement show them.</summary>
/// <param name="AgentCount">The number of agents (rows).</param>
/// <param name="Duration">The wall time of the run in seconds.</param>
/// <param name="Speedup">The time agents spent thinking and calling tools, divided by wall time (waiting does not count).</param>
/// <param name="Tokens">All tokens of the run.</param>
/// <param name="Cost">The cost in US dollars.</param>
public readonly record struct AgentTimelineSummary(int AgentCount, double Duration, double Speedup, long Tokens, double Cost);

/// <summary>Payload raised by <see cref="AgentTimeline.OnPlaybackChanged"/>.</summary>
/// <param name="Action">The playback action performed.</param>
/// <param name="Time">The replay time in seconds after the action.</param>
/// <param name="Speed">The playback speed after the action.</param>
public readonly record struct AgentTimelinePlaybackEvent(AgentTimelinePlaybackAction Action, double Time, double Speed);

/// <summary>
/// One orchestrated run for an <see cref="AgentTimeline"/>: its agents (rows, orchestrator first), their spans,
/// and handoffs between them. Call mutation helpers or <see cref="NotifyChanged"/> to push live updates to any
/// attached <see cref="AgentTimeline"/>.
/// </summary>
public sealed class AgentTimelineRun
{
    internal bool IsSimulatedStream { get; init; }

    /// <summary>An empty run with zero agents, spans, and handoffs.</summary>
    public static AgentTimelineRun Empty { get; } = new();

    /// <summary>The heading; <see cref="AgentTimeline.Title"/> wins when explicitly set.</summary>
    public string? Title { get; set; }

    /// <summary>The agents, one row each, in order; the first one is the orchestrator.</summary>
    public List<AgentTimelineAgent> Agents { get; } = [];

    /// <summary>What each agent did and when. Order does not matter.</summary>
    public List<AgentTimelineSpan> Spans { get; } = [];

    /// <summary>Work handed between agents.</summary>
    public List<AgentTimelineHandoff> Handoffs { get; } = [];

    /// <summary>The length of the run in seconds; null uses the last span end or handoff.</summary>
    public double? Duration { get; set; }

    /// <summary>When the run started (wall clock); a live timeline counts time from it. Null counts from when live mode starts.</summary>
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>Raised when spans, handoffs, or agents change during a live run.</summary>
    public event Action? Changed;

    /// <summary>Appends a span and notifies attached timelines.</summary>
    public void AddSpan(AgentTimelineSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        Spans.Add(span);
        Changed?.Invoke();
    }

    /// <summary>Closes an open span by ID (setting its <see cref="AgentTimelineSpan.End"/>) and notifies attached timelines.</summary>
    public bool CloseSpan(string spanId, double end)
    {
        for (int i = 0; i < Spans.Count; i++)
        {
            if (string.Equals(Spans[i].Id, spanId, StringComparison.Ordinal))
            {
                Spans[i] = Spans[i] with { End = end };
                Changed?.Invoke();
                return true;
            }
        }
        return false;
    }

    /// <summary>Appends a handoff and notifies attached timelines.</summary>
    public void AddHandoff(AgentTimelineHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        Handoffs.Add(handoff);
        Changed?.Invoke();
    }

    /// <summary>Manually signals attached timelines to rebuild from mutated lists.</summary>
    public void NotifyChanged() => Changed?.Invoke();

    /// <summary>
    /// The canonical 1:1 official Arc sample run, "Signup emails bouncing since Mar 3":
    /// 5 agents, 30 spans (including a failed log scan and its retry), 8 handoffs;
    /// 26.8 s, 49,920 tokens, $0.15, 1.5x parallel speedup.
    /// </summary>
    public static AgentTimelineRun CreateIncidentRun()
    {
        const string lead = "lead";
        const string status = "status";
        const string config = "config";
        const string logs = "logs";
        const string scribe = "scribe";

        var run = new AgentTimelineRun { Title = "Signup emails bouncing since Mar 3" };
        run.Agents.Add(new AgentTimelineAgent(lead, "Coordinator", "Nimbus Pro 3")
        {
            Price = 8.0,
            Role = "Plans the checks and writes the answer",
            ModelMark = ArcIcons.Sparkles,
        });
        run.Agents.Add(new AgentTimelineAgent(status, "Status watcher", "Vela 4 Swift")
        {
            Price = 2.6,
            Role = "Checks outside services",
            ModelMark = ArcIcons.Zap,
        });
        run.Agents.Add(new AgentTimelineAgent(config, "Config auditor", "Nimbus Core 3")
        {
            Price = 2.5,
            Role = "Reads configuration history",
            ModelMark = ArcIcons.Sparkles,
        });
        run.Agents.Add(new AgentTimelineAgent(logs, "Log reader", "Nimbus Lite 3")
        {
            Price = 0.8,
            Role = "Queries the mail logs",
            ModelMark = ArcIcons.Sparkles,
        });
        run.Agents.Add(new AgentTimelineAgent(scribe, "Scribe", "Orion Flash 2")
        {
            Price = 0.6,
            Role = "Writes the incident note",
            ModelMark = ArcIcons.Star,
        });

        var web = ArcIcons.Globe;
        var repo = ArcIcons.GitBranch;
        var mail = ArcIcons.Database;
        var wiki = ArcIcons.BookOpen;
        int nextId = 1;

        void Think(string agent, double start, double end, string label, int tokens)
            => run.Spans.Add(new AgentTimelineSpan($"sp-{nextId++}", agent, label, AgentTimelineSpanKind.Thinking, start, end, tokens));

        void Wait(string agent, double start, double end, string label)
            => run.Spans.Add(new AgentTimelineSpan($"sp-{nextId++}", agent, label, AgentTimelineSpanKind.Waiting, start, end, 0));

        void Tool(string agent, double start, double end, string label, string tool, SvgDocument mark, int tokens,
            AgentTimelineSpanStatus st = AgentTimelineSpanStatus.Ok, bool isRetry = false, string? detail = null)
            => run.Spans.Add(new AgentTimelineSpan($"sp-{nextId++}", agent, label, AgentTimelineSpanKind.Tool, start, end, tokens, st, detail)
            {
                Tool = tool,
                ToolMark = mark,
                IsRetry = isRetry,
            });

        Think(lead, 0.0, 2.1, "Planned three parallel checks", 2050);
        Wait(lead, 2.1, 14.9, "Waiting on logs, config and status");
        Think(lead, 14.9, 17.0, "Combined the reports: the SPF edit is the cause", 4120);
        Wait(lead, 17.0, 23.4, "Waiting on the scribe");
        Think(lead, 23.4, 25.5, "Edited the note for clarity", 2980);
        Tool(lead, 25.5, 26.8, "Filed the note in the team wiki", "Wiki", wiki, 240);

        Think(status, 3.6, 4.2, "Made a list of external suspects", 520);
        Tool(status, 4.2, 5.8, "Checked the mail provider status page", "Web search", web, 3600);
        Think(status, 5.8, 6.4, "Moved on to blocklists", 590);
        Tool(status, 6.4, 7.9, "Searched blocklist reports for our domain", "Web search", web, 4210);
        Think(status, 7.9, 9.3, "Provider looks healthy", 1240);

        Think(config, 3.0, 3.6, "Chose which configs to read", 640);
        Tool(config, 3.6, 4.9, "Found 6 mail config commits this month", "Repo", repo, 2300);
        Think(config, 4.9, 5.6, "Picked the two DNS edits", 910);
        Tool(config, 5.6, 7.7, "Compared the SPF record before and after", "Repo", repo, 6400);
        Think(config, 7.7, 8.6, "Found a missing include for the mail relay", 1380);
        Tool(config, 8.6, 9.9, "Found when the edit went live", "Repo", repo, 1690);
        Think(config, 9.9, 12.3, "Summarized the SPF edit and its timing", 2150);

        Think(logs, 2.4, 3.1, "Drafted a March bounce query", 560);
        Tool(logs, 3.1, 5.2, "Bounce scan took too long", "Mail logs", mail, 430,
            AgentTimelineSpanStatus.Failed, detail: "Full scan of mail events ran past the time limit");
        Think(logs, 5.2, 5.8, "Narrowed the query to hard bounces", 400);
        Tool(logs, 5.8, 7.4, "Second try: hard bounces per domain", "Mail logs", mail, 2050,
            isRetry: true, detail: "Worked once the query was narrowed");
        Think(logs, 7.4, 8.4, "Saw bounces from one sender domain only", 700);
        Tool(logs, 8.4, 10.0, "Grouped bounce codes for that domain", "Mail logs", mail, 2280);
        Think(logs, 10.0, 11.9, "Matched the bounces to SPF failures", 880);
        Tool(logs, 11.9, 13.2, "2,316 signups affected", "Mail logs", mail, 1090);
        Think(logs, 13.2, 14.6, "Wrote the log summary", 660);

        Think(scribe, 17.3, 18.1, "Read the coordinator's brief", 1780);
        Tool(scribe, 18.1, 19.0, "Fetched the SPF edit's commit message", "Repo", repo, 1050);
        Think(scribe, 19.0, 23.1, "Wrote a 380-word incident note", 3020);

        // Dispatches go to deepest row first and results come back from top, so verticals cross idle rows.
        run.Handoffs.Add(new AgentTimelineHandoff(lead, logs, 2.1, "Bounce counts by day for March"));
        run.Handoffs.Add(new AgentTimelineHandoff(lead, config, 2.7, "Mail config changes since Mar 1"));
        run.Handoffs.Add(new AgentTimelineHandoff(lead, status, 3.3, "Is the mail provider down?"));
        run.Handoffs.Add(new AgentTimelineHandoff(status, lead, 9.6, "Provider status green all week"));
        run.Handoffs.Add(new AgentTimelineHandoff(config, lead, 12.6, "SPF edit on Mar 2 dropped the relay"));
        run.Handoffs.Add(new AgentTimelineHandoff(logs, lead, 14.9, "One sender domain, 2,316 signups hit"));
        run.Handoffs.Add(new AgentTimelineHandoff(lead, scribe, 17.0, "Write up the incident"));
        run.Handoffs.Add(new AgentTimelineHandoff(scribe, lead, 23.4, "Note drafted, please review"));
        return run;
    }

    /// <summary>
    /// A compact finished run, "Monthly refund summary": 2 agents, 4 spans, 2 handoffs, 5.8 s.
    /// </summary>
    public static AgentTimelineRun CreateRefundRun()
    {
        var run = new AgentTimelineRun { Title = "Monthly refund summary" };
        run.Agents.Add(new AgentTimelineAgent("planner", "Planner", "Nimbus Pro 3")
        {
            Price = 8.0,
            ModelMark = ArcIcons.Sparkles,
        });
        run.Agents.Add(new AgentTimelineAgent("clerk", "Data clerk", "Nimbus Lite 3")
        {
            Price = 0.2,
            ModelMark = ArcIcons.Sparkles,
        });
        run.Spans.Add(new AgentTimelineSpan("rf-1", "planner", "Outlined the summary", AgentTimelineSpanKind.Thinking, 0.0, 1.2, 1100));
        run.Spans.Add(new AgentTimelineSpan("rf-2", "planner", "Waiting on the data clerk", AgentTimelineSpanKind.Waiting, 1.2, 5.8, 0));
        run.Spans.Add(new AgentTimelineSpan("rf-3", "clerk", "Exported last month's refunds", AgentTimelineSpanKind.Tool, 1.5, 3.9, 2200)
        {
            Tool = "Ledger",
            ToolMark = ArcIcons.Database,
        });
        run.Spans.Add(new AgentTimelineSpan("rf-4", "clerk", "Ranked the refund reasons", AgentTimelineSpanKind.Thinking, 3.9, 5.5, 800));
        run.Handoffs.Add(new AgentTimelineHandoff("planner", "clerk", 1.2, "Which refund reasons grew?"));
        run.Handoffs.Add(new AgentTimelineHandoff("clerk", "planner", 5.8, "Damaged items lead the refunds"));
        return run;
    }
}
