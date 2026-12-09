using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special;

/// <summary>
/// Trimming-safe locale, number, and ISO 4217 currency formatting for <see cref="ChargeSession"/>
/// (1:1 port of <c>TKCode.Arc.ChargeSessionFormat</c>).
/// </summary>
internal static class ChargeSessionFormat
{
    private static readonly Dictionary<string, (string Symbol, int Digits)> s_currencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = ("$", 2), ["EUR"] = ("€", 2), ["GBP"] = ("£", 2), ["JPY"] = ("¥", 0), ["CNY"] = ("CN¥", 2),
        ["KRW"] = ("₩", 0), ["INR"] = ("₹", 2), ["CAD"] = ("CA$", 2), ["AUD"] = ("A$", 2), ["NZD"] = ("NZ$", 2),
        ["HKD"] = ("HK$", 2), ["TWD"] = ("NT$", 2), ["SGD"] = ("SGD", 2), ["MXN"] = ("MX$", 2), ["BRL"] = ("R$", 2),
        ["CHF"] = ("CHF", 2), ["SEK"] = ("SEK", 2), ["NOK"] = ("NOK", 2), ["DKK"] = ("DKK", 2), ["PLN"] = ("PLN", 2),
        ["ILS"] = ("₪", 2), ["VND"] = ("₫", 0), ["PHP"] = ("₱", 2), ["THB"] = ("THB", 2), ["ZAR"] = ("ZAR", 2),
    };

    private static readonly Dictionary<(string Culture, string Currency, string SymbolOverride), NumberFormatInfo> s_formats = new();

    public static CultureInfo Culture(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return CultureInfo.InvariantCulture;
        }
        try
        {
            return CultureInfo.GetCultureInfo(locale.Trim(), predefinedOnly: true);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
        catch (ArgumentException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    public static string Whole(double value, CultureInfo culture)
        => Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", culture);

    public static string ChargeNumber(double charge, CultureInfo culture)
        => Math.Floor(charge + 1e-9).ToString("0", culture);

    public static string OneDecimal(double value, CultureInfo culture)
        => Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.0", culture);

    public static decimal Cost(double energy, decimal rate, string? currency)
    {
        decimal amount = (decimal)Math.Max(0.0, energy) * rate;
        return Math.Round(amount, Digits(currency), MidpointRounding.AwayFromZero);
    }

    public static string Money(decimal amount, string? currency, CultureInfo culture, string? currencySymbolOverride = null)
        => amount.ToString("C", MoneyFormat(currency, culture, currencySymbolOverride));

    public static int Digits(string? currency)
        => currency is not null && s_currencies.TryGetValue(currency, out var entry) ? entry.Digits : 2;

    private static NumberFormatInfo MoneyFormat(string? currency, CultureInfo culture, string? currencySymbolOverride)
    {
        string code = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
        string symOverride = currencySymbolOverride ?? string.Empty;
        var key = (culture.Name, code, symOverride);
        lock (s_formats)
        {
            if (s_formats.TryGetValue(key, out var cached))
            {
                return cached;
            }
            var format = (NumberFormatInfo)culture.NumberFormat.Clone();
            format.CurrencySymbol = !string.IsNullOrEmpty(symOverride) ? symOverride : Symbol(code, culture);
            format.CurrencyDecimalDigits = Digits(code);
            format = NumberFormatInfo.ReadOnly(format);
            s_formats[key] = format;
            return format;
        }
    }

    private static string Symbol(string code, CultureInfo culture)
    {
        if (!string.IsNullOrEmpty(culture.Name) && RegionCurrency(culture) == code)
        {
            string own = culture.NumberFormat.CurrencySymbol;
            if (!string.IsNullOrEmpty(own) && own != "¤")
            {
                return own;
            }
        }
        return s_currencies.TryGetValue(code, out var entry) ? entry.Symbol : code;
    }

    private static string? RegionCurrency(CultureInfo culture)
    {
        try
        {
            return culture.IsNeutralCulture ? null : new RegionInfo(culture.Name).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
