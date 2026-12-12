using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special;

/// <summary>
/// Money and card-number formatting for <see cref="WalletStack"/>:
/// locale-aware ISO 4217 currency formatting, "+" before inflows and U+2212 ("−") before outflows.
/// </summary>
internal sealed class WalletStackFormat
{
    /// <summary>Typographic minus sign for spending (U+2212).</summary>
    public const string Minus = "−";

    /// <summary>Masked groups printed before the last four digits.</summary>
    public const string Mask = "•••• •••• ••••";

    private static readonly Dictionary<string, (string Symbol, int Digits)> s_currencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = ("$", 2), ["EUR"] = ("€", 2), ["GBP"] = ("£", 2), ["JPY"] = ("¥", 0), ["CNY"] = ("CN¥", 2),
        ["TWD"] = ("NT$", 2), ["HKD"] = ("HK$", 2), ["CAD"] = ("CA$", 2), ["AUD"] = ("A$", 2), ["CHF"] = ("CHF", 2),
        ["KRW"] = ("₩", 0), ["INR"] = ("₹", 2), ["SEK"] = ("SEK", 2), ["NOK"] = ("NOK", 2), ["DKK"] = ("DKK", 2),
        ["BRL"] = ("R$", 2), ["MXN"] = ("MX$", 2), ["SGD"] = ("SGD", 2), ["NZD"] = ("NZ$", 2), ["PLN"] = ("PLN", 2),
    };

    private readonly NumberFormatInfo _format;

    public WalletStackFormat(string? currency, CultureInfo? culture, string? currencySymbolOverride = null)
    {
        Culture = culture ?? global::AwA.Arc.ArcCulture.Get("en-US");
        Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
        _format = (NumberFormatInfo)Culture.NumberFormat.Clone();
        var (symbol, digits) = Resolve(Currency, Culture);
        if (!string.IsNullOrEmpty(currencySymbolOverride))
        {
            symbol = currencySymbolOverride;
        }
        _format.CurrencySymbol = symbol;
        _format.CurrencyDecimalDigits = digits;
        _format.CurrencyNegativePattern = NegativeFor(_format.CurrencyPositivePattern);
    }

    public CultureInfo Culture { get; }

    public string Currency { get; }

    /// <summary>A balance in the currency style ("$2,914.35"; "2.914,35 €" in de-DE).</summary>
    public string Money(decimal value) => value.ToString("C", _format);

    /// <summary>A transaction amount: "+$42.00" for money in, "−$63.27" for spending.</summary>
    public string Signed(decimal value)
    {
        string magnitude = Math.Abs(value).ToString("C", _format);
        return value < 0 ? Minus + magnitude : "+" + magnitude;
    }

    /// <summary>A whole number formatted in the culture (header count).</summary>
    public string Integer(int value) => value.ToString(Culture);

    /// <summary>The printed card number: three masked groups, a space, and the last four digits.</summary>
    public static string CardNumber(string lastFour) => Mask + " " + lastFour;

    private static (string Symbol, int Digits) Resolve(string currency, CultureInfo culture)
    {
        try
        {
            if (!culture.IsNeutralCulture && culture.Name.Length > 0)
            {
                var region = new RegionInfo(culture.Name);
                if (string.Equals(region.ISOCurrencySymbol, currency, StringComparison.OrdinalIgnoreCase))
                {
                    return (culture.NumberFormat.CurrencySymbol, culture.NumberFormat.CurrencyDecimalDigits);
                }
            }
        }
        catch (ArgumentException)
        {
            // Invariant globalization or unknown region: fall back to lookup table.
        }
        return s_currencies.TryGetValue(currency, out var known) ? known : (currency, 2);
    }

    private static int NegativeFor(int positivePattern) => positivePattern switch
    {
        0 => 1, // $n → -$n
        1 => 5, // n$ → -n$
        2 => 9, // $ n → -$ n
        _ => 8, // n $ → -n $
    };
}
