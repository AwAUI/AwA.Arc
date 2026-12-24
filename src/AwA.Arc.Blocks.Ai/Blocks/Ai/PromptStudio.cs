using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Prompt template studio with colored {{variable}} chips, version switcher, model menu, saved test cases, variable inputs, Run button, and version output comparison.</summary>
public sealed partial class PromptStudio : Component
{
    private sealed record PromptVersion(string Id, string Label, string Template, string OutputSample);
    private sealed record TestCase(string Name, string Customer, string Issue, string Tone);

    private static readonly PromptVersion[] s_versions =
    [
        new(
            "v2.4",
            "v2.4 (Draft)",
            "You are a support specialist writing to {{customer}} regarding {{issue}}. Keep the tone {{tone}}, cite the matching runbook, and offer one concrete next step.",
            "Hi Northwind Labs — we reviewed the webhook 403 error after secret rotation. Per Runbook §6.2, dual-signature grace mode stays active for 24h unless revoked immediately. Please verify X-Arc-Signature-256 against your new key."),
        new(
            "v2.3",
            "v2.3 (Live)",
            "Write a reply to {{customer}} about {{issue}}. Tone: {{tone}}.",
            "Hello Northwind Labs, sorry about the 403 error on your webhook. Please check your signing secret in dashboard settings and retry the webhook delivery."),
    ];

    private static readonly TestCase[] s_cases =
    [
        new("Webhook 403", "Northwind Labs", "HTTP 403 after secret rotation", "concise & reassuring"),
        new("Billing credit", "Harbor Bio", "prorated SLA credit request", "empathetic & precise"),
        new("EU residency", "Cobalt EU", "migrating workspace to EU-Central", "formal & executive"),
    ];

    private readonly State<string> _versionId = new("v2.4");
    private readonly State<string> _template = new(s_versions[0].Template);
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<string> _liveOutput = new(s_versions[0].OutputSample);
    private readonly State<bool> _compareVersions = new(true);
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly Dictionary<string, string> _varValues = new(StringComparer.Ordinal)
    {
        ["customer"] = s_cases[0].Customer,
        ["issue"] = s_cases[0].Issue,
        ["tone"] = s_cases[0].Tone,
    };

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string versionId = _versionId.Value;
        string template = _template.Value;
        var model = AiModelCatalog.FindOrDefault(null, _modelId.Value);
        bool canCompare = !string.Equals(versionId, "v2.3", StringComparison.Ordinal);
        bool compare = canCompare && _compareVersions.Value;

        string GetVar(string name) => _varValues.TryGetValue(name, out var val) ? val : "";

        var versionOptions = s_versions.Select(v => new SelectOption(v.Id, v.Label)).ToArray();
        var modelOptions = AiModelCatalog.DefaultModels.Select(m => new SelectOption(m.Id, m.Name, m.Provider)).ToArray();

        string[] detectedVars = ExtractVariables(template);
        var varChips = new NodeList();
        string[] chipClasses =
        [
            "border-accent/40 bg-accent-subtle text-accent",
            "border-success/40 bg-success-subtle text-success",
            "border-warning/40 bg-warning-subtle text-warning",
        ];
        if (detectedVars.Length == 0)
        {
            varChips.Add(new Span { Class = "text-[11px] text-muted", Children = [new UIText("No variables")] });
        }
        else
        {
            for (int i = 0; i < detectedVars.Length; i++)
            {
                varChips.Add(new Span
                {
                    Key = "chip-" + detectedVars[i],
                    Class = BlockParts.Cn("inline-flex items-center rounded-pill border px-2 py-0.5 font-mono text-[11px] font-medium", chipClasses[i % chipClasses.Length]),
                    Children = [new UIText("{{" + detectedVars[i] + "}}")],
                });
            }
        }

        string currentCustomer = GetVar("customer");
        string currentIssue = GetVar("issue");
        var casePills = new NodeList();
        foreach (var tc in s_cases)
        {
            var c = tc;
            bool active = currentCustomer == c.Customer && currentIssue == c.Issue;
            casePills.Add(BlockParts.PillButton(c.Name, active, () =>
            {
                _varValues["customer"] = c.Customer;
                _varValues["issue"] = c.Issue;
                _varValues["tone"] = c.Tone;
                _revision.Value = _revision.Peek() + 1;
                _announcement.Value = $"Loaded test case {c.Name}.";
            }));
        }

        void RunPrompt()
        {
            string rendered = template;
            foreach (string varName in detectedVars)
            {
                rendered = rendered.Replace("{{" + varName + "}}", GetVar(varName), StringComparison.Ordinal);
            }
            _liveOutput.Value = $"[{model.ShortName} · {versionId}] {rendered} (Prompt: {AiModelCatalog.EstimateTokens(rendered)} tok)";
            _announcement.Value = $"Executed {versionId} with {model.ShortName}.";
        }

        var varFields = new NodeList(detectedVars.Length);
        foreach (string varName in detectedVars)
        {
            string name = varName;
            varFields.Add(VarField(name, GetVar(name), v =>
            {
                _varValues[name] = v;
                _revision.Value = _revision.Peek() + 1;
            }));
        }

        var headerControls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Select
                {
                    Options = versionOptions,
                    Value = versionId,
                    ValueChanged = v =>
                    {
                        _versionId.Value = v;
                        if (string.Equals(v, "v2.3", StringComparison.Ordinal))
                        {
                            _compareVersions.Value = false;
                        }
                        var found = s_versions.FirstOrDefault(x => x.Id == v);
                        if (found is not null)
                        {
                            _template.Value = found.Template;
                            _liveOutput.Value = found.OutputSample;
                        }
                    },
                    Size = ControlSize.Small,
                    Class = "w-36",
                },
                new Select
                {
                    Options = modelOptions,
                    Value = model.Id,
                    ValueChanged = v => _modelId.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-44",
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => RunPrompt(),
                    Children = [BlockParts.Glyph(ArcIcons.Play, "size-3.5 mr-1"), new UIText("Run")],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-prompt-studio",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Prompt studio", "Edit parameterized prompt templates, run saved cases, and compare versions.", headerControls, ArcIcons.SquareCode),
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-3.5 border-b lg:border-b-0 lg:border-r border-border-subtle p-5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2 flex-wrap",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Template variables"),
                                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = varChips },
                                    ],
                                },
                                new Textarea
                                {
                                    Value = template,
                                    ValueChanged = v => _template.Value = v,
                                    Rows = 4,
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-2",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Saved test cases"),
                                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = casePills },
                                    ],
                                },
                                new Div
                                {
                                    Class = "grid grid-cols-1 sm:grid-cols-3 gap-2",
                                    Children = varFields,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-3.5 bg-surface-muted/20 p-5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2",
                                    Children =
                                    [
                                        AiBlockParts.SectionHeading("Output preview", model.ShortName),
                                        canCompare
                                            ? BlockParts.PillButton("Compare v2.3", compare, () => _compareVersions.Value = !compare)
                                            : new Badge { Variant = BadgeVariant.Default, Children = [new UIText("Baseline (v2.3)")] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "rounded-panel border border-accent/35 bg-surface-raised p-4 text-xs text-foreground leading-relaxed",
                                    Children =
                                    [
                                        new Div { Class = "mb-1.5 text-[10px] font-semibold uppercase tracking-wider text-accent", Children = [new UIText($"{versionId} output")] },
                                        new UIText(_liveOutput.Value),
                                    ],
                                },
                                .. (compare
                                    ? new Node[]
                                    {
                                        new Div
                                        {
                                            Class = "rounded-panel border border-border bg-surface p-4 text-xs text-secondary leading-relaxed",
                                            Children =
                                            [
                                                new Div { Class = "mb-1.5 text-[10px] font-semibold uppercase tracking-wider text-muted", Children = [new UIText("v2.3 (Live) baseline")] },
                                                new UIText(s_versions[1].OutputSample),
                                            ],
                                        },
                                    }
                                    : Array.Empty<Node>()),
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string[] ExtractVariables(string template)
    {
        if (string.IsNullOrEmpty(template)) return Array.Empty<string>();
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in Regex.Matches(template, @"\{\{([A-Za-z0-9_]+)\}\}"))
        {
            string name = match.Groups[1].Value;
            if (seen.Add(name)) list.Add(name);
        }
        return list.ToArray();
    }

    private static Div VarField(string name, string value, Action<string> onChange) => new()
    {
        Key = "field-" + name,
        Class = "flex flex-col gap-1",
        Children =
        [
            new Span { Class = "font-mono text-[11px] text-muted", Children = [new UIText("{{" + name + "}}")] },
            new Input { Key = "input-" + name, Value = value, ValueChanged = onChange, Size = ControlSize.Small },
        ],
    };
}
