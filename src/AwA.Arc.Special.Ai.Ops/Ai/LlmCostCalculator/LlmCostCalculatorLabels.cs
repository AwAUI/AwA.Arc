using System;
using System.Globalization;
using AwAUI.Localization;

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

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static LlmCostCalculatorLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static LlmCostCalculatorLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static LlmCostCalculatorLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new LlmCostCalculatorLabels
        {
            Title = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Title", d.Title),
            Description = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Description", d.Description),
            Note = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Note", d.Note),
            PerMonth = ArcLocalization.Text(localization, "arc.LlmCostCalculator.PerMonth", d.PerMonth),
            Workload = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Workload", d.Workload),
            Custom = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Custom", d.Custom),
            InputTokens = ArcLocalization.Text(localization, "arc.LlmCostCalculator.InputTokens", d.InputTokens),
            OutputTokens = ArcLocalization.Text(localization, "arc.LlmCostCalculator.OutputTokens", d.OutputTokens),
            RequestsPerDay = ArcLocalization.Text(localization, "arc.LlmCostCalculator.RequestsPerDay", d.RequestsPerDay),
            CacheHitRate = ArcLocalization.Text(localization, "arc.LlmCostCalculator.CacheHitRate", d.CacheHitRate),
            Count = value => ArcLocalization.Text(localization, "arc.LlmCostCalculator.Count", "{0}",
                LlmCostCalculatorMath.Count(value)),
            CachedInput = ArcLocalization.Text(localization, "arc.LlmCostCalculator.CachedInput", d.CachedInput),
            CacheShare = rate => ArcLocalization.Text(localization, "arc.LlmCostCalculator.CacheShare",
                "{0}% at the cache rate",
                Math.Round(Math.Clamp(rate, 0.0, 1.0) * 100.0).ToString("0", CultureInfo.InvariantCulture)),
            CacheSavings = saved => ArcLocalization.Text(localization, "arc.LlmCostCalculator.CacheSavings",
                "Saves {0}/mo with cache", saved),
            ModelList = ArcLocalization.Text(localization, "arc.LlmCostCalculator.ModelList", d.ModelList),
            Row = (name, provider, rank, count, cost) => provider.Length > 0
                ? ArcLocalization.Text(localization, "arc.LlmCostCalculator.RowWithProvider",
                    "{0}, {1}, rank {2} of {3}, {4} a month", name, provider, rank, count, cost)
                : ArcLocalization.Text(localization, "arc.LlmCostCalculator.Row",
                    "{0}, rank {1} of {2}, {3} a month", name, rank, count, cost),
            Selected = (name, provider) => provider.Length > 0
                ? ArcLocalization.Text(localization, "arc.LlmCostCalculator.SelectedWithProvider", "{0} · {1}", name, provider)
                : ArcLocalization.Text(localization, "arc.LlmCostCalculator.Selected", "{0}", name),
            Input = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Input", d.Input),
            Cached = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Cached", d.Cached),
            Output = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Output", d.Output),
            PerRequest = ArcLocalization.Text(localization, "arc.LlmCostCalculator.PerRequest", d.PerRequest),
            PriceLine = (input, cached, output) => cached is null
                ? ArcLocalization.Text(localization, "arc.LlmCostCalculator.PriceLine",
                    "{0} in · {1} out per 1M tokens", input, output)
                : ArcLocalization.Text(localization, "arc.LlmCostCalculator.PriceLineWithCache",
                    "{0} in · {1} cached · {2} out per 1M tokens", input, cached, output),
            Loading = ArcLocalization.Text(localization, "arc.LlmCostCalculator.Loading", d.Loading),
            ErrorTitle = ArcLocalization.Text(localization, "arc.LlmCostCalculator.ErrorTitle", d.ErrorTitle),
            TryAgain = ArcLocalization.Text(localization, "arc.LlmCostCalculator.TryAgain", d.TryAgain),
            EmptyTitle = ArcLocalization.Text(localization, "arc.LlmCostCalculator.EmptyTitle", d.EmptyTitle),
            EmptyText = ArcLocalization.Text(localization, "arc.LlmCostCalculator.EmptyText", d.EmptyText),
            Status = (name, cost, rank, count) => ArcLocalization.Text(localization, "arc.LlmCostCalculator.Status",
                "{0} costs {1} a month, rank {2} of {3}.", name, cost, rank, count),
        };
    }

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
