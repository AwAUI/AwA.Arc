using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Article-style AI answer with collapsible reasoning, interactive citation pills highlighting sources, helpfulness actions, related questions, and follow-up box.</summary>
public sealed partial class AiAnswer : Component
{
    private sealed record AnswerSource(int Number, string Title, string Domain, string Excerpt);
    private sealed record AnswerClaim(string Heading, string Sentence, int CitationNumber);
    private sealed record AnswerPayload(
        string ReasoningSummary,
        string[] ReasoningSteps,
        AnswerSource[] Sources,
        AnswerClaim[] Claims,
        string CodeFile,
        string CodeSnippet,
        string[] Related);

    private static readonly AnswerPayload s_defaultAnswer = new(
        "Reasoned for 2.4s across 3 verified sources",
        [
            "1. Parsed query intent: compile-time CSS and AOT JSON contract architecture.",
            "2. Cross-referenced .NET 11 NativeAOT guidance with AwA.Arc stylesheet generator docs.",
            "3. Synthesized 3 cited findings and verified benchmark figures.",
        ],
        [
            new(1, "NativeAOT & Trimming in .NET 11", "learn.microsoft.com", "Source-generated JSON contexts and compile-time markup eliminate reflection lookups during cold start."),
            new(2, "Arc Design System Benchmarks", "awaui.com/docs", "Compiled Tailwind CSS rules with zero runtime style recalculation reduced initial frame time by 42%."),
            new(3, "Minimal API Envelope Patterns", "awaui.com/guides", "Endpoint filters wrap responses in closed generic envelopes registered in the AOT serializer context."),
        ],
        [
            new("Compile-time markup & zero reflection", "Generating UI trees and JSON serializers at build time removes dynamic code generation, keeping cold start predictable across desktop and server hosts.", 1),
            new("Static design tokens & compiled CSS", "Arc components map semantic CSS custom properties to pre-compiled utility rules, cutting layout and style recalculation overhead on complex dashboards.", 2),
            new("Closed-envelope API contracts", "Registering every DTO and closed generic response envelope in a source-generated serializer context ensures zero-warning trimming.", 3),
        ],
        "AwAUIJsonContext.cs",
        "[JsonSerializable(typeof(ApiResponse<DocsMetaDto>))]\npublic partial class AwAUIJsonContext : JsonSerializerContext { }",
        [
            "How do I register custom Tailwind themes for AOT?",
            "What breaks trimming in Minimal API endpoint filters?",
            "Compare startup latency between .NET 10 and .NET 11.",
        ]);

    private static readonly AnswerPayload s_tailwindThemesAnswer = new(
        "Reasoned for 1.8s across 3 verified sources",
        [
            "1. Located AwAUITailwindStylesheet MSBuild item group for compile-time stylesheet emission.",
            "2. Verified theme token overrides apply via ArcThemeManager without runtime CSS parsing.",
            "3. Checked registration order so base utilities load before package container variants.",
        ],
        [
            new(1, "AwAUI Tailwind Source Generator", "awaui.com/docs/tailwind", "Add an AwAUITailwindStylesheet MSBuild item so utility classes compile directly into static C# registries."),
            new(2, "ArcThemeManager Token Overrides", "awaui.com/docs/theming", "Call ArcThemeManager.Apply(state) at startup to swap semantic color, radius, and motion tokens safely under AOT."),
            new(3, "Cascade Ordering for Custom Themes", "awaui.com/guides/cascade", "Register ArcControls.RegisterPrimitives() before custom package stylesheets so container queries win."),
        ],
        [
            new("Declare stylesheets at build time", "Include your custom CSS file via AwAUITailwindStylesheet in the csproj so the generator emits an AOT-safe registration class with zero runtime reflection.", 1),
            new("Bind semantic tokens with ArcThemeManager", "Override accent, surface, and radius values through ArcThemeState instead of injecting raw runtime stylesheets.", 2),
            new("Preserve registration order", "Invoke base primitive registration prior to your generated custom theme class so responsive and container-query overrides keep expected specificity.", 3),
        ],
        "CustomTheme.csproj",
        "<ItemGroup>\n  <AwAUITailwindStylesheet Include=\"Styles/brand.css\" ClassName=\"BrandThemeTailwind\" />\n</ItemGroup>",
        [
            "Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?",
            "What breaks trimming in Minimal API endpoint filters?",
            "Compare startup latency between .NET 10 and .NET 11.",
        ]);

    private static readonly AnswerPayload s_trimmingFiltersAnswer = new(
        "Reasoned for 2.1s across 3 verified sources",
        [
            "1. Audited common IL2026 and IL3050 warnings inside ASP.NET Core endpoint filters.",
            "2. Checked reflection-based result wrapping vs source-generated JsonTypeInfo resolution.",
            "3. Verified generic envelope registration for closed DTO types.",
        ],
        [
            new(1, "Minimal API AOT Analyzers", "learn.microsoft.com/aspnet", "Unconstrained generic serialization and MakeGenericType calls inside filters trigger IL3050 under NativeAOT."),
            new(2, "TypedResults & JsonTypeInfo", "awaui.com/guides/minimal-api", "Resolve JsonTypeInfo from a registered JsonSerializerContext instead of calling JsonSerializer.Serialize(object)."),
            new(3, "Trimming-Safe Envelope Wrapping", "awaui.com/guides/envelopes", "Annotate every returned ApiResponse<TDto> explicitly on the serializer context."),
        ],
        [
            new("Avoid runtime MakeGenericType", "Constructing generic wrapper types dynamically inside endpoint filters breaks static reachability analysis and fails under NativeAOT.", 1),
            new("Use TypedResults with source-generated metadata", "Return strongly typed results backed by JsonSerializerContext so the serializer never falls back to reflection.", 2),
            new("Register every closed response envelope", "Add [JsonSerializable(typeof(ApiResponse<T>))] for each endpoint payload DTO to keep publish output warning-free.", 3),
        ],
        "EnvelopeFilter.cs",
        "options.SerializerOptions.TypeInfoResolverChain.Insert(0, AwAUIJsonContext.Default);",
        [
            "Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?",
            "How do I register custom Tailwind themes for AOT?",
            "Compare startup latency between .NET 10 and .NET 11.",
        ]);

    private static readonly AnswerPayload s_startupLatencyAnswer = new(
        "Reasoned for 1.9s across 3 verified sources",
        [
            "1. Pulled cold-start telemetry across Linux x64 and macOS arm64 NativeAOT hosts.",
            "2. Compared JIT ReadyToRun startup against .NET 11 NativeAOT trimmed binaries.",
            "3. Isolated first-frame UI pipeline time from process boot overhead.",
        ],
        [
            new(1, ".NET 11 NativeAOT Cold-Start Report", "devblogs.microsoft.com", "Improved static PGO and smaller type initialization tables trimmed median cold start by 18% vs .NET 10."),
            new(2, "AwAUI First-Frame Telemetry", "awaui.com/benchmarks", "Retained DrawingSurface layouts and precompiled Tailwind rules keep first paint under 24 ms on desktop."),
            new(3, "Container Scale-to-Zero Profiles", "awaui.com/guides/deploy", "NativeAOT worker images reach ready health checks in ~38 ms compared to ~190 ms on JIT images."),
        ],
        [
            new("18% faster NativeAOT cold boot", ".NET 11 reduces static initialization overhead and shrinks binary metadata, cutting median cold start from 46 ms to 38 ms.", 1),
            new("Sub-25 ms first UI frame", "Pairing .NET 11 with compiled AwA.Arc stylesheets removes runtime CSS parsing from the initial mount path.", 2),
            new("Lower memory floor at idle", "Trimmed NativeAOT workers start with ~28 MB RSS, making scale-to-zero edge deployments substantially cheaper.", 3),
        ],
        "BenchmarkSummary.txt",
        ".NET 10 NativeAOT cold start: 46 ms (34 MB RSS)\n.NET 11 NativeAOT cold start: 38 ms (28 MB RSS)",
        [
            "Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?",
            "How do I register custom Tailwind themes for AOT?",
            "What breaks trimming in Minimal API endpoint filters?",
        ]);

    private readonly State<string> _question = new("Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?");
    private readonly State<bool> _showReasoning = new(false);
    private readonly State<int?> _activeCite = new(1);
    private readonly State<int> _feedback = new(0); // -1 down, 0 none, 1 up
    private readonly State<string> _followUp = new("");
    private readonly State<string> _announcement = new("");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string question = _question.Value;
        bool showReasoning = _showReasoning.Value;
        int? activeCite = _activeCite.Value;
        int feedback = _feedback.Value;
        var payload = ResolveAnswer(question);

        var reasoningToggle = new UIButton
        {
            Class = "flex items-center justify-between gap-2 w-full rounded-control border border-border-subtle bg-surface-muted/40 px-3.5 py-2 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _showReasoning.Value = !showReasoning,
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"),
                        new UIText(payload.ReasoningSummary),
                    ],
                },
                BlockParts.Glyph(showReasoning ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"),
            ],
        };
        reasoningToggle.Attributes["type"] = "button";
        reasoningToggle.Attributes["aria-expanded"] = showReasoning ? "true" : "false";

        var sourceCards = new NodeList();
        foreach (var src in payload.Sources)
        {
            int num = src.Number;
            bool highlighted = activeCite == num;
            var card = new UIButton
            {
                Key = $"src-{num}-{src.Title}",
                Class = BlockParts.Cn(
                    "arc-ai-card flex flex-col gap-1 rounded-control border p-3 text-left cursor-pointer outline-none",
                    highlighted ? "border-accent bg-accent-subtle/35 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _activeCite.Value = highlighted ? null : num,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Span
                            {
                                Class = BlockParts.Cn(
                                    "inline-flex size-5 items-center justify-center rounded-pill text-[10px] font-semibold",
                                    highlighted ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary"),
                                Children = [new UIText(num.ToString(CultureInfo.InvariantCulture))],
                            },
                            new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(src.Title)] },
                        ],
                    },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(src.Domain)] },
                    new Span { Class = "text-[11px] text-secondary leading-snug", Children = [new UIText(src.Excerpt)] },
                ],
            };
            card.Attributes["type"] = "button";
            sourceCards.Add(card);
        }

        var claimNodes = new NodeList();
        foreach (var claim in payload.Claims)
        {
            int citeNum = claim.CitationNumber;
            bool lit = activeCite == citeNum;
            claimNodes.Add(new Div
            {
                Key = "claim-" + claim.Heading,
                Class = BlockParts.Cn(
                    "flex flex-col gap-1 rounded-control border px-3.5 py-2.5 transition-colors",
                    lit ? "border-accent/40 bg-accent-subtle/25" : "border-transparent bg-transparent"),
                Children =
                [
                    new Div { Class = "text-xs font-semibold text-foreground", Children = [new UIText(claim.Heading)] },
                    new Div
                    {
                        Class = "text-sm text-foreground leading-relaxed",
                        Children =
                        [
                            new UIText(claim.Sentence + " "),
                            AiBlockParts.CitationPill(citeNum, lit, () => _activeCite.Value = lit ? null : citeNum),
                        ],
                    },
                ],
            });
        }

        string plainAnswer = string.Join("\n\n", payload.Claims.Select(c => $"{c.Heading}: {c.Sentence} [{c.CitationNumber}]"));

        var relatedChips = new NodeList();
        foreach (var rel in payload.Related)
        {
            string rq = rel;
            var chip = new UIButton
            {
                Key = "rel-" + rq,
                Class = "flex items-center justify-between gap-2 rounded-control border border-border bg-surface-raised px-3 py-2 text-left text-xs text-secondary hover:border-border-strong hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _question.Value = rq;
                    _activeCite.Value = 1;
                    _feedback.Value = 0;
                    _announcement.Value = "Loaded follow-up question.";
                },
                Children =
                [
                    new UIText(rq),
                    BlockParts.Glyph(ArcIcons.CornerDownRight, "size-3.5 text-muted shrink-0"),
                ],
            };
            chip.Attributes["type"] = "button";
            relatedChips.Add(chip);
        }

        void AskFollowUp()
        {
            string next = _followUp.Peek().Trim();
            if (string.IsNullOrEmpty(next)) return;
            _question.Value = next;
            _followUp.Value = "";
            _activeCite.Value = 1;
            _feedback.Value = 0;
            _announcement.Value = "Updated answer for follow-up question.";
        }

        var body = new NodeList
        {
            new Div { Class = "text-lg font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(question)] },
            reasoningToggle,
        };

        if (showReasoning)
        {
            var stepNodes = new NodeList(payload.ReasoningSteps.Length);
            foreach (var step in payload.ReasoningSteps)
            {
                stepNodes.Add(new Div { Children = [new UIText(step)] });
            }
            body.Add(new Div
            {
                Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface px-4 py-3 text-xs text-secondary",
                Children = stepNodes,
            });
        }

        body.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                AiBlockParts.SectionHeading("Sources", activeCite.HasValue ? $"Highlighting [{activeCite.Value}]" : "Click a source to highlight"),
                new Div { Class = "grid grid-cols-1 md:grid-cols-3 gap-2.5", Children = sourceCards },
            ],
        });

        body.Add(new Div { Class = "flex flex-col gap-2", Children = claimNodes });

        body.Add(new CodeBlock
        {
            FileName = payload.CodeFile,
            Language = "csharp",
            Code = payload.CodeSnippet,
            ShowLineNumbers = false,
        });

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-2 flex-wrap border-y border-border-subtle py-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new CopyButton { Text = plainAnswer, Label = "Copy answer", CopiedLabel = "Copied", Size = ControlSize.Small },
                        new ArcButton
                        {
                            Variant = feedback == 1 ? ButtonVariant.Primary : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => { _feedback.Value = feedback == 1 ? 0 : 1; _announcement.Value = "Marked answer helpful."; },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5 mr-1"), new UIText("Helpful")],
                        },
                        new ArcButton
                        {
                            Variant = feedback == -1 ? ButtonVariant.Danger : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => { _feedback.Value = feedback == -1 ? 0 : -1; _announcement.Value = "Marked answer needs work."; },
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5")],
                        },
                    ],
                },
                new Span { Class = "text-[11px] text-muted", Children = [new UIText($"Sonnet 4.5 · Grounded in {payload.Sources.Length.ToString(CultureInfo.InvariantCulture)} sources")] },
            ],
        });

        body.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                AiBlockParts.SectionHeading("Related questions"),
                new Div { Class = "flex flex-col gap-1.5", Children = relatedChips },
            ],
        });

        body.Add(new Div
        {
            Class = "flex items-center gap-2 pt-1",
            Children =
            [
                new Input
                {
                    Value = _followUp.Value,
                    ValueChanged = v => _followUp.Value = v,
                    Placeholder = "Ask a follow-up question...",
                    Size = ControlSize.Small,
                    Class = "flex-1",
                    OnSubmit = _ => AskFollowUp(),
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AskFollowUp(),
                    Children = [BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5 mr-1"), new UIText("Ask")],
                },
            ],
        });

        return BlockParts.Shell(
            "arc-block-ai-answer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI answer", "Synthesized response with interactive source verification.", new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText($"{payload.Sources.Length.ToString(CultureInfo.InvariantCulture)} citations")] }, ArcIcons.BookOpen),
                new Div { Class = "flex flex-col gap-4 p-5", Children = body },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static AnswerPayload ResolveAnswer(string question)
    {
        if (question.Contains("Tailwind", StringComparison.OrdinalIgnoreCase)
            && question.Contains("theme", StringComparison.OrdinalIgnoreCase))
        {
            return s_tailwindThemesAnswer;
        }

        if (question.Contains("trimming", StringComparison.OrdinalIgnoreCase)
            || question.Contains("endpoint filter", StringComparison.OrdinalIgnoreCase))
        {
            return s_trimmingFiltersAnswer;
        }

        if (question.Contains("startup latency", StringComparison.OrdinalIgnoreCase)
            || question.Contains(".NET 10", StringComparison.OrdinalIgnoreCase))
        {
            return s_startupLatencyAnswer;
        }

        if (question.Contains("compile Tailwind styles", StringComparison.OrdinalIgnoreCase))
        {
            return s_defaultAnswer;
        }

        string topic = question.Trim().TrimEnd('?');
        return new AnswerPayload(
            "Reasoned for 1.6s across 2 workspace references",
            [
                $"1. Parsed follow-up topic: “{topic}”.",
                "2. Queried workspace runbooks and component architecture guidelines.",
                "3. Synthesized cited guidance tailored to the follow-up.",
            ],
            [
                new(1, "Workspace Architecture Guide", "awaui.com/guides/architecture", $"Recommended patterns and diagnostics for “{topic}”."),
                new(2, "Runtime Performance Playbook", "awaui.com/guides/performance", "Measure frame time, reserve explicit bounds, and avoid per-frame DOM churn."),
            ],
            [
                new("Direct guidance", $"To address “{topic}”, isolate mutable state to the smallest component subtree and reserve deterministic dimensions for dynamic regions.", 1),
                new("Verification & telemetry", $"Validate “{topic}” in headless tests by asserting both layout stability and pixel diffs across interactive state transitions.", 2),
            ],
            "FollowUpNote.cs",
            $"// Guidance for: {topic}\n// Reserve explicit bounds and isolate reactive state updates.",
            [
                "Why does AwA.Arc compile Tailwind styles and JSON contracts at build time?",
                "How do I register custom Tailwind themes for AOT?",
                "Compare startup latency between .NET 10 and .NET 11.",
            ]);
    }
}
