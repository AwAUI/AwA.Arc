using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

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
public static partial class MoneyInputDraft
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

    /// <summary>Converts a canonical draft to minor units, or null when empty.</summary>
    public static decimal? ToMinor(string draft, int digits)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return null;
        }
        int dot = draft.IndexOf('.');
        string whole = dot < 0 ? draft : draft[..dot];
        string fraction = dot < 0 ? string.Empty : draft[(dot + 1)..];
        decimal wholeValue = whole.Length == 0 ? 0m : decimal.Parse(whole, NumberStyles.None, CultureInfo.InvariantCulture);
        string padded = fraction.PadRight(digits, '0')[..digits];
        decimal fractionValue = padded.Length == 0 ? 0m : decimal.Parse(padded, NumberStyles.None, CultureInfo.InvariantCulture);
        return wholeValue * Pow10(digits) + fractionValue;
    }

    /// <summary>Builds a settled canonical draft from minor units ("" for null); sign is dropped.</summary>
    public static string FromMinor(decimal? minor, int digits)
    {
        if (minor is not { } value)
        {
            return string.Empty;
        }
        string text = Math.Round(Math.Abs(value), 0, MidpointRounding.AwayFromZero)
            .ToString("0", CultureInfo.InvariantCulture)
            .PadLeft(digits + 1, '0');
        return digits > 0 ? $"{text[..^digits]}.{text[^digits..]}" : text;
    }

    /// <summary>Converts a major-unit decimal value into a settled canonical draft.</summary>
    public static string FromMajor(decimal? major, int digits)
    {
        if (major is not { } value)
        {
            return string.Empty;
        }
        try
        {
            decimal minor = Math.Round(Math.Abs(value) * Pow10(digits), 0, MidpointRounding.AwayFromZero);
            return FromMinor(minor, digits);
        }
        catch (OverflowException)
        {
            return string.Empty;
        }
    }

    /// <summary>Settles a draft: pads fraction to currency minor digits and strips leading zeros.</summary>
    public static string Settle(string draft, int digits)
        => string.IsNullOrEmpty(draft) ? string.Empty : FromMinor(ToMinor(draft, digits), digits);

    /// <summary>Carries an amount across currencies with different minor units, preserving the major amount.</summary>
    public static string Convert(string draft, int digits)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return string.Empty;
        }
        int dot = draft.IndexOf('.');
        string whole = dot < 0 ? draft : draft[..dot];
        if (digits == 0)
        {
            return whole.Length > 0 ? whole : "0";
        }
        if (dot < 0)
        {
            return whole;
        }
        string fraction = draft[(dot + 1)..];
        return $"{whole}.{(fraction.Length > digits ? fraction[..digits] : fraction)}";
    }

    /// <summary>Formats a canonical draft with three-digit grouping and the culture's decimal separator.</summary>
    public static string Display(string draft, char group, char dec)
    {
        if (string.IsNullOrEmpty(draft))
        {
            return string.Empty;
        }
        int dot = draft.IndexOf('.');
        string whole = dot < 0 ? draft : draft[..dot];
        var builder = new StringBuilder(draft.Length + whole.Length / 3 + 1);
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
            builder.Append(dec).Append(draft, dot + 1, draft.Length - dot - 1);
        }
        return builder.ToString();
    }

    /// <summary>Computes the ghost-suffix tail (e.g. ".00" for "12" or "0" for "12.5") for stable width preview.</summary>
    public static string GhostTail(string draft, int digits, char dec)
    {
        if (digits <= 0)
        {
            return string.Empty;
        }
        if (string.IsNullOrEmpty(draft))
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

    /// <summary>Produces place-value keyed columns, including ghost "0" and ghost fraction digits.</summary>
    public static void Parts(string draft, int digits, char group, char dec, List<MoneyInputPart> into)
    {
        into.Clear();
        int dot = string.IsNullOrEmpty(draft) ? -1 : draft.IndexOf('.');
        string whole = string.IsNullOrEmpty(draft) ? string.Empty : dot < 0 ? draft : draft[..dot];
        string? fraction = dot < 0 ? null : draft[(dot + 1)..];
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

    /// <summary>Digits and the decimal separator count toward the caret's significant-character index.</summary>
    public static bool IsSignificant(char c, char dec) => char.IsAsciiDigit(c) || c == dec;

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
    {
        var builder = new StringBuilder(raw.Length);
        int before = 0;
        bool dot = false;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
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
        return (fraction is not null ? $"{whole}.{fraction}" : whole, Math.Max(0, before + shift));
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
    /// Parses pasted money text: "$1,234.56", "1.234,56 €", "1234.5", "12.345 KWD".
    /// A final separator followed by 1..max(2, digits) digits (when digits > 0) is the decimal; the rest are groups.
    /// Returns the canonical pasted amount ("1234.56") or null when it holds no digit.
    /// </summary>
    public static string? ParsePaste(string text, int digits)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return null;
        }

        Match match = digits >= 3 ? FinalDecimal3().Match(text) : FinalDecimal2().Match(text);
        string wholeSource = match.Success ? text[..match.Index] : text;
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
        if (match.Success && digits > 0)
        {
            string frac = match.Groups[1].Value;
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

        for (int i = 0; i < pasted.Length; i++)
        {
            if (char.IsAsciiDigit(pasted[i]))
            {
                return pasted;
            }
        }
        return null;
    }

    [GeneratedRegex(@"[.,]([0-9]{1,2})\s*[^0-9]*$", RegexOptions.CultureInvariant)]
    private static partial Regex FinalDecimal2();

    [GeneratedRegex(@"[.,]([0-9]{1,3})\s*[^0-9]*$", RegexOptions.CultureInvariant)]
    private static partial Regex FinalDecimal3();
}
