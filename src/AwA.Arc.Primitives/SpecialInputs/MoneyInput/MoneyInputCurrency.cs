using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc;

/// <summary>Formatting style for negative monetary values in <see cref="MoneyInput"/> and <see cref="MoneyCurrencies"/>.</summary>
public enum MoneyNegativeStyle
{
    /// <summary>Prefixes a leading minus sign (e.g. "-$1,234.50").</summary>
    Minus,

    /// <summary>Wraps the formatted amount in accounting parentheses (e.g. "($1,234.50)").</summary>
    Parentheses,

    /// <summary>Prefixes a leading minus sign and highlights the value in the danger/red accent color.</summary>
    RedAccent,

    /// <summary>Wraps the amount in accounting parentheses and highlights it in the danger/red accent color.</summary>
    ParenthesesRed,
}

/// <summary>Currency metadata resolved for <see cref="MoneyInput"/>.</summary>
public sealed record MoneyCurrencyInfo(string Code, string Symbol, int Digits, string Name);

/// <summary>
/// Built-in ISO 4217 currency catalog and minor-unit helpers for <see cref="MoneyInput"/>.
/// 1:1 fidelity with official <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputCurrency.cs</c>
/// plus full 0-, 2-, and 3-decimal ISO 4217 coverage and backward-compatible static API.
/// </summary>
public static class MoneyCurrencies
{
    private static readonly MoneyCurrencyInfo[] s_catalog =
    [
        new("USD", "$", 2, "US Dollar"),
        new("EUR", "€", 2, "Euro"),
        new("GBP", "£", 2, "British Pound"),
        new("JPY", "¥", 0, "Japanese Yen"),
        new("CAD", "$", 2, "Canadian Dollar"),
        new("AUD", "$", 2, "Australian Dollar"),
        new("CHF", "CHF", 2, "Swiss Franc"),
        new("INR", "₹", 2, "Indian Rupee"),
        new("CNY", "¥", 2, "Chinese Yuan"),
        new("HKD", "$", 2, "Hong Kong Dollar"),
        new("NZD", "$", 2, "New Zealand Dollar"),
        new("SGD", "$", 2, "Singapore Dollar"),
        new("SEK", "kr", 2, "Swedish Krona"),
        new("NOK", "kr", 2, "Norwegian Krone"),
        new("DKK", "kr", 2, "Danish Krone"),
        new("ISK", "kr", 0, "Icelandic Króna"),
        new("PLN", "zł", 2, "Polish Zloty"),
        new("CZK", "Kč", 2, "Czech Koruna"),
        new("HUF", "Ft", 2, "Hungarian Forint"),
        new("KRW", "₩", 0, "South Korean Won"),
        new("TWD", "$", 2, "New Taiwan Dollar"),
        new("THB", "฿", 2, "Thai Baht"),
        new("IDR", "Rp", 2, "Indonesian Rupiah"),
        new("MYR", "RM", 2, "Malaysian Ringgit"),
        new("PHP", "₱", 2, "Philippine Peso"),
        new("VND", "₫", 0, "Vietnamese Dong"),
        new("MXN", "$", 2, "Mexican Peso"),
        new("BRL", "R$", 2, "Brazilian Real"),
        new("CLP", "$", 0, "Chilean Peso"),
        new("COP", "$", 2, "Colombian Peso"),
        new("ZAR", "R", 2, "South African Rand"),
        new("TRY", "₺", 2, "Turkish Lira"),
        new("ILS", "₪", 2, "Israeli New Shekel"),
        new("AED", "AED", 2, "UAE Dirham"),
        new("SAR", "SAR", 2, "Saudi Riyal"),
        new("KWD", "KWD", 3, "Kuwaiti Dinar"),
        new("BHD", "BHD", 3, "Bahraini Dinar"),
        new("OMR", "OMR", 3, "Omani Rial"),
        new("JOD", "JOD", 3, "Jordanian Dinar"),
        new("TND", "TND", 3, "Tunisian Dinar"),
        new("EGP", "E£", 2, "Egyptian Pound"),
        new("NGN", "₦", 2, "Nigerian Naira"),
        new("UAH", "₴", 2, "Ukrainian Hryvnia"),
        new("RUB", "₽", 2, "Russian Ruble"),
    ];

    private static readonly Dictionary<string, MoneyCurrencyInfo> s_map = Build(s_catalog);
    private static readonly ConcurrentDictionary<string, MoneyCurrencyInfo> s_fallbacks = new(StringComparer.Ordinal);
    private static readonly CultureInfo s_defaultCulture = ResolveDefaultCulture();

    /// <summary>Default currency menu codes (matches official TKCode.Arc default 8).</summary>
    public static IReadOnlyList<string> DefaultCodes { get; } =
        Array.AsReadOnly(["USD", "EUR", "GBP", "JPY", "CAD", "AUD", "CHF", "INR"]);

    /// <summary>All built-in ISO 4217 currency codes in the catalog.</summary>
    public static IReadOnlyList<string> AllCodes { get; } = BuildAllCodes(s_catalog);

    /// <summary>Default en-US culture (never ambient current culture, matching TKCode.Arc).</summary>
    internal static CultureInfo DefaultCulture => s_defaultCulture;

    /// <summary>Looks up a currency by ISO 4217 code (case-insensitive); falls back to .NET region data, then 2-decimal descriptor.</summary>
    public static MoneyCurrencyInfo Lookup(string? code)
    {
        string norm = string.IsNullOrWhiteSpace(code) ? "USD" : code.Trim().ToUpperInvariant();
        if (s_map.TryGetValue(norm, out var info))
        {
            return info;
        }
        return s_fallbacks.GetOrAdd(norm, FromRegions);
    }

    /// <summary>Resolves a culture-aware currency descriptor with cached formatters and CLDR spacing.</summary>
    public static MoneyInputCurrencyInfo Resolve(string? code, CultureInfo? culture = null)
        => MoneyInputCurrencyInfo.Get(code, culture ?? s_defaultCulture);

    /// <summary>Converts major units (e.g. 12.50 USD) to integer minor units (e.g. 1250 cents).</summary>
    public static long ToMinorUnits(decimal amount, string? currencyCode)
        => ToMinorUnits(amount, currencyCode, MidpointRounding.AwayFromZero);

    /// <summary>Converts major units to integer minor units using the specified <see cref="MidpointRounding"/> strategy.</summary>
    public static long ToMinorUnits(decimal amount, string? currencyCode, MidpointRounding rounding)
    {
        int digits = Lookup(currencyCode).Digits;
        decimal factor = MoneyInputDraft.Pow10(digits);
        return (long)Math.Round(amount * factor, 0, rounding);
    }

    /// <summary>Converts integer minor units (e.g. 1250 cents) to major units (e.g. 12.50 USD).</summary>
    public static decimal FromMinorUnits(long minorUnits, string? currencyCode)
    {
        int digits = Lookup(currencyCode).Digits;
        return minorUnits / MoneyInputDraft.Pow10(digits);
    }

    /// <summary>Formats a monetary amount with symbol, sign preservation, and fixed minor digits.</summary>
    public static string Format(decimal amount, string? currencyCode, CultureInfo? culture = null)
    {
        var info = MoneyInputCurrencyInfo.Get(currencyCode, culture ?? s_defaultCulture);
        return info.Format(amount);
    }

    /// <summary>Formats a monetary amount with explicit negative style, optional display precision, and rounding mode.</summary>
    public static string Format(
        decimal amount,
        string? currencyCode,
        MoneyNegativeStyle negativeStyle,
        int? displayDigits = null,
        MidpointRounding rounding = MidpointRounding.AwayFromZero,
        CultureInfo? culture = null)
    {
        var info = MoneyInputCurrencyInfo.Get(currencyCode, culture ?? s_defaultCulture);
        return info.Format(amount, negativeStyle, displayDigits, rounding);
    }

    /// <summary>Formats a whole-unit amount for quick-add chips (e.g. "$10", "¥1,000").</summary>
    public static string FormatWhole(decimal amount, string? currencyCode, CultureInfo? culture = null)
    {
        var info = MoneyInputCurrencyInfo.Get(currencyCode, culture ?? s_defaultCulture);
        return info.FormatWhole(amount);
    }

    private static CultureInfo ResolveDefaultCulture()
    {
        try
        {
            return global::AwA.Arc.ArcCulture.Get("en-US");
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static MoneyCurrencyInfo FromRegions(string code)
    {
        try
        {
            foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
            {
                RegionInfo region;
                try
                {
                    region = new RegionInfo(culture.Name);
                }
                catch (ArgumentException)
                {
                    continue;
                }

                if (string.Equals(region.ISOCurrencySymbol, code, StringComparison.OrdinalIgnoreCase))
                {
                    return new MoneyCurrencyInfo(code, code, culture.NumberFormat.CurrencyDecimalDigits, region.CurrencyEnglishName);
                }
            }
        }
        catch (Exception ex) when (ex is CultureNotFoundException or NotSupportedException or PlatformNotSupportedException)
        {
            // Invariant globalization: no region data, keep the code.
        }

        return new MoneyCurrencyInfo(code, code, 2, code);
    }

    private static Dictionary<string, MoneyCurrencyInfo> Build(MoneyCurrencyInfo[] items)
    {
        var map = new Dictionary<string, MoneyCurrencyInfo>(items.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Length; i++)
        {
            map[items[i].Code] = items[i];
        }
        return map;
    }

    private static IReadOnlyList<string> BuildAllCodes(MoneyCurrencyInfo[] items)
    {
        var codes = new string[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            codes[i] = items[i].Code;
        }
        return Array.AsReadOnly(codes);
    }
}

/// <summary>
/// A currency resolved for a culture: narrow symbol and placement (prefix vs suffix), minor digits,
/// display name, and cached full/whole formatters with CLDR currency spacing.
/// 1:1 port of <c>TKCode.Arc.MoneyInputCurrencyInfo</c>.
/// </summary>
public sealed class MoneyInputCurrencyInfo
{
    private static readonly ConcurrentDictionary<(string Culture, string Code), MoneyInputCurrencyInfo> s_cache = new();

    private readonly NumberFormatInfo _numbers;
    private readonly int _pattern;

    private MoneyInputCurrencyInfo(MoneyCurrencyInfo entry, CultureInfo culture)
    {
        Code = entry.Code;
        Symbol = entry.Symbol;
        Digits = entry.Digits;
        Name = entry.Name.Length > 0
            ? char.ToUpper(entry.Name[0], CultureInfo.InvariantCulture) + entry.Name[1..]
            : entry.Code;
        _numbers = culture.NumberFormat;
        _pattern = _numbers.CurrencyPositivePattern;
        IsSuffix = _pattern is 1 or 3;
        MinorFactor = MoneyInputDraft.Pow10(Digits);
        GroupSeparator = _numbers.NumberGroupSeparator is { Length: > 0 } g ? g[0] : ',';
        DecimalSeparator = _numbers.NumberDecimalSeparator is { Length: > 0 } d ? d[0] : '.';
    }

    /// <summary>ISO 4217 code ("USD").</summary>
    public string Code { get; }

    /// <summary>Narrow symbol ("$", "€", "CHF").</summary>
    public string Symbol { get; }

    /// <summary>Minor digits (0 for JPY/KRW, 2 for USD/EUR, 3 for KWD/BHD).</summary>
    public int Digits { get; }

    /// <summary>English display name ("US Dollar").</summary>
    public string Name { get; }

    /// <summary>True when the culture writes the symbol after the amount (e.g. de-DE).</summary>
    public bool IsSuffix { get; }

    /// <summary>10^Digits.</summary>
    public decimal MinorFactor { get; }

    /// <summary>Culture thousands group separator character.</summary>
    public char GroupSeparator { get; }

    /// <summary>Culture decimal separator character.</summary>
    public char DecimalSeparator { get; }

    /// <summary>Gets or creates the cached culture-resolved descriptor for <paramref name="code"/>.</summary>
    public static MoneyInputCurrencyInfo Get(string? code, CultureInfo culture)
    {
        var entry = MoneyCurrencies.Lookup(code);
        return s_cache.GetOrAdd(
            (culture.Name, entry.Code),
            static (_, state) => new MoneyInputCurrencyInfo(state.entry, state.culture),
            (entry, culture));
    }

    /// <summary>The full currency string of a major amount ("$1,234.50" or "-$1,234.50"), preserving negative sign.</summary>
    public string Format(decimal major)
        => Format(major, MoneyNegativeStyle.Minus, Digits, MidpointRounding.AwayFromZero);

    /// <summary>Formats a major amount with explicit negative presentation style, display precision, and rounding mode.</summary>
    public string Format(
        decimal major,
        MoneyNegativeStyle negativeStyle,
        int? displayDigits = null,
        MidpointRounding rounding = MidpointRounding.AwayFromZero)
    {
        int digits = Math.Max(0, displayDigits ?? Digits);
        decimal rounded = Math.Round(major, digits, rounding);
        bool isNegative = rounded < 0m;
        decimal abs = isNegative ? -rounded : rounded;
        string composed = Compose(abs.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), _numbers));
        if (!isNegative)
        {
            return composed;
        }
        return negativeStyle is MoneyNegativeStyle.Parentheses or MoneyNegativeStyle.ParenthesesRed
            ? "(" + composed + ")"
            : "-" + composed;
    }

    /// <summary>The amount in minor units as a full currency string; empty for null.</summary>
    public string FormatMinor(decimal? minor)
        => minor is { } value ? Format(value / MinorFactor) : string.Empty;

    /// <summary>A whole-unit currency string ("$10" or "-$10"), used by quick-add chips.</summary>
    public string FormatWhole(decimal major)
    {
        decimal rounded = Math.Round(major, 0, MidpointRounding.AwayFromZero);
        bool isNegative = rounded < 0m;
        decimal abs = isNegative ? -rounded : rounded;
        string composed = Compose(abs.ToString("N0", _numbers));
        return isNegative ? "-" + composed : composed;
    }

    private string Compose(string number)
    {
        var builder = new StringBuilder(number.Length + Symbol.Length + 1);
        if (IsSuffix)
        {
            builder.Append(number);
            if (_pattern == 3 || (Symbol.Length > 0 && NeedsSpacing(Symbol[0])))
            {
                builder.Append('\u00A0');
            }
            builder.Append(Symbol);
        }
        else
        {
            builder.Append(Symbol);
            if (_pattern == 2 || (Symbol.Length > 0 && NeedsSpacing(Symbol[^1])))
            {
                builder.Append('\u00A0');
            }
            builder.Append(number);
        }
        return builder.ToString();
    }

    private static bool NeedsSpacing(char adjacent)
        => char.GetUnicodeCategory(adjacent) is not (UnicodeCategory.CurrencySymbol or UnicodeCategory.SpaceSeparator);
}
