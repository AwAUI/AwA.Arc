using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="LlmCostCalculator"/> shows or speaks, in English by default
/// (1:1 port of official <c>TKCode.Arc.LlmCostCalculatorLabels</c>).
/// Replace the whole object to localize or reword; counts, prices, and sentences are format functions.
/// </summary>
public sealed class LlmCostCalculatorLabels
{
    /// <summary>The English defaults.</summary>
    public static LlmCostCalculatorLabels Default { get; } = new();

    /// <summary>The heading, unless <see cref="LlmCostCalculator.Title"/> is explicitly set.</summary>
    public string Title { get; init; } = "Estimated monthly cost";

    /// <summary>The line under the heading, unless <see cref="LlmCostCalculator.Description"/> is explicitly set.</summary>
    public string Description { get; init; } = "List API prices per 1M tokens · 30-day month";

    /// <summary>The fine print, unless <see cref="LlmCostCalculator.Note"/> is explicitly set.</summary>
    public string Note { get; init; } = "An estimate, not a quote. Calculated on this device, nothing was sent.";

    /// <summary>The unit after the large total.</summary>
    public string PerMonth { get; init; } = "/mo";

    /// <summary>The accessible name of the presets row.</summary>
    public string Workload { get; init; } = "Workload";

    /// <summary>The segment that lights up when the sliders match no preset.</summary>
    public string Custom { get; init; } = "Custom";

    /// <summary>The input tokens per request slider label.</summary>
    public string InputTokens { get; init; } = "Input tokens";

    /// <summary>The output tokens per request slider label.</summary>
    public string OutputTokens { get; init; } = "Output tokens";

    /// <summary>The requests per day slider label.</summary>
    public string RequestsPerDay { get; init; } = "Requests per day";

    /// <summary>The prompt cache hit rate percentage slider label.</summary>
    public string CacheHitRate { get; init; } = "Cache hit rate";

    /// <summary>Formats a slider's token or request count (e.g. <c>"16,000"</c>).</summary>
    public Func<int, string> Count { get; init; } = static value => LlmCostCalculatorMath.Count(value);

    /// <summary>The cache switch label.</summary>
    public string CachedInput { get; init; } = "Cached input";

    /// <summary>The note beside the cache switch, from the cache hit rate (0 to 1): <c>"60% at the cache rate"</c>.</summary>
    public Func<double, string> CacheShare { get; init; } =
        static rate => $"{Math.Round(Math.Clamp(rate, 0.0, 1.0) * 100.0):0}% at the cache rate";

    /// <summary>Formats cache savings callout from the saved monthly amount (already formatted): <c>"Saves $420/mo"</c>.</summary>
    public Func<string, string> CacheSavings { get; init; } =
        static saved => $"Saves {saved}/mo with cache";

    /// <summary>The accessible name of the ranked model list.</summary>
    public string ModelList { get; init; } = "Models ranked by monthly cost, lowest first";

    /// <summary>A row's accessible name, from model, provider, 1-based rank, model count, and monthly cost.</summary>
    public Func<string, string, int, int, string, string> Row { get; init; } =
        static (name, provider, rank, count, cost) => provider.Length > 0
            ? $"{name}, {provider}, rank {rank} of {count}, {cost} a month"
            : $"{name}, rank {rank} of {count}, {cost} a month";

    /// <summary>The selected model subtitle under the total: <c>"{name} · {provider}"</c>.</summary>
    public Func<string, string, string> Selected { get; init; } =
        static (name, provider) => provider.Length > 0 ? $"{name} · {provider}" : name;

    /// <summary>The breakdown label for uncached input.</summary>
    public string Input { get; init; } = "Input";

    /// <summary>The breakdown label for cached input.</summary>
    public string Cached { get; init; } = "Cached";

    /// <summary>The breakdown label for output.</summary>
    public string Output { get; init; } = "Output";

    /// <summary>The breakdown label for per-request cost.</summary>
    public string PerRequest { get; init; } = "Per request";

    /// <summary>The selected model's price line from input, optional cached input, and output prices.</summary>
    public Func<string, string?, string, string> PriceLine { get; init; } =
        static (input, cached, output) => cached is null
            ? $"{input} in · {output} out per 1M tokens"
            : $"{input} in · {cached} cached · {output} out per 1M tokens";

    /// <summary>The accessible name of the list area while prices load.</summary>
    public string Loading { get; init; } = "Loading prices";

    /// <summary>The error state's heading.</summary>
    public string ErrorTitle { get; init; } = "Prices did not load";

    /// <summary>The error state's retry button text.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The empty state's heading.</summary>
    public string EmptyTitle { get; init; } = "No models to compare";

    /// <summary>The empty state's description.</summary>
    public string EmptyText { get; init; } = "Add models with their prices to see them ranked.";

    /// <summary>What the status region announces once the numbers settle (450 ms debounce).</summary>
    public Func<string, string, int, int, string> Status { get; init; } =
        static (name, cost, rank, count) => $"{name} costs {cost} a month, rank {rank} of {count}.";
}
