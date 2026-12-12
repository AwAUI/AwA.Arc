using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A flow an <see cref="AiWorkflow"/> shows and test-runs on its own while the app sets no
/// <see cref="AiWorkflow.Steps"/> (1:1 port of <c>TKCode.Arc.AiWorkflowSimulation</c>):
/// a name, a line of context, the steps, and the add-step catalog.
/// Each simulated run plays the steps' <see cref="AiWorkflowStep.Output"/>,
/// <see cref="AiWorkflowStep.EstimatedDuration"/>, and <see cref="AiWorkflowStep.Error"/>.
/// </summary>
public sealed class AiWorkflowSimulation
{
    /// <summary>The flow's name in the header (the card's own <see cref="AiWorkflow.Title"/> wins).</summary>
    public string? Title { get; set; }

    /// <summary>One line of context under the name (the card's own <see cref="AiWorkflow.Description"/> wins).</summary>
    public string? Description { get; set; }

    /// <summary>
    /// The steps, in order; a branch carries its paths and must be the last top-level step.
    /// Adding or removing a step produces a new list and leaves this simulation intact.
    /// </summary>
    public IList<AiWorkflowStep>? Steps { get; set; }

    /// <summary>The add-step menu's entries while this flow is shown (the card's own <see cref="AiWorkflow.Catalog"/> wins).</summary>
    public IList<AiWorkflowCatalogItem>? Catalog { get; set; }

    /// <summary>Creates the default built-in support triage branching workflow simulation (1:1 TKCode.Arc).</summary>
    public static AiWorkflowSimulation CreateDefault() => new()
    {
        Title = "Escalate urgent support email",
        Description = "Runs on every new email to support@example.com",
        Steps = CreateDefaultSteps(),
        Catalog = CreateDefaultCatalog(),
    };

    /// <summary>Creates a simulation whose Create issue step fails on attempt 1 and succeeds on Retry.</summary>
    public static AiWorkflowSimulation CreateFailureScenario()
    {
        var steps = CreateDefaultSteps();
        var branch = steps[2];
        var urgent = branch.Paths[0];
        urgent.Steps[1] = urgent.Steps[1] with
        {
            Error = "Tracker API token expired (401 Unauthorized)",
        };
        return new AiWorkflowSimulation
        {
            Title = "Escalate urgent support email",
            Description = "Simulated failure on Create issue — press Retry to recover",
            Steps = steps,
            Catalog = CreateDefaultCatalog(),
        };
    }

    /// <summary>Returns a fresh copy of the default branching workflow steps.</summary>
    public static List<AiWorkflowStep> CreateDefaultSteps() =>
    [
        new("trigger", AiWorkflowStepKind.Trigger, "New email", "Mail", Duration: "420ms")
        {
            App = AiWorkflowApp.Mail,
            Detail = "support@example.com",
            Activity = "Fetching the latest email",
            EstimatedDuration = TimeSpan.FromMilliseconds(420),
            Output = new AiWorkflowEmailOutput
            {
                From = "Dana Whitfield",
                Address = "dana@contoso.example",
                Subject = "Checkout fails with error 502 since this morning",
                Preview = "Hi team, since about 9:00 every checkout on our store ends in a 502 error. Customers are writing to us and we are losing orders. Can someone look at this today?",
            },
        },
        new("classify", AiWorkflowStepKind.Ai, "Classify urgency & topic", "AI", Duration: "1.2s")
        {
            App = AiWorkflowApp.Ai,
            Detail = "Label urgency and topic",
            Activity = "Reading the email and choosing a label",
            EstimatedDuration = TimeSpan.FromMilliseconds(1240),
            Output = new AiWorkflowLabelOutput
            {
                Label = "Urgent",
                Confidence = 0.94,
                Reason = "Checkout fails for every customer since this morning, which stops orders, and the sender asks for a fix today.",
            },
        },
        new("route", AiWorkflowStepKind.Branch, "Route by label", "Branch", Duration: "180ms")
        {
            App = AiWorkflowApp.Branch,
            Detail = "If the label is Urgent",
            Activity = "Checking the label",
            EstimatedDuration = TimeSpan.FromMilliseconds(180),
            Output = new AiWorkflowRouteOutput { PathId = "urgent", Note = "Label is Urgent" },
            Paths =
            [
                new AiWorkflowBranchPath
                {
                    Id = "urgent",
                    Label = "Urgent",
                    Steps =
                    [
                        new("post", AiWorkflowStepKind.Action, "Post message", "Chat", Duration: "560ms")
                        {
                            App = AiWorkflowApp.Chat,
                            Detail = "#support",
                            Activity = "Posting to #support",
                            EstimatedDuration = TimeSpan.FromMilliseconds(560),
                            Output = new AiWorkflowMessageOutput
                            {
                                Channel = "#support",
                                Author = "Workflow bot",
                                Text = "Urgent: checkout fails with error 502 for every customer since 9:00. Dana Whitfield (Contoso) is waiting for an update.",
                            },
                        },
                        new("issue", AiWorkflowStepKind.Action, "Create issue", "Tracker", Duration: "700ms")
                        {
                            App = AiWorkflowApp.Tracker,
                            Detail = "Support team",
                            Activity = "Creating the issue",
                            EstimatedDuration = TimeSpan.FromMilliseconds(700),
                            Output = new AiWorkflowRecordOutput
                            {
                                Id = "SUP-1042",
                                Title = "Checkout fails with error 502",
                                Meta = "Urgent, assigned to On call",
                            },
                        },
                    ],
                },
                new AiWorkflowBranchPath
                {
                    Id = "other",
                    Label = "Everything else",
                    Steps =
                    [
                        new("draft", AiWorkflowStepKind.Ai, "Draft a reply", "AI", Duration: "980ms")
                        {
                            App = AiWorkflowApp.Ai,
                            Detail = "Support reply",
                            Activity = "Writing a reply",
                            EstimatedDuration = TimeSpan.FromMilliseconds(980),
                            Output = new AiWorkflowTextOutput
                            {
                                Text = "Thanks for writing in. We have your message and someone from the team will get back to you within one business day.",
                            },
                        },
                        new("ticket", AiWorkflowStepKind.Action, "Open ticket", "Help desk", Duration: "520ms")
                        {
                            App = AiWorkflowApp.Helpdesk,
                            Detail = "Normal priority",
                            Activity = "Opening the ticket",
                            EstimatedDuration = TimeSpan.FromMilliseconds(520),
                            Output = new AiWorkflowRecordOutput
                            {
                                Id = "#4821",
                                Title = "Question from Dana Whitfield",
                                Meta = "Normal priority",
                            },
                        },
                    ],
                },
            ],
        },
    ];

    /// <summary>Returns a fresh copy of the default add-step catalog (4 triggers, 3 AI steps, 6 actions, 1 branch).</summary>
    public static List<AiWorkflowCatalogItem> CreateDefaultCatalog() =>
    [
        new()
        {
            Kind = AiWorkflowStepKind.Trigger,
            App = AiWorkflowApp.Mail,
            Title = "New email",
            Detail = "support@example.com",
            Activity = "Fetching the latest email",
            Duration = TimeSpan.FromMilliseconds(420),
            Output = new AiWorkflowEmailOutput
            {
                From = "Dana Whitfield",
                Address = "dana@contoso.example",
                Subject = "Checkout fails with error 502 since this morning",
                Preview = "Hi team, since about 9:00 every checkout on our store ends in a 502 error.",
            },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Trigger,
            App = AiWorkflowApp.Schedule,
            Title = "On a schedule",
            Detail = "Weekdays at 9:00",
            Activity = "Waiting for 9:00",
            Duration = TimeSpan.FromMilliseconds(300),
            Output = new AiWorkflowTextOutput { Text = "Started at 9:00 on Monday." },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Trigger,
            App = AiWorkflowApp.Payments,
            Title = "Payment failed",
            Detail = "Any customer",
            Activity = "Fetching the latest event",
            Duration = TimeSpan.FromMilliseconds(380),
            Output = new AiWorkflowRecordOutput { Id = "evt_8f2k", Title = "Card declined for Fabrikam", Meta = "Sample amount 120.00" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Trigger,
            App = AiWorkflowApp.Webhook,
            Title = "Webhook received",
            Detail = "POST /hooks/support",
            Activity = "Waiting for a request",
            Duration = TimeSpan.FromMilliseconds(260),
            Output = new AiWorkflowTextOutput { Text = "{ \"type\": \"ticket.created\", \"id\": 4821 }" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Ai,
            App = AiWorkflowApp.Ai,
            Title = "Draft customer acknowledgement",
            Detail = "Support queue",
            Activity = "Drafting acknowledgement",
            Duration = TimeSpan.FromMilliseconds(520),
            Output = new AiWorkflowTextOutput
            {
                Text = "We received your checkout 502 incident report and paged our payments engineering on-call team. Expect an update within 15 minutes.",
            },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Ai,
            App = AiWorkflowApp.Ai,
            Title = "Summarize thread",
            Detail = "Three bullet points",
            Activity = "Summarizing",
            Duration = TimeSpan.FromMilliseconds(1100),
            Output = new AiWorkflowTextOutput
            {
                Text = "Checkout fails with a 502 for every customer. It started around 9:00. The sender asks for a fix today.",
            },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Ai,
            App = AiWorkflowApp.Ai,
            Title = "Extract fields",
            Detail = "Order number, company",
            Activity = "Extracting fields",
            Duration = TimeSpan.FromMilliseconds(860),
            Output = new AiWorkflowRecordOutput { Id = "fields", Title = "Company: Contoso, order: none given", Meta = "2 of 2 fields found" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Chat,
            Title = "Post message",
            Detail = "#support",
            Activity = "Posting to #support",
            Duration = TimeSpan.FromMilliseconds(560),
            Output = new AiWorkflowMessageOutput
            {
                Channel = "#support",
                Author = "Workflow bot",
                Text = "New email from Dana Whitfield: checkout fails with error 502.",
            },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Tracker,
            Title = "Create issue",
            Detail = "Support team",
            Activity = "Creating the issue",
            Duration = TimeSpan.FromMilliseconds(700),
            Output = new AiWorkflowRecordOutput { Id = "SUP-1043", Title = "Checkout fails with error 502", Meta = "Assigned to On call" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Docs,
            Title = "Create page",
            Detail = "Incident notes",
            Activity = "Creating the page",
            Duration = TimeSpan.FromMilliseconds(640),
            Output = new AiWorkflowRecordOutput { Id = "Incident notes", Title = "Checkout 502, morning of the incident", Meta = "In Support / Incidents" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Sheets,
            Title = "Add row",
            Detail = "Escalations log",
            Activity = "Adding a row",
            Duration = TimeSpan.FromMilliseconds(480),
            Output = new AiWorkflowRecordOutput { Id = "Row 128", Title = "Contoso, Urgent, checkout", Meta = "Escalations log" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Crm,
            Title = "Update contact",
            Detail = "Add a note",
            Activity = "Updating Dana Whitfield",
            Duration = TimeSpan.FromMilliseconds(520),
            Output = new AiWorkflowRecordOutput { Id = "Dana Whitfield", Title = "Note added: checkout incident", Meta = "Contoso" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Action,
            App = AiWorkflowApp.Repo,
            Title = "Open issue",
            Detail = "web-store",
            Activity = "Opening the issue",
            Duration = TimeSpan.FromMilliseconds(620),
            Output = new AiWorkflowRecordOutput { Id = "#982", Title = "502 on checkout", Meta = "web-store" },
        },
        new()
        {
            Kind = AiWorkflowStepKind.Branch,
            App = AiWorkflowApp.Branch,
            Title = "Branch",
            Detail = "Split by a condition",
            Activity = "Checking the condition",
            Duration = TimeSpan.FromMilliseconds(180),
            Output = new AiWorkflowRouteOutput { PathId = "yes", Note = "Condition met" },
            Paths =
            [
                new AiWorkflowBranchPath { Id = "yes", Label = "Yes" },
                new AiWorkflowBranchPath { Id = "no", Label = "No" },
            ],
        },
    ];
}
