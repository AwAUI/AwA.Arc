using System;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Exact 1:1 number formats of official <c>TKCode.Arc.ContextWindowFormat</c>:
/// token counts as "996", "4.1K", "2K", "509K", "1M"; legend percentages with one decimal below 10%
/// ("0.4%", "1.0%") and whole above ("10%", "93%"); header percentage whole and able to exceed 100.
/// All rounding uses <see cref="MidpointRounding.AwayFromZero"/>, never banker's rounding.
/// </summary>
internal static class ContextWindowFormat
{
    private const long KiloTenths = 1L << 40;
    private const long Kilo = 2L << 40;
    private const long Mega = 3L << 40;

    /// <summary>A token count: below 1,000 whole, below 10K one decimal of K without trailing ".0", below 1M whole K, then M.</summary>
    public static string Tokens(double value)
    {
        long key = TokensKey(value);
        return key switch
        {
            < KiloTenths => key.ToString(CultureInfo.InvariantCulture),
            < Kilo => Tenths(key - KiloTenths) + "K",
            < Mega => (key - Kilo).ToString(CultureInfo.InvariantCulture) + "K",
            _ => Tenths(key - Mega) + "M",
        };
    }

    /// <summary>Equal for two values iff <see cref="Tokens"/> produces the same string (zero-alloc dirty check).</summary>
    public static long TokensKey(double value)
    {
        double v = double.IsFinite(value) && value > 0.0 ? value : 0.0;
        long whole = Round(v);
        if (whole < 1000)
        {
            return whole;
        }
        long tenths = Round(v / 100.0);
        if (tenths < 100)
        {
            return KiloTenths + tenths;
        }
        long kilo = Round(v / 1000.0);
        if (kilo < 1000)
        {
            return Kilo + kilo;
        }
        return Mega + Round(v / 100_000.0);
    }

    /// <summary>Legend percentage: 1 decimal (kept even when .0) below 10%, whole integer from 10% up.</summary>
    public static string LegendPercent(double tokens, double window)
    {
        long key = LegendPercentKey(tokens, window);
        return key < 100
            ? Tenths(key, keepZero: true) + "%"
            : (key - 100 + 10).ToString(CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>Equal for two values iff <see cref="LegendPercent"/> produces the same string.</summary>
    public static long LegendPercentKey(double tokens, double window)
    {
        double p = Percent(tokens, window);
        long tenths = Round(p * 10.0);
        if (tenths < 100)
        {
            return tenths;
        }
        return 100 + Math.Max(0, Round(p) - 10);
    }

    /// <summary>Header percentage of the window used: whole number, can exceed 100 on overflow.</summary>
    public static long HeaderPercent(double used, double window) => Round(Percent(used, window));

    /// <summary>Header percentage text ("43%", "112%").</summary>
    public static string HeaderPercentText(double used, double window)
        => HeaderPercent(used, window).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>Threshold as a whole integer percent ("80").</summary>
    public static int ThresholdPercent(double threshold) => (int)Round(threshold * 100.0);

    private static double Percent(double part, double whole)
        => whole > 0.0 && double.IsFinite(part) && part > 0.0 ? part / whole * 100.0 : 0.0;

    /// <summary>Half away from zero as a whole 64-bit integer.</summary>
    public static long Round(double value) => (long)Math.Round(value, MidpointRounding.AwayFromZero);

    private static string Tenths(long tenths, bool keepZero = false)
    {
        long whole = tenths / 10;
        long fraction = tenths % 10;
        if (fraction == 0 && !keepZero)
        {
            return whole.ToString(CultureInfo.InvariantCulture);
        }
        return whole.ToString(CultureInfo.InvariantCulture) + "." + fraction.ToString(CultureInfo.InvariantCulture);
    }
}
