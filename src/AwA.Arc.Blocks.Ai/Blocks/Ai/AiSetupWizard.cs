using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Five-step workspace AI setup wizard covering Provider/Model/Key, Data Access, Privacy Rules, Connection Test, and Go Live summary.</summary>
public sealed partial class AiSetupWizard : Component
{
    private static readonly StepItem[] s_steps =
    [
        new("Provider", "Model & key"),
        new("Data access", "Workspace scopes"),
        new("Privacy", "Retention rules"),
        new("Test", "Live ping"),
        new("Go live", "Review & launch"),
    ];

    private readonly State<int> _step = new(0);
    private readonly State<string> _provider = new("Anthropic");
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<string> _apiKey = new("sk-arc-live-••••••••9f4a");
    private readonly State<bool> _scopeDocs = new(true);
    private readonly State<bool> _scopeTickets = new(true);
    private readonly State<bool> _scopeCode = false ? new(false) : new(false);
    private readonly State<bool> _zeroRetention = new(true);
    private readonly State<bool> _piiRedaction = new(true);
    private readonly State<bool> _auditLogs = new(true);
    private readonly State<bool> _testPassed = new(false);
    private readonly State<bool> _launched = new(false);
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int step = _step.Value;
        string provider = _provider.Value;
        var model = AiModelCatalog.FindOrDefault(null, _modelId.Value);
        bool testPassed = _testPassed.Value;
        bool launched = _launched.Value;

        var providerOptions = new SelectOption[]
        {
            new("Anthropic", "Anthropic", "Claude 4.5 family"),
            new("OpenAI", "OpenAI", "GPT-5 family"),
            new("Google", "Google", "Gemini 2.5 family"),
        };

        var modelOptions = AiModelCatalog.DefaultModels
            .Select(m => new SelectOption(m.Id, m.Name, m.Provider))
            .ToArray();

        Node stepContent = step switch
        {
            0 => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    AiBlockParts.SectionHeading("Step 1 · Provider & credentials"),
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
                        Children =
                        [
                            LabeledField("Provider", new Select { Options = providerOptions, Value = provider, ValueChanged = v => _provider.Value = v, Size = ControlSize.Small }),
                            LabeledField("Default model", new Select { Options = modelOptions, Value = model.Id, ValueChanged = v => _modelId.Value = v, Size = ControlSize.Small }),
                        ],
                    },
                    LabeledField("API key", new Input { Value = _apiKey.Value, ValueChanged = v => _apiKey.Value = v, InputType = "password", Size = ControlSize.Small }),
                ],
            },
            1 => new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    AiBlockParts.SectionHeading("Step 2 · Data access scopes"),
                    ToggleRow("Product documentation & runbooks", "Allow grounding answers in published Markdown docs.", _scopeDocs.Value, v => _scopeDocs.Value = v),
                    ToggleRow("Support tickets & summaries", "Enable triage agents to search resolved support threads.", _scopeTickets.Value, v => _scopeTickets.Value = v),
                    ToggleRow("Source code repositories", "Grant read-only access for PR review and release notes.", _scopeCode.Value, v => _scopeCode.Value = v),
                ],
            },
            2 => new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    AiBlockParts.SectionHeading("Step 3 · Privacy & governance rules"),
                    ToggleRow("Zero-data-retention inference", "Enforce provider headers that disable prompt storage and training.", _zeroRetention.Value, v => _zeroRetention.Value = v),
                    ToggleRow("Automatic PII redaction", "Mask emails, API tokens, and billing numbers before model calls.", _piiRedaction.Value, v => _piiRedaction.Value = v),
                    ToggleRow("Immutable audit log", "Record every prompt, tool call, and human approval for 180 days.", _auditLogs.Value, v => _auditLogs.Value = v),
                ],
            },
            3 => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    AiBlockParts.SectionHeading("Step 4 · Connection test"),
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3 flex-wrap rounded-panel border border-border bg-surface-raised p-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText($"{provider} · {model.Name}")] },
                                    new Span
                                    {
                                        Class = "text-xs text-secondary",
                                        Children = [new UIText(testPassed ? "Handshake verified · 214 ms TTFT · Zero-retention header confirmed." : "Run a live synthetic check before enabling workspace AI.")],
                                    },
                                ],
                            },
                            new ArcButton
                            {
                                Variant = testPassed ? ButtonVariant.Secondary : ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _testPassed.Value = true;
                                    _announcement.Value = "Connection test passed in 214ms.";
                                },
                                Children =
                                [
                                    BlockParts.Glyph(testPassed ? ArcIcons.CircleCheck : ArcIcons.Zap, "size-3.5 mr-1"),
                                    new UIText(testPassed ? "Re-run check" : "Run connection test"),
                                ],
                            },
                        ],
                    },
                    .. (testPassed
                        ? new Node[]
                        {
                            new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("All 3 preflight checks passed (Auth · Model · ZDR)")] },
                        }
                        : Array.Empty<Node>()),
                ],
            },
            _ => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    AiBlockParts.SectionHeading("Step 5 · Review & go live"),
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5",
                        Children =
                        [
                            BlockParts.KpiTile("Model", model.ShortName, provider),
                            BlockParts.KpiTile("Data scopes", $"{(_scopeDocs.Value ? 1 : 0) + (_scopeTickets.Value ? 1 : 0) + (_scopeCode.Value ? 1 : 0)} enabled", "Read-only"),
                            BlockParts.KpiTile("Privacy", _zeroRetention.Value ? "Zero retention" : "Standard", _piiRedaction.Value ? "PII masked" : "Raw"),
                        ],
                    },
                    launched
                        ? new Div
                        {
                            Class = "flex items-center gap-2 rounded-panel border border-success/35 bg-success-subtle px-4 py-3 text-xs font-medium text-success",
                            Children = [BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"), new UIText("Workspace AI is now live for all members.")],
                        }
                        : new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _launched.Value = true;
                                _announcement.Value = "Workspace AI enabled and live.";
                            },
                            Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5 mr-1"), new UIText("Enable workspace AI")],
                        },
                ],
            },
        };

        return BlockParts.Shell(
            "arc-block-ai-setup-wizard",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "AI setup wizard",
                    "Configure provider credentials, scopes, and privacy guardrails in five steps.",
                    new Badge { Variant = launched ? BadgeVariant.Success : BadgeVariant.Secondary, ShowDot = true, Children = [new UIText(launched ? "Live" : $"Step {step + 1} of 5")] },
                    ArcIcons.Settings),
                new Div
                {
                    Class = "flex flex-col gap-5 p-5",
                    Children =
                    [
                        new Stepper
                        {
                            Steps = s_steps,
                            ActiveIndex = step,
                            OnStepClick = idx => _step.Value = idx,
                        },
                        new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface-muted/20 p-4",
                            Children = [stepContent],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 pt-1",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = step == 0,
                                    OnClick = _ => _step.Value = Math.Max(0, step - 1),
                                    Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5 mr-1"), new UIText("Back")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    Disabled = step == s_steps.Length - 1,
                                    OnClick = _ => _step.Value = Math.Min(s_steps.Length - 1, step + 1),
                                    Children = [new UIText("Continue"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5 ml-1")],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static Div LabeledField(string label, Node field) => new()
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(label)] },
            field,
        ],
    };

    private static Div ToggleRow(string title, string desc, bool value, Action<bool> onChanged) => new()
    {
        Class = "flex items-center justify-between gap-3 rounded-control border border-border bg-surface-raised px-3.5 py-2.5",
        Children =
        [
            new Div
            {
                Class = "flex flex-col gap-0.5 min-w-0",
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(title)] },
                    new Span { Class = "text-[11px] text-secondary", Children = [new UIText(desc)] },
                ],
            },
            new Switch { Checked = value, CheckedChanged = onChanged },
        ],
    };
}
