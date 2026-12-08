using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Active tab of <see cref="ModelCard"/>.</summary>
public enum ModelCardView
{
    Details = 0,
    Compare = 1,
}

/// <summary>Input/capability flags supported by a model in <see cref="ModelCard"/>.</summary>
[Flags]
public enum ModelCardModalities
{
    None = 0,
    Text = 1,
    Image = 2,
    Pdf = 4,
    Audio = 8,
    Video = 16,
    Tools = 32,
    Reasoning = 64,
}

/// <summary>Per-million-token pricing for a <see cref="ModelCardModel"/>.</summary>
public sealed record ModelCardPricing(double Input, double Output, double? CachedInput = null);

/// <summary>Model specification record rendered by <see cref="ModelCard"/>.</summary>
public sealed record ModelCardModel(
    string Id,
    string Name,
    string Provider,
    string Summary,
    ModelCardModalities Modalities,
    long ContextWindow,
    long MaxOutput,
    string KnowledgeCutoff,
    ModelCardPricing Pricing,
    IReadOnlyDictionary<string, double> Scores);

/// <summary>Benchmark metadata displayed in <see cref="ModelCard"/>.</summary>
public sealed record ModelCardBenchmark(
    string Id,
    string Name,
    string ShortName,
    string Description,
    double Max = 100.0,
    string Unit = "%");

/// <summary>
/// Rich AI model specification card with Details &amp; side-by-side Compare views, modality capability pills,
/// context/pricing specs, interactive benchmark bars, copyable model ID, and selection action.
/// </summary>
public sealed partial class ModelCard : Component
{
    private static readonly (ModelCardModalities Flag, string Label)[] s_allModalities =
    [
        (ModelCardModalities.Text, "Text"),
        (ModelCardModalities.Image, "Image"),
        (ModelCardModalities.Pdf, "PDF"),
        (ModelCardModalities.Audio, "Audio"),
        (ModelCardModalities.Video, "Video"),
        (ModelCardModalities.Tools, "Tools"),
        (ModelCardModalities.Reasoning, "Reasoning"),
    ];

    private static readonly IReadOnlyList<ModelCardBenchmark> s_defaultBenchmarks =
    [
        new("swe", "SWE-bench Verified", "SWE-bench", "Real GitHub issues resolved", 100, "%"),
        new("gpqa", "GPQA Diamond", "GPQA", "Graduate-level science reasoning", 100, "%"),
        new("mmlu", "MMLU-Pro", "MMLU-Pro", "Multi-domain expert reasoning", 100, "%"),
    ];

    private static readonly ModelCardModel s_defaultModel = new(
        "claude-sonnet-4-20250514",
        "Claude Sonnet 4",
        "Anthropic",
        "Balanced frontier model for agentic coding, tool orchestration, and structured synthesis.",
        ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Tools | ModelCardModalities.Reasoning,
        200_000,
        64_000,
        "Mar 2025",
        new ModelCardPricing(3.00, 15.00, 0.30),
        new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 72.7, ["gpqa"] = 75.4, ["mmlu"] = 84.2 });

    private static readonly IReadOnlyList<ModelCardModel> s_defaultRivals =
    [
        new(
            "gpt-4.1-2025-04-14",
            "GPT-4.1",
            "OpenAI",
            "Long-context general model tuned for strict instruction following and tool calling.",
            ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Tools,
            1_000_000,
            32_768,
            "Jun 2024",
            new ModelCardPricing(2.00, 8.00, 0.50),
            new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 54.6, ["gpqa"] = 66.3, ["mmlu"] = 81.0 }),
        new(
            "gemini-2.5-pro",
            "Gemini 2.5 Pro",
            "Google",
            "Native multimodal thinking model with 1M context window across code, video, and audio.",
            ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Audio | ModelCardModalities.Video | ModelCardModalities.Tools | ModelCardModalities.Reasoning,
            1_000_000,
            65_536,
            "Jan 2025",
            new ModelCardPricing(1.25, 10.00, 0.31),
            new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 63.8, ["gpqa"] = 84.0, ["mmlu"] = 86.1 }),
    ];

    private readonly State<ModelCardView> _view = new(ModelCardView.Details);
    private readonly State<string> _benchmarkId = new("swe");
    private readonly State<string> _compareId = new("gpt-4.1-2025-04-14");
    private readonly State<bool> _copied = new(false);
    private readonly State<bool> _selected = new(false);
    private IDisposable? _copyTimer;
    private bool _synced;

    /// <summary>Primary model displayed in the card.</summary>
    public ModelCardModel? Model { get; set; }

    /// <summary>Rival models shown in benchmark bars and side-by-side comparison.</summary>
    public IReadOnlyList<ModelCardModel>? Rivals { get; set; }

    /// <summary>Benchmarks rendered in the switcher.</summary>
    public IReadOnlyList<ModelCardBenchmark>? Benchmarks { get; set; }

    /// <summary>Initial active view (Details or Compare).</summary>
    public ModelCardView View { get; set; } = ModelCardView.Details;

    /// <summary>Initial selected state of the Select model button.</summary>
    public bool IsSelected { get; set; }

    /// <summary>Shows the Select model action in the footer.</summary>
    public bool CanSelect { get; set; } = true;

    /// <summary>Invoked when switching between Details and Compare.</summary>
    public Action<ModelCardView>? OnViewChanged { get; set; }

    /// <summary>Invoked when switching the active rival model.</summary>
    public Action<string>? OnCompareWithChanged { get; set; }

    /// <summary>Invoked when switching the active benchmark.</summary>
    public Action<string>? OnBenchmarkChanged { get; set; }

    /// <summary>Invoked when the model API ID is copied.</summary>
    public Action<string>? OnIdCopied { get; set; }

    /// <summary>Invoked when the user clicks Select model.</summary>
    public Action<ModelCardModel>? OnSelect { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _copyTimer?.Dispose();
        _copyTimer = null;
    }

    private static string FormatTokens(long tokens)
    {
        if (tokens >= 1_000_000) return FormattableString.Invariant($"{tokens / 1_000_000.0:0.#}M");
        if (tokens >= 1_000) return FormattableString.Invariant($"{tokens / 1_000.0:0.#}K");
        return tokens.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static double ScoreOf(ModelCardModel m, string benchId)
        => m.Scores.TryGetValue(benchId, out var val) ? val : 0.0;

    protected override Node Build()
    {
        var model = Model ?? s_defaultModel;
        var rivals = Rivals is { Count: > 0 } ? Rivals : s_defaultRivals;
        var benchmarks = Benchmarks is { Count: > 0 } ? Benchmarks : s_defaultBenchmarks;

        if (!_synced)
        {
            _synced = true;
            _view.Value = View;
            _selected.Value = IsSelected;
            _benchmarkId.Value = benchmarks[0].Id;
            _compareId.Value = rivals[0].Id;
        }

        var view = _view.Value;
        string benchId = _benchmarkId.Value;
        string compareId = _compareId.Value;
        bool copied = _copied.Value;
        bool selected = _selected.Value;

        var activeBench = benchmarks[0];
        for (int i = 0; i < benchmarks.Count; i++)
        {
            if (string.Equals(benchmarks[i].Id, benchId, StringComparison.Ordinal))
            {
                activeBench = benchmarks[i];
                break;
            }
        }

        var rival = rivals[0];
        for (int i = 0; i < rivals.Count; i++)
        {
            if (string.Equals(rivals[i].Id, compareId, StringComparison.Ordinal))
            {
                rival = rivals[i];
                break;
            }
        }

        // View switcher
        var detailsTab = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer",
                view == ModelCardView.Details ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _view.Value = ModelCardView.Details;
                OnViewChanged?.Invoke(ModelCardView.Details);
            },
            Children = [new UIText("Details")],
        };
        detailsTab.Attributes["data-slot"] = "arc-model-card-view";

        var compareTab = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer",
                view == ModelCardView.Compare ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
            OnClick = _ =>
            {
                _view.Value = ModelCardView.Compare;
                OnViewChanged?.Invoke(ModelCardView.Compare);
            },
            Children = [new UIText("Compare")],
        };
        compareTab.Attributes["data-slot"] = "arc-model-card-view";

        string monogram = model.Provider.Length > 0 ? model.Provider.Substring(0, 1).ToUpperInvariant() : "M";
        var header = new Div
        {
            Class = "flex items-center justify-between gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex size-9 items-center justify-center rounded-control bg-accent-subtle text-sm font-bold text-accent",
                            Children = [new UIText(monogram)],
                        },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(model.Name) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(model.Provider) { Class = "text-xs text-muted" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "inline-flex items-center gap-0.5 rounded-pill bg-surface-muted p-0.5",
                    Children = [detailsTab, compareTab],
                },
            ],
        };

        Node body;
        if (view == ModelCardView.Details)
        {
            // Modality pills
            var modNodes = new NodeList();
            foreach (var (flag, label) in s_allModalities)
            {
                bool has = (model.Modalities & flag) != 0;
                modNodes.Add(new Span
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill border px-2 py-0.5 text-[11px] font-medium",
                        has
                            ? "border-border bg-surface-muted text-foreground"
                            : "border-border-subtle/50 text-muted/50 line-through"),
                    Children = [new UIText(label)],
                });
            }

            // Benchmark tabs
            var benchTabs = new NodeList();
            foreach (var b in benchmarks)
            {
                bool act = string.Equals(b.Id, activeBench.Id, StringComparison.Ordinal);
                benchTabs.Add(new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill px-2.5 py-0.5 text-[11px] font-medium cursor-pointer",
                        act ? "bg-accent text-accent-foreground" : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _benchmarkId.Value = b.Id;
                        OnBenchmarkChanged?.Invoke(b.Id);
                    },
                    Children = [new UIText(b.ShortName)],
                });
            }

            // Benchmark bars (primary + up to 2 rivals)
            var barRows = new NodeList();
            var benchModels = new List<ModelCardModel> { model };
            for (int i = 0; i < Math.Min(2, rivals.Count); i++) benchModels.Add(rivals[i]);
            for (int i = 0; i < benchModels.Count; i++)
            {
                var bm = benchModels[i];
                double score = ScoreOf(bm, activeBench.Id);
                int pct = Math.Clamp((int)Math.Round(score / Math.Max(1.0, activeBench.Max) * 100.0), 2, 100);
                bool isMain = i == 0;
                barRows.Add(new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-xs",
                            Children =
                            [
                                new UIText(bm.Name) { Class = isMain ? "font-semibold text-foreground" : "text-secondary" },
                                new UIText(FormattableString.Invariant($"{score:0.0}{activeBench.Unit}")) { Class = "font-medium text-foreground tabular-nums" },
                            ],
                        },
                        new Div
                        {
                            Class = "h-1.5 w-full overflow-hidden rounded-pill bg-surface-muted",
                            Children =
                            [
                                new Div
                                {
                                    Class = isMain ? "h-full rounded-pill bg-accent" : "h-full rounded-pill bg-foreground/30",
                                    Style = FormattableString.Invariant($"width: {pct}%;"),
                                },
                            ],
                        },
                    ],
                });
            }

            body = new Div
            {
                Class = "flex flex-col gap-3.5",
                Children =
                [
                    new UIText(model.Summary) { Class = "text-xs leading-relaxed text-secondary" },
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = modNodes },
                    new Div
                    {
                        Class = "grid grid-cols-3 gap-2",
                        Children =
                        [
                            BuildSpecCell("Context", FormatTokens(model.ContextWindow)),
                            BuildSpecCell("Max output", FormatTokens(model.MaxOutput)),
                            BuildSpecCell("Pricing / 1M", FormattableString.Invariant($"${model.Pricing.Input:0.##} / ${model.Pricing.Output:0.##}")),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-background/60 p-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-between gap-2",
                                Children =
                                [
                                    new UIText(activeBench.Name) { Class = "text-xs font-semibold text-foreground" },
                                    new Div { Class = "flex items-center gap-1", Children = benchTabs },
                                ],
                            },
                            new UIText(activeBench.Description) { Class = "text-[11px] text-muted" },
                            new Div { Class = "flex flex-col gap-2 pt-1", Children = barRows },
                        ],
                    },
                ],
            };
        }
        else
        {
            var rivalTabs = new NodeList();
            foreach (var r in rivals)
            {
                bool act = string.Equals(r.Id, rival.Id, StringComparison.Ordinal);
                rivalTabs.Add(new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill px-2.5 py-0.5 text-xs font-medium cursor-pointer",
                        act ? "bg-accent text-accent-foreground" : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _compareId.Value = r.Id;
                        OnCompareWithChanged?.Invoke(r.Id);
                    },
                    Children = [new UIText("vs " + r.Name)],
                });
            }

            var rows = new NodeList
            {
                BuildCompareRow("Context window", FormatTokens(model.ContextWindow), FormatTokens(rival.ContextWindow)),
                BuildCompareRow("Max output", FormatTokens(model.MaxOutput), FormatTokens(rival.MaxOutput)),
                BuildCompareRow("Input / 1M", FormattableString.Invariant($"${model.Pricing.Input:0.##}"), FormattableString.Invariant($"${rival.Pricing.Input:0.##}")),
                BuildCompareRow("Output / 1M", FormattableString.Invariant($"${model.Pricing.Output:0.##}"), FormattableString.Invariant($"${rival.Pricing.Output:0.##}")),
                BuildCompareRow("Knowledge cutoff", model.KnowledgeCutoff, rival.KnowledgeCutoff),
            };
            foreach (var b in benchmarks)
            {
                rows.Add(BuildCompareRow(
                    b.ShortName,
                    FormattableString.Invariant($"{ScoreOf(model, b.Id):0.0}{b.Unit}"),
                    FormattableString.Invariant($"{ScoreOf(rival, b.Id):0.0}{b.Unit}")));
            }

            body = new Div
            {
                Class = "flex flex-col gap-2.5",
                Children =
                [
                    new Div { Class = "flex flex-wrap items-center gap-1.5", Children = rivalTabs },
                    new Div
                    {
                        Class = "flex flex-col overflow-hidden rounded-panel border border-border-subtle bg-background/60",
                        Children =
                        [
                            new Div
                            {
                                Class = "grid grid-cols-3 border-b border-border-subtle bg-surface-muted/60 px-3 py-1.5 text-[11px] font-semibold text-muted",
                                Children =
                                [
                                    new UIText("Metric"),
                                    new UIText(model.Name) { Class = "text-right text-foreground" },
                                    new UIText(rival.Name) { Class = "text-right" },
                                ],
                            },
                            new Div { Class = "flex flex-col divide-y divide-border-subtle/60", Children = rows },
                        ],
                    },
                ],
            };
        }

        var copyIdBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2.5 font-mono text-[11px] text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ev =>
            {
                if (Root?.Input.Clipboard is { } clipboard)
                {
                    _ = clipboard.SetTextAsync(model.Id);
                }
                _copied.Value = true;
                OnIdCopied?.Invoke(model.Id);
                _copyTimer?.Dispose();
                if (Root?.Clock is { } clock)
                {
                    _copyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1500), () =>
                    {
                        _copyTimer = null;
                        if (IsMounted) _copied.Value = false;
                    });
                }
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(copied ? ArcIcons.CopyCheck : ArcIcons.Copy, "size-3 shrink-0"),
                new UIText(copied ? "Copied ID" : model.Id),
            ],
        };
        copyIdBtn.Attributes["data-slot"] = "arc-model-card-copy-id";

        var selectBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-7 items-center gap-1 rounded-pill px-3 text-xs font-medium cursor-pointer",
                selected ? "bg-success text-accent-foreground" : "bg-accent text-accent-foreground"),
            OnClick = _ =>
            {
                _selected.Value = !_selected.Peek();
                OnSelect?.Invoke(model);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(selected ? ArcIcons.Check : ArcIcons.Cpu, "size-3 shrink-0"),
                new UIText(selected ? "Selected" : "Use model"),
            ],
        };
        selectBtn.Attributes["data-slot"] = "arc-model-card-select";

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
            Children = [copyIdBtn, CanSelect ? selectBtn : new Span()],
        };

        var root = new Div { Children = [header, body, footer] };
        return ArcSpecialAiParts.Style(
            root,
            "arc-model-card",
            "flex w-full max-w-xl flex-col gap-3.5 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static Div BuildSpecCell(string label, string value)
        => new()
        {
            Class = "flex flex-col gap-0.5 rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2",
            Children =
            [
                new UIText(label) { Class = "text-[11px] text-muted" },
                new UIText(value) { Class = "text-xs font-semibold text-foreground tabular-nums" },
            ],
        };

    private static Div BuildCompareRow(string metric, string primary, string rival)
        => new()
        {
            Class = "grid grid-cols-3 px-3 py-2 text-xs tabular-nums",
            Children =
            [
                new UIText(metric) { Class = "text-secondary" },
                new UIText(primary) { Class = "text-right font-semibold text-foreground" },
                new UIText(rival) { Class = "text-right text-secondary" },
            ],
        };
}
