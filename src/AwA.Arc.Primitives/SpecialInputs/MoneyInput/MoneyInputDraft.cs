using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc;

/// <summary>One character column of the painted amount: keyed by place value so 9 → 10 keeps the ones column.</summary>
/// <param name="Rank">Column key and order: <c>i&lt;p&gt;</c> = -2p, <c>g&lt;p&gt;</c> = -2p + 1, <c>d</c> = 1000, <c>f&lt;n&gt;</c> = 1001 + n.</param>
/// <param name="Char">The character shown.</param>
/// <param name="Ghost">Missing cents and the "0" of an empty amount wait as faint ghosts that hold their width.</param>
public readonly record struct MoneyInputPart(int Rank, char Char, bool Ghost);

/// <summary>
/// Caret-preserving live grouping draft engine, 1:1 port of official <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputDraft.cs</c>.
/// A draft is the amount as typed in canonical form (digits with an optional ".", e.g. "1234.5");
/// display adds grouping and the culture's decimal; caret is restored after the same count of significant characters.
/// </summary>
public static class MoneyInputDraft
{
    /// <summary>At most 12 integer digits (Arc <c>MAX_INTEGER_DIGITS</c>).</summary>
    public const int MaxIntegerDigits = 12;

    /// <summary>Computes 10^<paramref name="digits"/> exactly as decimal.</summary>
    public static decimal Pow10(int digits)
    {
        decimal result = 1m;
        for (int i = 0; i < digits; i++)
        {
            result *= 10m;
        }
        return result;
    }

    /// <summary>Converts a canonical draft (preserving optional leading '-') to minor units, or null when empty.</summary>
    public static decimal? ToMinor(string draft, int digits)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return null;
        }
        bool isNegative = draft[0] == '-';
        string unsigned = isNegative ? draft[1..] : draft;
        if (unsigned.Length == 0)
        {
            return null;
        }
        int dot = unsigned.IndexOf('.');
        string whole = dot < 0 ? unsigned : unsigned[..dot];
        string fraction = dot < 0 ? string.Empty : unsigned[(dot + 1)..];
        decimal wholeValue = whole.Length == 0 ? 0m : decimal.Parse(whole, NumberStyles.None, CultureInfo.InvariantCulture);
        string padded = digits > 0
            ? (fraction.Length >= digits ? fraction[..digits] : fraction.PadRight(digits, '0'))
            : string.Empty;
        decimal fractionValue = padded.Length == 0 ? 0m : decimal.Parse(padded, NumberStyles.None, CultureInfo.InvariantCulture);
        decimal result = wholeValue * Pow10(digits) + fractionValue;
        return isNegative && result != 0m ? -result : result;
    }

    /// <summary>Builds a settled canonical draft from minor units ("" for null), preserving negative sign.</summary>
    public static string FromMinor(decimal? minor, int digits)
        => FromMinor(minor, digits, MidpointRounding.AwayFromZero);

    /// <summary>Builds a settled canonical draft from minor units using <paramref name="rounding"/>, preserving negative sign.</summary>
    public static string FromMinor(decimal? minor, int digits, MidpointRounding rounding)
    {
        if (minor is not { } value)
        {
            return string.Empty;
        }
        decimal rounded = Math.Round(value, 0, rounding);
        bool isNegative = rounded < 0m;
        decimal abs = isNegative ? -rounded : rounded;
        string text = abs
            .ToString("0", CultureInfo.InvariantCulture)
            .PadLeft(digits + 1, '0');
        string core = digits > 0 ? $"{text[..^digits]}.{text[^digits..]}" : text;
        return isNegative ? "-" + core : core;
    }

    /// <summary>Converts a major-unit decimal value into a settled canonical draft, preserving negative sign.</summary>
    public static string FromMajor(decimal? major, int digits)
        => FromMajor(major, digits, MidpointRounding.AwayFromZero);

    /// <summary>Converts a major-unit decimal value into a settled canonical draft using <paramref name="rounding"/>.</summary>
    public static string FromMajor(decimal? major, int digits, MidpointRounding rounding)
    {
        if (major is not { } value)
        {
            return string.Empty;
        }
        try
        {
            decimal minor = Math.Round(value * Pow10(digits), 0, rounding);
            return FromMinor(minor, digits, rounding);
        }
        catch (OverflowException)
        {
            return string.Empty;
        }
    }

    /// <summary>Settles a draft: pads fraction to currency minor digits and strips leading zeros.</summary>
    public static string Settle(string draft, int digits)
        => Settle(draft, digits, MidpointRounding.AwayFromZero);

    /// <summary>Settles a draft using <paramref name="rounding"/>.</summary>
    public static string Settle(string draft, int digits, MidpointRounding rounding)
        => string.IsNullOrEmpty(draft) ? string.Empty : FromMinor(ToMinor(draft, digits), digits, rounding);

    /// <summary>Carries an amount across currencies with different minor units, preserving the major amount and sign.</summary>
    public static string Convert(string draft, int digits)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return string.Empty;
        }
        bool isNegative = draft[0] == '-';
        string unsigned = isNegative ? draft[1..] : draft;
        if (unsigned.Length == 0)
        {
            return string.Empty;
        }
        string prefix = isNegative ? "-" : string.Empty;
        int dot = unsigned.IndexOf('.');
        string whole = dot < 0 ? unsigned : unsigned[..dot];
        if (digits == 0)
        {
            string intPart = whole.Length > 0 ? whole : "0";
            return intPart == "0" ? "0" : prefix + intPart;
        }
        if (dot < 0)
        {
            return prefix + whole;
        }
        string fraction = unsigned[(dot + 1)..];
        return $"{prefix}{whole}.{(fraction.Length > digits ? fraction[..digits] : fraction)}";
    }

    /// <summary>Formats a canonical draft with three-digit grouping, optional sign, and the culture's decimal separator.</summary>
    public static string Display(string draft, char group, char dec)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return string.Empty;
        }
        bool isNegative = draft[0] == '-';
        string unsigned = isNegative ? draft[1..] : draft;
        int dot = unsigned.IndexOf('.');
        string whole = dot < 0 ? unsigned : unsigned[..dot];
        var builder = new StringBuilder(draft.Length + whole.Length / 3 + 1);
        if (isNegative)
        {
            builder.Append('-');
        }
        for (int i = 0; i < whole.Length; i++)
        {
            builder.Append(whole[i]);
            int place = whole.Length - 1 - i;
            if (place > 0 && place % 3 == 0)
            {
                builder.Append(group);
            }
        }
        if (dot >= 0)
        {
            builder.Append(dec).Append(unsigned, dot + 1, unsigned.Length - dot - 1);
        }
        return builder.ToString();
    }

    /// <summary>Computes the ghost-suffix tail (e.g. ".00" for "12" or "0" for "12.5") for stable width preview.</summary>
    public static string GhostTail(string draft, int digits, char dec)
    {
        if (digits <= 0 || string.IsNullOrEmpty(draft) || draft == "-")
        {
            return string.Empty;
        }
        int dot = draft.IndexOf('.');
        if (dot < 0)
        {
            return dec + new string('0', digits);
        }
        int typed = draft.Length - dot - 1;
        return typed < digits ? new string('0', digits - typed) : string.Empty;
    }

    /// <summary>Produces place-value keyed columns, including optional sign and ghost fraction digits.</summary>
    public static void Parts(string draft, int digits, char group, char dec, List<MoneyInputPart> into)
    {
        into.Clear();
        bool isNegative = !string.IsNullOrEmpty(draft) && draft[0] == '-';
        string unsigned = isNegative ? draft[1..] : draft;
        int dot = string.IsNullOrEmpty(unsigned) ? -1 : unsigned.IndexOf('.');
        string whole = string.IsNullOrEmpty(unsigned) ? string.Empty : dot < 0 ? unsigned : unsigned[..dot];
        string? fraction = dot < 0 ? null : unsigned[(dot + 1)..];
        if (isNegative)
        {
            into.Add(new MoneyInputPart(-1000, '-', false));
        }
        bool ghostInt = whole.Length == 0;
        string intDigits = ghostInt ? "0" : whole;
        for (int i = 0; i < intDigits.Length; i++)
        {
            int place = intDigits.Length - 1 - i;
            into.Add(new MoneyInputPart(-2 * place, intDigits[i], ghostInt));
            if (place > 0 && place % 3 == 0)
            {
                into.Add(new MoneyInputPart(-2 * place + 1, group, ghostInt));
            }
        }
        if (digits > 0)
        {
            into.Add(new MoneyInputPart(1000, dec, fraction is null));
            for (int i = 0; i < digits; i++)
            {
                bool has = fraction is not null && i < fraction.Length;
                into.Add(new MoneyInputPart(1001 + i, has ? fraction![i] : '0', !has));
            }
        }
    }

    /// <summary>Digits, decimal separator, and leading minus sign count toward the caret's significant-character index.</summary>
    public static bool IsSignificant(char c, char dec) => char.IsAsciiDigit(c) || c == dec || c == '-';

    /// <summary>Returns the text index right after the <paramref name="count"/>th significant character.</summary>
    public static int PositionAfter(string text, int count, char dec)
    {
        if (count <= 0)
        {
            return 0;
        }
        int seen = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (IsSignificant(text[i], dec) && ++seen == count)
            {
                return i + 1;
            }
        }
        return text.Length;
    }

    /// <summary>
    /// Sanitizes raw editor text into a canonical draft and counts significant characters before <paramref name="caret"/>
    /// so the caret can be restored across live grouping. Returns null when refused (too many integer or fraction digits).
    /// </summary>
    public static (string Draft, int Before)? Sanitize(string raw, int caret, char group, char dec, int digits)
        => Sanitize(raw, caret, group, dec, digits, allowNegative: true);

    /// <summary>Sanitizes raw editor text with explicit negative-sign handling.</summary>
    public static (string Draft, int Before)? Sanitize(string raw, int caret, char group, char dec, int digits, bool allowNegative)
    {
        bool isNegative = false;
        int negativeBefore = 0;
        bool hasOpenParen = false;
        bool hasCloseParen = false;
        var builder = new StringBuilder(raw.Length);
        int before = 0;
        bool dot = false;

        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == '(') { hasOpenParen = true; continue; }
            if (c == ')') { hasCloseParen = true; continue; }
            if ((c == '-' || c == '\u2212') && allowNegative && !isNegative && builder.Length == 0)
            {
                isNegative = true;
                if (i < caret) negativeBefore = 1;
                continue;
            }

            char kept;
            if (char.IsAsciiDigit(c))
            {
                kept = c;
            }
            else if ((c == dec || (c == '.' && group != '.')) && digits > 0 && !dot)
            {
                kept = '.';
                dot = true;
            }
            else
            {
                continue;
            }
            builder.Append(kept);
            if (i < caret)
            {
                before++;
            }
        }

        if (allowNegative && hasOpenParen && hasCloseParen)
        {
            isNegative = true;
        }

        string output = builder.ToString();
        int dotAt = output.IndexOf('.');
        string whole = dotAt < 0 ? output : output[..dotAt];
        string? fraction = dotAt < 0 ? null : output[(dotAt + 1)..];
        string trimmed = whole.TrimStart('0');
        int stripped = whole.Length - trimmed.Length;
        whole = trimmed;
        int shift = -Math.Min(stripped, before);
        if (fraction is not null && whole.Length == 0)
        {
            whole = "0";
            shift += 1;
        }
        if (fraction is null && whole.Length == 0 && stripped > 0)
        {
            whole = "0";
            shift += 1;
        }
        if (fraction is not null && fraction.Length > digits)
        {
            return null;
        }
        if (whole.Length > MaxIntegerDigits)
        {
            return null;
        }

        string unsigned = fraction is not null ? $"{whole}.{fraction}" : whole;
        string finalDraft = isNegative ? "-" + unsigned : unsigned;
        int totalBefore = Math.Max(0, before + shift) + (isNegative ? (negativeBefore > 0 ? 1 : (hasOpenParen && hasCloseParen ? 1 : 0)) : 0);
        return (finalDraft, totalBefore);
    }

    /// <summary>A refused keystroke keeps the caret where it was: one significant character before where the edit left it.</summary>
    public static int RefusedCaret(string raw, int caret, char dec)
    {
        int count = 0;
        for (int i = 0; i < Math.Min(caret, raw.Length); i++)
        {
            if (IsSignificant(raw[i], dec) || raw[i] == '.')
            {
                count++;
            }
        }
        return Math.Max(0, count - 1);
    }

    /// <summary>
    /// Parses pasted money text: "$1,234.56", "-$1,234.56", "($1,234.56)", "1.234,56 €", "1234.5", "12.345 KWD".
    /// A final separator followed by 1..max(2, digits) digits (when digits > 0) is the decimal; the rest are groups.
    /// Returns the canonical pasted amount ("1234.56" or "-1234.56") or null when it holds no digit.
    /// </summary>
    public static string? ParsePaste(string text, int digits)
        => ParsePaste(text, digits, allowNegative: true);

    /// <summary>Parses pasted money text with explicit negative-sign handling.</summary>
    public static string? ParsePaste(string text, int digits, bool allowNegative)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return null;
        }

        bool isNegative = false;
        if (allowNegative)
        {
            if (text.StartsWith('(') && text.EndsWith(')'))
            {
                isNegative = true;
            }
            else if (text.IndexOf('-') >= 0 || text.IndexOf('\u2212') >= 0)
            {
                isNegative = true;
            }
        }

        int maxFrac = digits > 0 ? Math.Max(2, digits) : 0;
        int decIndex = -1;
        int fracStart = -1;
        int fracEnd = -1;
        if (maxFrac > 0)
        {
            int end = text.Length - 1;
            while (end >= 0 && !char.IsAsciiDigit(text[end]))
            {
                end--;
            }
            if (end >= 0)
            {
                int start = end;
                while (start >= 0 && char.IsAsciiDigit(text[start]))
                {
                    start--;
                }
                int fracLen = end - start;
                if (start >= 0 && (text[start] == '.' || text[start] == ',') && fracLen >= 1 && fracLen <= maxFrac)
                {
                    decIndex = start;
                    fracStart = start + 1;
                    fracEnd = end + 1;
                }
            }
        }

        string wholeSource = decIndex >= 0 ? text[..decIndex] : text;
        var whole = new StringBuilder(wholeSource.Length);
        for (int i = 0; i < wholeSource.Length; i++)
        {
            char c = wholeSource[i];
            if (char.IsAsciiDigit(c))
            {
                whole.Append(c);
            }
        }

        string pasted;
        if (decIndex >= 0 && digits > 0)
        {
            string frac = text[fracStart..fracEnd];
            if (frac.Length > digits)
            {
                frac = frac[..digits];
            }
            pasted = $"{whole}.{frac}";
        }
        else
        {
            pasted = whole.ToString();
        }

        bool hasDigit = false;
        bool hasNonZero = false;
        for (int i = 0; i < pasted.Length; i++)
        {
            if (char.IsAsciiDigit(pasted[i]))
            {
                hasDigit = true;
                if (pasted[i] != '0') hasNonZero = true;
            }
        }
        if (!hasDigit) return null;
        return isNegative && hasNonZero ? "-" + pasted : pasted;
    }
}
