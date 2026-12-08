using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Per-million-token pricing entry for a model in <see cref="LlmCostCalculator"/>.</summary>
public sealed record LlmModelPrice(
    string Id,
    string Name,
    string Provider,
    double Input,
    double Output,
    double? CachedInput = null);

/// <summary>Workload volume inputs for <see cref="LlmCostCalculator"/>.</summary>
public readonly record struct LlmUsage(
    int InputTokens = 4_000,
    int OutputTokens = 800,
    int RequestsPerDay = 2_500,
    bool Cached = true);

/// <summary>Named workload preset button in <see cref="LlmCostCalculator"/>.</summary>
public sealed record LlmUsagePreset(string Id, string Label, LlmUsage Usage);

/// <summary>Computed monthly &amp; per-request cost breakdown.</summary>
public readonly record struct LlmCost(
    double Input,
    double Cached,
    double Output,
    double Total,
    double PerRequest);

/// <summary>
/// Interactive LLM workload cost calculator with workload presets, stepped input/output/request sliders,
/// prompt-caching toggle, cheapest-first ranked model comparison bars, and itemized monthly breakdown.
/// </summary>
public sealed partial class LlmCostCalculator : Component
{
    private static readonly int[] s_inputStops = [500, 1_000, 2_000, 4_000, 8_000, 16_000, 32_000, 64_000, 128_000];
    private static readonly int[] s_outputStops = [200, 500, 800, 1_500, 3_000, 6_000, 12_000];
    private static readonly int[] s_requestStops = [250, 500, 1_000, 2_500, 5_000, 10_000, 25_000, 50_000, 100_000];

    private static readonly IReadOnlyList<LlmModelPrice> s_defaultModels =
    [
        new("gpt-4o-mini", "GPT-4o mini", "OpenAI", 0.15, 0.60, 0.075),
        new("gemini-25-flash", "Gemini 2.5 Flash", "Google", 0.30, 2.50, 0.075),
        new("claude-haiku", "Claude 3.5 Haiku", "Anthropic", 0.80, 4.00, 0.08),
        new("gpt-41", "GPT-4.1", "OpenAI", 2.00, 8.00, 0.50),
        new("claude-sonnet-4", "Claude Sonnet 4", "Anthropic", 3.00, 15.00, 0.30),
        new("claude-opus-4", "Claude Opus 4", "Anthropic", 15.00, 75.00, 1.50),
    ];

    private static readonly IReadOnlyList<LlmUsagePreset> s_defaultPresets =
    [
        new("support", "Support bot", new LlmUsage(2_000, 500, 5_000, true)),
        new("coding", "Code assistant", new LlmUsage(16_000, 1_500, 1_000, true)),
        new("pipeline", "Doc pipeline", new LlmUsage(32_000, 800, 2_500, false)),
        new("scale", "High-volume API", new LlmUsage(4_000, 500, 50_000, true)),
    ];

    private readonly State<LlmUsage> _usage = new(new LlmUsage(4_000, 800, 2_500, true));
    private readonly State<string> _selectedId = new("claude-sonnet-4");
    private bool _synced;

    /// <summary>Card heading.</summary>
    public string Title { get; set; } = "LLM Cost Calculator";

    /// <summary>Subtitle / pricing source note.</summary>
    public string Description { get; set; } = "List API prices per 1M tokens · 30-day month · 60% cache hit rate";

    /// <summary>Models to rank and compare.</summary>
    public IReadOnlyList<LlmModelPrice>? Models { get; set; }

    /// <summary>Quick workload presets.</summary>
    public IReadOnlyList<LlmUsagePreset>? Presets { get; set; }

    /// <summary>Initial workload usage.</summary>
    public LlmUsage? Usage { get; set; }

    /// <summary>Initially selected model id.</summary>
    public string? SelectedId { get; set; }

    /// <summary>Fraction of input tokens served from prompt cache when caching is enabled (0..1).</summary>
    public double CacheHitRate { get; set; } = 0.60;

    /// <summary>Days per billing month.</summary>
    public double DaysPerMonth { get; set; } = 30.0;

    /// <summary>Invoked when any usage slider, preset, or cache toggle changes.</summary>
    public Action<LlmUsage>? OnUsageChanged { get; set; }

    /// <summary>Invoked when the user picks a different model row.</summary>
    public Action<LlmModelPrice, LlmCost>? OnSelectedModelChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Computes exact monthly and per-request cost for <paramref name="model"/> and <paramref name="usage"/>.</summary>
    public static LlmCost ComputeCost(LlmModelPrice model, LlmUsage usage, double cacheHitRate = 0.60, double daysPerMonth = 30.0)
    {
        ArgumentNullException.ThrowIfNull(model);
        double rate = double.IsFinite(cacheHitRate) ? Math.Clamp(cacheHitRate, 0.0, 1.0) : 0.0;
        double days = double.IsFinite(daysPerMonth) ? Math.Max(0.0, daysPerMonth) : 0.0;
        double requests = Math.Max(0.0, usage.RequestsPerDay) * days;
        double inputTokens = Math.Max(0.0, usage.InputTokens) * requests;
        double outputTokens = Math.Max(0.0, usage.OutputTokens) * requests;
        double share = usage.Cached ? rate : 0.0;
        double cachedTokens = inputTokens * share;
        double input = (inputTokens - cachedTokens) / 1_000_000.0 * model.Input;
        double cached = cachedTokens / 1_000_000.0 * (model.CachedInput ?? model.Input);
        double output = outputTokens / 1_000_000.0 * model.Output;
        double total = input + cached + output;
        return new LlmCost(input, cached, output, total, requests > 0 ? total / requests : 0.0);
    }

    private static int NearestIndex(int[] stops, int value)
    {
        int best = 0;
        for (int i = 1; i < stops.Length; i++)
        {
            if (Math.Abs(stops[i] - value) < Math.Abs(stops[best] - value)) best = i;
        }
        return best;
    }

    private static string FormatMoney(double amount)
    {
        if (amount >= 1_000_000) return FormattableString.Invariant($"${amount / 1_000_000.0:0.0}M");
        if (amount >= 100_000) return FormattableString.Invariant($"${amount / 1_000.0:0}K");
        if (amount >= 100) return FormattableString.Invariant($"${amount:N0}");
        return FormattableString.Invariant($"${amount:N2}");
    }

    private void UpdateUsage(LlmUsage next)
    {
        _usage.Value = next;
        OnUsageChanged?.Invoke(next);
    }

    protected override Node Build()
    {
        var models = Models is { Count: > 0 } ? Models : s_defaultModels;
        var presets = Presets is { Count: > 0 } ? Presets : s_defaultPresets;

        if (!_synced)
        {
            _synced = true;
            if (Usage.HasValue) _usage.Value = Usage.Value;
            _selectedId.Value = SelectedId ?? models[Math.Min(4, models.Count - 1)].Id;
        }

        var usage = _usage.Value;
        string selectedId = _selectedId.Value;

        var ranked = new List<(LlmModelPrice Model, LlmCost Cost)>(models.Count);
        double maxTotal = 0.01;
        for (int i = 0; i < models.Count; i++)
        {
            var c = ComputeCost(models[i], usage, CacheHitRate, DaysPerMonth);
            ranked.Add((models[i], c));
            if (c.Total > maxTotal) maxTotal = c.Total;
        }
        ranked.Sort(static (a, b) => a.Cost.Total.CompareTo(b.Cost.Total));

        var selected = ranked[0];
        for (int i = 0; i < ranked.Count; i++)
        {
            if (string.Equals(ranked[i].Model.Id, selectedId, StringComparison.Ordinal))
            {
                selected = ranked[i];
                break;
            }
        }

        // Preset buttons
        var presetNodes = new NodeList();
        foreach (var preset in presets)
        {
            bool active = preset.Usage.Equals(usage);
            var btn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "bg-accent text-accent-foreground"
                        : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                OnClick = _ => UpdateUsage(preset.Usage),
                Children = [new UIText(preset.Label)],
            };
            btn.Attributes["data-slot"] = "arc-llm-cost-calculator-preset";
            presetNodes.Add(btn);
        }

        // Cache switch button
        var cacheBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer",
                usage.Cached
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border-subtle bg-surface-muted text-muted"),
            OnClick = _ => UpdateUsage(usage with { Cached = !usage.Cached }),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Zap, "size-3 shrink-0"),
                new UIText(usage.Cached
                    ? FormattableString.Invariant($"Prompt cache on ({(int)Math.Round(CacheHitRate * 100)}%)")
                    : "Prompt cache off"),
            ],
        };
        cacheBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-cache";

        // Ranked model rows
        var modelRows = new NodeList();
        for (int i = 0; i < ranked.Count; i++)
        {
            var item = ranked[i];
            bool isSel = string.Equals(item.Model.Id, selected.Model.Id, StringComparison.Ordinal);
            int barPct = Math.Clamp((int)Math.Round(item.Cost.Total / maxTotal * 100.0), 3, 100);

            var rowBtn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "flex w-full flex-col gap-1.5 rounded-control border px-3 py-2 text-left transition-colors cursor-pointer",
                    isSel
                        ? "border-accent bg-accent-subtle/60"
                        : "border-border-subtle bg-background/60 hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedId.Value = item.Model.Id;
                    OnSelectedModelChanged?.Invoke(item.Model, item.Cost);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Span
                                    {
                                        Class = "w-4 text-[11px] font-medium text-muted tabular-nums",
                                        Children = [new UIText(FormattableString.Invariant($"#{i + 1}"))],
                                    },
                                    new UIText(item.Model.Name) { Class = "text-xs font-semibold text-foreground" },
                                    new UIText(item.Model.Provider) { Class = "text-[11px] text-muted" },
                                ],
                            },
                            new UIText(FormatMoney(item.Cost.Total) + "/mo") { Class = "text-xs font-semibold text-foreground tabular-nums" },
                        ],
                    },
                    new Div
                    {
                        Class = "h-1.5 w-full overflow-hidden rounded-pill bg-surface-muted",
                        Children =
                        [
                            new Div
                            {
                                Class = isSel ? "h-full rounded-pill bg-accent" : "h-full rounded-pill bg-foreground/35",
                                Style = FormattableString.Invariant($"width: {barPct}%;"),
                            },
                        ],
                    },
                ],
            };
            rowBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-model";
            modelRows.Add(rowBtn);
        }

        var root = new Div
        {
            Children =
            [
                // Header with big monthly total
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-3 border-b border-border-subtle pb-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(Description) { Class = "text-xs text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-end",
                            Children =
                            [
                                new UIText(FormattableString.Invariant($"${selected.Cost.Total:N2}"))
                                {
                                    Class = "text-2xl font-bold tracking-tight text-foreground tabular-nums",
                                },
                                new UIText(FormattableString.Invariant($"{selected.Model.Name} · ${selected.Cost.PerRequest:0.0000}/req"))
                                {
                                    Class = "text-[11px] text-secondary tabular-nums",
                                },
                            ],
                        },
                    ],
                },
                // Presets + cache
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = presetNodes },
                        cacheBtn,
                    ],
                },
                // Stepped sliders
                new Div
                {
                    Class = "grid grid-cols-1 gap-3 sm:grid-cols-3",
                    Children =
                    [
                        BuildStepper("Input tok / req", s_inputStops, usage.InputTokens, v => UpdateUsage(usage with { InputTokens = v })),
                        BuildStepper("Output tok / req", s_outputStops, usage.OutputTokens, v => UpdateUsage(usage with { OutputTokens = v })),
                        BuildStepper("Requests / day", s_requestStops, usage.RequestsPerDay, v => UpdateUsage(usage with { RequestsPerDay = v })),
                    ],
                },
                // Ranked models
                new Div { Class = "flex flex-col gap-2", Children = modelRows },
                // Footer breakdown
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-2.5 text-[11px] text-muted tabular-nums",
                    Children =
                    [
                        new UIText(FormattableString.Invariant(
                            $"Input {FormatMoney(selected.Cost.Input)} · Cached {FormatMoney(selected.Cost.Cached)} · Output {FormatMoney(selected.Cost.Output)}")),
                        new UIText(FormattableString.Invariant(
                            $"Rate: ${selected.Model.Input:0.##} in / ${selected.Model.Output:0.##} out per 1M")),
                    ],
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-llm-cost-calculator",
            "flex w-full max-w-2xl flex-col gap-3.5 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static Div BuildStepper(string label, int[] stops, int current, Action<int> onChange)
    {
        int idx = NearestIndex(stops, current);
        int pct = stops.Length > 1 ? (int)Math.Round(idx * 100.0 / (stops.Length - 1)) : 100;

        var decBtn = new UIButton
        {
            Disabled = idx <= 0,
            Class = "inline-flex size-6 items-center justify-center rounded-pill border border-border-subtle bg-surface text-secondary hover:text-foreground disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                if (idx > 0) onChange(stops[idx - 1]);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Minus, "size-3 shrink-0")],
        };
        decBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-step";

        var incBtn = new UIButton
        {
            Disabled = idx >= stops.Length - 1,
            Class = "inline-flex size-6 items-center justify-center rounded-pill border border-border-subtle bg-surface text-secondary hover:text-foreground disabled:opacity-40 cursor-pointer",
            OnClick = _ =>
            {
                if (idx < stops.Length - 1) onChange(stops[idx + 1]);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3 shrink-0")],
        };
        incBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-step";

        return new Div
        {
            Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/50 p-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-1",
                    Children =
                    [
                        new UIText(label) { Class = "text-[11px] text-muted" },
                        new UIText(current.ToString("N0", CultureInfo.InvariantCulture)) { Class = "text-xs font-semibold text-foreground tabular-nums" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        decBtn,
                        new Div
                        {
                            Class = "h-1.5 flex-1 overflow-hidden rounded-pill bg-border-subtle",
                            Children =
                            [
                                new Div
                                {
                                    Class = "h-full rounded-pill bg-accent",
                                    Style = FormattableString.Invariant($"width: {pct}%;"),
                                },
                            ],
                        },
                        incBtn,
                    ],
                },
            ],
        };
    }
}
