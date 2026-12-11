using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Per-million-token pricing entry for a model in <see cref="LlmCostCalculator"/>
/// (100% backward compatible with existing AwA.Arc callers and 1:1 with <c>TKCode.Arc.LlmModelPrice</c>).
/// </summary>
public sealed record LlmModelPrice(
    string Id,
    string Name,
    string Provider,
    double Input,
    double Output,
    double? CachedInput = null)
{
    /// <summary>Optional 16px vector mark drawn beside the model name; null renders a provider monogram square.</summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>Optional tint color for <see cref="Mark"/>; null uses the row's secondary text color.</summary>
    public Color? MarkColor { get; init; }

    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>Workload volume inputs for <see cref="LlmCostCalculator"/>.</summary>
public readonly record struct LlmUsage(
    int InputTokens = 4_000,
    int OutputTokens = 800,
    int RequestsPerDay = 2_500,
    bool Cached = true);

/// <summary>Named workload preset button in <see cref="LlmCostCalculator"/>.</summary>
public sealed record LlmUsagePreset(string Id, string Label, LlmUsage Usage);

/// <summary>Computed monthly &amp; per-request cost breakdown in US dollars.</summary>
public readonly record struct LlmCost(
    double Input,
    double Cached,
    double Output,
    double Total,
    double PerRequest)
{
    /// <summary>Alias for <see cref="Cached"/> matching <c>TKCode.Arc.LlmCost.CachedInput</c>.</summary>
    public double CachedInput => Cached;
}

/// <summary>A money figure split for rolling digit reels: the rounded number, decimal count, and compact suffix.</summary>
public readonly record struct LlmCostFigure(double Value, int Decimals, string Suffix)
{
    /// <summary>The figure formatted as US-dollar text (e.g. <c>"$1,234.56"</c>, <c>"$420K"</c>).</summary>
    public string Text => "$" + Value.ToString("N" + Decimals, LlmCostCalculatorMath.UsCulture) + Suffix;
}

internal enum LlmCostCalculatorViewState
{
    List,
    Loading,
    Error,
    Empty,
}

/// <summary>Default curated models and workload presets for <see cref="LlmCostCalculator"/>.</summary>
internal static class LlmCostCalculatorDefaults
{
    public static readonly IReadOnlyList<LlmModelPrice> Models =
    [
        new("gpt-4o-mini", "GPT-4o mini", "OpenAI", 0.15, 0.60, 0.075) { Mark = ArcIcons.Sparkles },
        new("gemini-25-flash", "Gemini 2.5 Flash", "Google", 0.30, 2.50, 0.075) { Mark = ArcIcons.Zap },
        new("claude-haiku", "Claude 3.5 Haiku", "Anthropic", 0.80, 4.00, 0.08) { Mark = ArcIcons.Cpu },
        new("gpt-41", "GPT-4.1", "OpenAI", 2.00, 8.00, 0.50) { Mark = ArcIcons.Sparkles },
        new("claude-sonnet-4", "Claude Sonnet 4", "Anthropic", 3.00, 15.00, 0.30) { Mark = ArcIcons.Brain },
        new("claude-opus-4", "Claude Opus 4", "Anthropic", 15.00, 75.00, 1.50) { Mark = ArcIcons.Brain },
    ];

    public static readonly IReadOnlyList<LlmUsagePreset> Presets =
    [
        new("support", "Support bot", new LlmUsage(2_000, 500, 5_000, true)),
        new("coding", "Code assistant", new LlmUsage(16_000, 1_500, 1_000, true)),
        new("rag", "Document RAG", new LlmUsage(32_000, 800, 2_500, true)),
        new("batch", "Batch classifier", new LlmUsage(4_000, 500, 50_000, false)),
    ];
}
