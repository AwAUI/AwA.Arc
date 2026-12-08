using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Live single agent execution trace with goal header, expandable thinking/tool steps, touched files, telemetry counters, and Stop/Retry controls.</summary>
public sealed partial class AgentRun : Component
{
    private enum StepKind { Thinking, ToolCall, FileEdit, Message }

    private sealed record TraceStep(
        string Id,
        StepKind Kind,
        string Title,
        string Duration,
        string Summary,
        string? InputJson = null,
        string? ResultJson = null,
        string? FilePath = null);

    private static readonly TraceStep[] s_steps =
    [
        new(
            "st-1",
            StepKind.Thinking,
            "Plan webhook signature migration",
            "1.4s",
            "Identified dual-header verification window in WebhookVerifier.cs and 2 integration specs that assert legacy SHA-1 headers."),
        new(
            "st-2",
            StepKind.ToolCall,
            "search_code",
            "0.6s",
            "Found 4 references to VerifySignature across src/ and tests/.",
            InputJson: """{"query": "VerifySignature", "glob": "**/*.cs"}""",
            ResultJson: """{"matches": 4, "files": ["WebhookVerifier.cs", "WebhookEndpoint.cs", "WebhookTests.cs"]}"""),
        new(
            "st-3",
            StepKind.FileEdit,
            "Update WebhookVerifier.cs",
            "2.1s",
            "Added constant-time HMAC-SHA256 verification with 24h previous-secret fallback.",
            FilePath: "src/Services/WebhookVerifier.cs (+28 -9)"),
        new(
            "st-4",
            StepKind.ToolCall,
            "run_tests",
            "4.8s",
            "Executed 36 unit & integration tests — 36 passed, 0 failed.",
            InputJson: """{"project": "tests/Webhook.Tests.csproj", "filter": "Category=Security"}""",
            ResultJson: """{"passed": 36, "failed": 0, "durationMs": 4812}"""),
        new(
            "st-5",
            StepKind.Message,
            "Final summary ready",
            "0.9s",
            "Dual-secret SHA-256 verification is implemented and all 36 security tests pass. Ready to open PR #412."),
    ];

    private readonly State<bool> _running = new(false);
    private readonly State<bool> _stopped = new(false);
    private readonly State<int> _visibleSteps = new(s_steps.Length);
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _expanded = new(StringComparer.Ordinal) { "st-2" };

    public string Goal { get; set; } = "Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        bool running = _running.Value;
        bool stopped = _stopped.Value;
        int count = _visibleSteps.Value;

        int tokens = count * 1_640;
        double cost = count * 0.018;
        double elapsedSec = count * 1.96;

        string statusLabel = stopped ? "Stopped" : (running ? "Running" : "Completed");
        var statusVariant = stopped ? BadgeVariant.Danger : (running ? BadgeVariant.Secondary : BadgeVariant.Success);

        var timeline = new NodeList();
        for (int i = 0; i < count && i < s_steps.Length; i++)
        {
            var step = s_steps[i];
            bool hasDetails = !string.IsNullOrEmpty(step.InputJson) || !string.IsNullOrEmpty(step.ResultJson);
            bool open = _expanded.Contains(step.Id);

            var icon = step.Kind switch
            {
                StepKind.Thinking => ArcIcons.Brain,
                StepKind.ToolCall => ArcIcons.Terminal,
                StepKind.FileEdit => ArcIcons.FileCode,
                _ => ArcIcons.MessageSquare,
            };

            string kindTag = step.Kind switch
            {
                StepKind.Thinking => "Thinking",
                StepKind.ToolCall => "Tool call",
                StepKind.FileEdit => "File touched",
                _ => "Message",
            };

            var stepBody = new NodeList
            {
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start gap-2.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-control border border-border bg-surface text-secondary",
                                    Children = [BlockParts.Glyph(icon, "size-3.5")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5 min-w-0",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2 flex-wrap",
                                            Children =
                                            [
                                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(step.Title)] },
                                                new Badge { Variant = BadgeVariant.Default, Children = [new UIText(kindTag)] },
                                                .. (string.IsNullOrEmpty(step.FilePath)
                                                    ? Array.Empty<Node>()
                                                    : [new Span { Class = "font-mono text-[11px] text-accent", Children = [new UIText(step.FilePath)] }]),
                                            ],
                                        },
                                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(step.Summary)] },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(step.Duration)] },
                                .. (hasDetails
                                    ? new Node[]
                                    {
                                        new UIButton
                                        {
                                            Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2 py-1 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                                            OnClick = _ =>
                                            {
                                                if (!_expanded.Add(step.Id)) _expanded.Remove(step.Id);
                                                _revision.Value = _revision.Peek() + 1;
                                            },
                                            Children =
                                            [
                                                new UIText(open ? "Hide I/O" : "Inspect I/O"),
                                                BlockParts.Glyph(open ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3"),
                                            ],
                                        },
                                    }
                                    : Array.Empty<Node>()),
                            ],
                        },
                    ],
                },
            };

            if (hasDetails && open)
            {
                stepBody.Add(new Div
                {
                    Class = "grid grid-cols-1 md:grid-cols-2 gap-2.5 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Tool input"),
                                new CodeBlock { Code = step.InputJson ?? "{}", Language = "json", ShowLineNumbers = false, ShowCopyButton = false },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                AiBlockParts.SectionHeading("Tool result"),
                                new CodeBlock { Code = step.ResultJson ?? "{}", Language = "json", ShowLineNumbers = false, ShowCopyButton = false },
                            ],
                        },
                    ],
                });
            }

            timeline.Add(new Div
            {
                Class = "arc-ai-card flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-3.5",
                Children = stepBody,
            });
        }

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Badge { Variant = statusVariant, ShowDot = true, Children = [new UIText(statusLabel)] },
                running
                    ? new ArcButton
                    {
                        Variant = ButtonVariant.Danger,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _running.Value = false;
                            _stopped.Value = true;
                            _announcement.Value = "Agent run stopped.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Square, "size-3 mr-1"), new UIText("Stop")],
                    }
                    : new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _stopped.Value = false;
                            _running.Value = true;
                            _visibleSteps.Value = 2;
                            _announcement.Value = "Retrying agent run from step 2.";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.RotateCw, "size-3.5 mr-1"), new UIText("Retry")],
                    },
                .. (running && count < s_steps.Length
                    ? new Node[]
                    {
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                int next = Math.Min(s_steps.Length, count + 1);
                                _visibleSteps.Value = next;
                                if (next == s_steps.Length) _running.Value = false;
                                _announcement.Value = $"Completed step {next} of {s_steps.Length}.";
                            },
                            Children = [new UIText("Next step")],
                        },
                    }
                    : Array.Empty<Node>()),
            ],
        };

        var metricsStrip = new Div
        {
            Class = "grid grid-cols-2 sm:grid-cols-4 gap-2.5 border-b border-border-subtle bg-surface-muted/30 px-5 py-3",
            Children =
            [
                BlockParts.KpiTile("Elapsed", elapsedSec.ToString("0.0", CultureInfo.InvariantCulture) + "s"),
                BlockParts.KpiTile("Tokens", BlockParts.FormatCompact(tokens)),
                BlockParts.KpiTile("Est. cost", BlockParts.FormatCurrency(cost, "$", 3)),
                BlockParts.KpiTile("Steps", $"{count} / {s_steps.Length}"),
            ],
        };

        return BlockParts.Shell(
            "arc-block-agent-run",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Agent run", Goal, controls, ArcIcons.Activity),
                metricsStrip,
                new Div { Class = "flex flex-col gap-2.5 p-5", Children = timeline },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
