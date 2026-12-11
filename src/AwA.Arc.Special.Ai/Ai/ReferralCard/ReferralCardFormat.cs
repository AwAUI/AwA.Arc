using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure logic for <see cref="ReferralCard"/>: email validation, address splitting, currency formatting,
/// link domain/code splitting, share URL generation, funnel counting, and milestone math
/// (1:1 port of official <c>TKCode.Arc.ReferralCardFormat</c>).
/// </summary>
internal static class ReferralCardFormat
{
    /// <summary>Separators when typing or pasting addresses: commas, semicolons, spaces, tabs, and newlines.</summary>
    public static readonly char[] Separators = [',', ';', ' ', '\t', '\r', '\n'];

    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>The maximum number of segments the milestone bar draws.</summary>
    public const int MaxSegments = 12;

    /// <summary>
    /// Validates whether <paramref name="text"/> reads as an email address: one @, valid local part,
    /// domain with at least two labels, top-level of at least two letters, no spaces or forbidden characters.
    /// </summary>
    public static bool IsEmail(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 254)
        {
            return false;
        }
        int at = text.IndexOf('@');
        if (at <= 0 || at != text.LastIndexOf('@') || at == text.Length - 1)
        {
            return false;
        }
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c) || char.IsControl(c) ||
                c is '<' or '>' or '(' or ')' or '[' or ']' or '\\' or '"' or ',' or ';' or ':')
            {
                return false;
            }
        }
        string local = text[..at];
        string domain = text[(at + 1)..];
        if (local.StartsWith('.') || local.EndsWith('.') || local.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }
        string[] labels = domain.Split('.');
        if (labels.Length < 2)
        {
            return false;
        }
        for (int i = 0; i < labels.Length; i++)
        {
            string label = labels[i];
            if (label.Length == 0 || label.StartsWith('-') || label.EndsWith('-'))
            {
                return false;
            }
        }
        string top = labels[^1];
        if (top.Length < 2)
        {
            return false;
        }
        for (int i = 0; i < top.Length; i++)
        {
            if (!char.IsLetter(top[i]))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Splits typed or pasted text into trimmed, non-empty pieces.</summary>
    public static List<string> Split(string? text)
    {
        var pieces = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return pieces;
        }
        string[] raw = text.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < raw.Length; i++)
        {
            string clean = raw[i].Trim('<', '>', '"', '\'');
            if (clean.Length > 0)
            {
                pieces.Add(clean);
            }
        }
        return pieces;
    }

    /// <summary>The prefix currency symbol for an ISO 4217 code, or null when written as a suffix code.</summary>
    public static string? CurrencySymbol(string? currency) => (currency ?? "USD").ToUpperInvariant() switch
    {
        "USD" or "AUD" or "CAD" or "NZD" or "SGD" or "HKD" or "MXN" => "$",
        "EUR" => "€",
        "GBP" => "£",
        "JPY" or "CNY" => "¥",
        "INR" => "₹",
        "KRW" => "₩",
        "BRL" => "R$",
        "CHF" => "CHF ",
        _ => null,
    };

    /// <summary>Formats a whole amount in a currency: "$20", "€1,240", "20 SEK".</summary>
    public static string Money(long amount, string? currency)
    {
        string digits = amount.ToString("#,0", s_en);
        string? symbol = CurrencySymbol(currency);
        return symbol is not null ? symbol + digits : digits + " " + (currency ?? string.Empty).ToUpperInvariant();
    }

    /// <summary>Returns the prefix and suffix around the rolling digits of an amount.</summary>
    public static (string? Prefix, string? Suffix) MoneyAffixes(string? currency)
    {
        string? symbol = CurrencySymbol(currency);
        return symbol is not null ? (symbol, null) : (null, " " + (currency ?? string.Empty).ToUpperInvariant());
    }

    /// <summary>
    /// Splits a referral URL into muted domain/path prefix (without scheme) and highlighted referral code.
    /// E.g. "https://arc.app/r/maya-84k2" → ("arc.app/r/", "maya-84k2").
    /// </summary>
    public static (string Domain, string Code) SplitLink(string? link)
    {
        string text = (link ?? string.Empty).Trim();
        int scheme = text.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
        {
            text = text[(scheme + 3)..];
        }
        int slash = text.TrimEnd('/').LastIndexOf('/');
        return slash < 0 ? (string.Empty, text) : (text[..(slash + 1)], text[(slash + 1)..]);
    }

    /// <summary>
    /// Builds the share URL for a channel. Email builds a <c>mailto:</c> URL; Post and Network substitute
    /// <c>{url}</c> and <c>{text}</c> in <paramref name="urlFormat"/> (or return <paramref name="link"/> if null).
    /// </summary>
    public static string ShareUrl(
        ReferralShareChannel channel,
        string link,
        string? message,
        string? urlFormat,
        string? subject)
    {
        link ??= string.Empty;
        if (channel == ReferralShareChannel.Email)
        {
            string body = string.IsNullOrWhiteSpace(message) ? link : message.Trim() + "\n\n" + link;
            var builder = new StringBuilder("mailto:?");
            if (!string.IsNullOrWhiteSpace(subject))
            {
                builder.Append("subject=").Append(Uri.EscapeDataString(subject.Trim())).Append('&');
            }
            builder.Append("body=").Append(Uri.EscapeDataString(body));
            return builder.ToString();
        }
        if (string.IsNullOrWhiteSpace(urlFormat))
        {
            return link;
        }
        return urlFormat
            .Replace("{url}", Uri.EscapeDataString(link), StringComparison.Ordinal)
            .Replace("{text}", Uri.EscapeDataString(message ?? string.Empty), StringComparison.Ordinal);
    }

    /// <summary>Counts funnel totals: invited, signed up (including earned), and earned.</summary>
    public static (int Invited, int SignedUp, int Earned) Count(IReadOnlyList<ReferralEntry> referrals)
    {
        int signed = 0;
        int earned = 0;
        for (int i = 0; i < referrals.Count; i++)
        {
            var stage = referrals[i].Stage;
            if (stage >= ReferralStage.SignedUp) signed++;
            if (stage == ReferralStage.Earned) earned++;
        }
        return (referrals.Count, signed, earned);
    }

    /// <summary>How many segments a goal draws (1 to 12).</summary>
    public static int Segments(int goal) => Math.Clamp(goal, 1, MaxSegments);

    /// <summary>The filled share of the segments (0 to segment count, fractional for goals above 12).</summary>
    public static double Filled(int paid, int goal)
    {
        int safeGoal = Math.Max(1, goal);
        int segments = Segments(safeGoal);
        return Math.Clamp(paid, 0, safeGoal) * (double)segments / safeGoal;
    }

    /// <summary>Display name for a referral: its name, or the email address.</summary>
    public static string Who(ReferralEntry referral) =>
        string.IsNullOrWhiteSpace(referral.Name) ? referral.Email : referral.Name.Trim();

    /// <summary>Name used to derive avatar initials: the name, or the email local part split at punctuation.</summary>
    public static string AvatarName(ReferralEntry referral)
    {
        if (!string.IsNullOrWhiteSpace(referral.Name))
        {
            return referral.Name.Trim();
        }
        string email = referral.Email ?? string.Empty;
        int at = email.IndexOf('@');
        string local = at > 0 ? email[..at] : email;
        return local.Replace('.', ' ').Replace('_', ' ').Replace('-', ' ').Replace('+', ' ');
    }

    /// <summary>One- or two-letter uppercase initials for an avatar circle.</summary>
    public static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        string trimmed = name.Trim();
        int space = trimmed.IndexOf(' ', StringComparison.Ordinal);
        if (space > 0)
        {
            int next = space + 1;
            while (next < trimmed.Length && trimmed[next] == ' ') next++;
            if (next < trimmed.Length)
            {
                return string.Concat(char.ToUpperInvariant(trimmed[0]), char.ToUpperInvariant(trimmed[next]));
            }
        }
        return new string(char.ToUpperInvariant(trimmed[0]), 1);
    }
}
