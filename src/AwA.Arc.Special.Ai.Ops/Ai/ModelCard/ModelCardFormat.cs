using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>A number the card rolls: the value, how many decimals it shows, and the text around it.</summary>
internal readonly record struct ModelCardNumberValue(double Value, int Decimals, string? Prefix, string? Suffix)
{
    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>The number as it reads ("$3.00", "1M", "82.1%").</summary>
    public string Text => Prefix + Value.ToString("N" + Decimals, s_en) + Suffix;
}

/// <summary>How a compare row decides which value is better and how it writes the margin.</summary>
internal enum ModelCardCompareKind
{
    /// <summary>Token counts: more is better; percentage below 2x, then multiple ("+25%", "2.5x").</summary>
    Count = 0,

    /// <summary>Prices and costs: less is better; "−20%" below 2x, then "2x".</summary>
    Price = 1,

    /// <summary>Benchmark scores: more is better; difference ("+2.3").</summary>
    Score = 2,

    /// <summary>Knowledge cutoff: later is better; months ("+3 mo").</summary>
    Month = 3,
}

/// <summary>The winner of one compare row (1 = primary, 2 = rival, 0 = neither) and the margin it wins by.</summary>
internal readonly record struct ModelCardVerdict(int Winner, string Margin)
{
    /// <summary>Neither value is better (equal, or one is missing).</summary>
    public static ModelCardVerdict Even => new(0, string.Empty);
}

/// <summary>
/// Pure formatting and arithmetic of <see cref="ModelCard"/> (1:1 port of <c>TKCode.Arc.ModelCardFormat</c>):
/// token counts, ISO months, prices, geometric volume stops, ranks, and compare verdicts/margins.
/// </summary>
internal static class ModelCardFormat
{
    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>The nine geometric monthly token volumes the slider steps through.</summary>
    public static readonly long[] VolumeStops =
    [
        1_000_000,
        5_000_000,
        10_000_000,
        25_000_000,
        50_000_000,
        100_000_000,
        250_000_000,
        500_000_000,
        1_000_000_000,
    ];

    /// <summary>Approximate pages per token (1M tokens ≈ 1,500 pages).</summary>
    public const double PagesPerToken = 0.0015;

    /// <summary>Returns the stop index nearest to <paramref name="tokens"/> on a log scale.</summary>
    public static int SnapIndex(long tokens)
    {
        if (tokens <= VolumeStops[0])
        {
            return 0;
        }
        double log = Math.Log(tokens);
        int best = 0;
        double distance = double.MaxValue;
        for (int i = 0; i < VolumeStops.Length; i++)
        {
            double d = Math.Abs(Math.Log(VolumeStops[i]) - log);
            if (d < distance)
            {
                distance = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Snaps <paramref name="tokens"/> to the nearest stop in <see cref="VolumeStops"/>.</summary>
    public static long SnapTokens(long tokens) => VolumeStops[SnapIndex(tokens)];

    /// <summary>A token count as a rolling number: 1_000_000 -> 1 "M", 64_000 -> 64 "K", 1_050_000 -> 1.05 "M".</summary>
    public static ModelCardNumberValue Tokens(long tokens)
    {
        var (scaled, suffix) = tokens switch
        {
            >= 1_000_000_000 => (tokens / 1e9, "B"),
            >= 1_000_000 => (tokens / 1e6, "M"),
            >= 1_000 => (tokens / 1e3, "K"),
            _ => ((double)tokens, string.Empty),
        };
        int decimals = 0;
        while (decimals < 2 && Math.Abs(scaled - Math.Round(scaled, decimals)) > 1e-9)
        {
            decimals++;
        }
        return new ModelCardNumberValue(Math.Round(scaled, decimals), decimals, null, suffix);
    }

    /// <summary>A token count as text ("1M", "64K").</summary>
    public static string TokensText(long tokens) => Tokens(tokens).Text;

    /// <summary>Formats an ISO month ("2026-03") as "Mar 2026"; anything else as-is.</summary>
    public static string Month(string? cutoff, string notListed)
    {
        if (string.IsNullOrWhiteSpace(cutoff))
        {
            return notListed;
        }
        return TryMonth(cutoff, out var month) ? month.ToString("MMM yyyy", s_en) : cutoff;
    }

    /// <summary>Parses "yyyy-MM".</summary>
    public static bool TryMonth(string? cutoff, out DateTime month)
        => DateTime.TryParseExact(cutoff?.Trim(), "yyyy-MM", s_en, DateTimeStyles.None, out month);

    /// <summary>Returns the symbol written before prices in <paramref name="currency"/> (unknown codes append a space).</summary>
    public static string CurrencyPrefix(string? currency) => (currency ?? "USD").ToUpperInvariant() switch
    {
        "USD" => "$",
        "EUR" => "€",
        "GBP" => "£",
        "JPY" => "¥",
        "CNY" => "¥",
        "INR" => "₹",
        "KRW" => "₩",
        var code => code + " ",
    };

    /// <summary>A price per million tokens: two decimals, three when sub-cent ("$0.075").</summary>
    public static ModelCardNumberValue Price(double price, string? currency)
    {
        int decimals = Math.Abs(price * 100.0 - Math.Round(price * 100.0)) > 1e-6 ? 3 : 2;
        return new ModelCardNumberValue(Math.Round(price, decimals), decimals, CurrencyPrefix(currency), null);
    }

    /// <summary>The estimated monthly cost: two decimals below 10,000, none above.</summary>
    public static ModelCardNumberValue Cost(double cost, string? currency, string? suffix = null)
    {
        int decimals = cost >= 10_000.0 ? 0 : 2;
        return new ModelCardNumberValue(Math.Round(cost, decimals), decimals, CurrencyPrefix(currency), suffix);
    }

    /// <summary>
    /// Monthly cost for <paramref name="tokens"/> when <paramref name="inputShare"/> is billed at the input price
    /// and the remainder at the output price; null without pricing.
    /// </summary>
    public static double? MonthlyCost(ModelCardModel? model, long tokens, double inputShare)
    {
        if (model?.Pricing is not { } pricing)
        {
            return null;
        }
        double share = Math.Clamp(double.IsFinite(inputShare) ? inputShare : 0.75, 0.0, 1.0);
        double millions = tokens / 1e6;
        return millions * (share * pricing.Input + (1.0 - share) * pricing.Output);
    }

    /// <summary>Approximate pages a context window holds.</summary>
    public static double Pages(long tokens) => Math.Round(tokens * PagesPerToken);

    /// <summary>A benchmark score with its unit ("82.1%").</summary>
    public static ModelCardNumberValue Score(double score, ModelCardBenchmark benchmark)
        => new(Math.Round(score, 1), 1, null, benchmark.Unit);

    /// <summary>Rank of <paramref name="score"/> among <paramref name="all"/> (1 is best; ties share the better rank).</summary>
    public static int Rank(double score, IReadOnlyList<double> all)
    {
        int better = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] > score + 1e-9)
            {
                better++;
            }
        }
        return better + 1;
    }

    /// <summary>Score difference formatted to up to 1 decimal ("2.3", "12").</summary>
    public static string Points(double difference)
        => Math.Round(Math.Abs(difference), 1).ToString("0.#", s_en);

    /// <summary>Determines which of two values is better (1 = first, 2 = second, 0 = neither) and the margin.</summary>
    public static ModelCardVerdict Compare(double? first, double? second, ModelCardCompareKind kind)
    {
        if (first is not { } a || second is not { } b || Math.Abs(a - b) < 1e-9)
        {
            return ModelCardVerdict.Even;
        }
        bool lowerWins = kind == ModelCardCompareKind.Price;
        bool firstWins = lowerWins ? a < b : a > b;
        double better = firstWins ? a : b;
        double worse = firstWins ? b : a;
        return new ModelCardVerdict(firstWins ? 1 : 2, Margin(better, worse, kind));
    }

    /// <summary>Formats the winning margin: "+2.3", "−20%", "+25%", "2x", "+3 mo".</summary>
    public static string Margin(double better, double worse, ModelCardCompareKind kind)
    {
        switch (kind)
        {
            case ModelCardCompareKind.Score:
                return "+" + Points(better - worse);
            case ModelCardCompareKind.Month:
                return "+" + Math.Round(Math.Abs(better - worse)).ToString("0", s_en) + " mo";
            case ModelCardCompareKind.Price:
                if (better <= 0.0)
                {
                    return worse > 0.0 ? "−100%" : string.Empty;
                }
                if (worse / better >= 2.0)
                {
                    return Multiple(worse / better);
                }
                return "−" + Math.Round((worse - better) / worse * 100.0).ToString("0", s_en) + "%";
            default:
                if (worse <= 0.0)
                {
                    return string.Empty;
                }
                if (better / worse >= 2.0)
                {
                    return Multiple(better / worse);
                }
                return "+" + Math.Round((better - worse) / worse * 100.0).ToString("0", s_en) + "%";
        }
    }

    private static string Multiple(double ratio)
        => (ratio >= 10.0 ? Math.Round(ratio) : Math.Round(ratio, 1)).ToString("0.#", s_en) + "x";

    /// <summary>Converts an ISO month ("yyyy-MM") to an ordinal month number for comparison, or null if not ISO.</summary>
    public static double? MonthNumber(string? cutoff)
        => TryMonth(cutoff, out var month) ? month.Year * 12 + month.Month - 1 : null;
}
