using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure formatting helpers for <see cref="SocialProofToast"/>: relative time, meta row, verified badge,
/// accessible sentence, company monogram, and person initials (1:1 port of <c>TKCode.Arc.SocialProofToastFormat</c>).
/// </summary>
internal static class SocialProofToastFormat
{
    /// <summary>Relative time: under a minute "Just now", then minutes, hours and days (whole units, rounded down).</summary>
    public static string Relative(DateTimeOffset time, DateTimeOffset now, SocialProofToastLabels labels)
    {
        var ago = now - time;
        if (ago < TimeSpan.FromMinutes(1))
        {
            return labels.JustNow;
        }
        if (ago < TimeSpan.FromHours(1))
        {
            return labels.MinutesAgo((long)ago.TotalMinutes);
        }
        if (ago < TimeSpan.FromDays(1))
        {
            return labels.HoursAgo((long)ago.TotalHours);
        }
        return labels.DaysAgo((long)ago.TotalDays);
    }

    /// <summary>The event's time as shown: its own text, the relative time, or empty.</summary>
    public static string Time(SocialProofEvent e, DateTimeOffset now, SocialProofToastLabels labels)
    {
        if (!string.IsNullOrEmpty(e.TimeText))
        {
            return e.TimeText;
        }
        return e.Time is { } time ? Relative(time, now, labels) : string.Empty;
    }

    /// <summary>The second line without the badge: "Madrid · 2 min ago".</summary>
    public static string Meta(SocialProofEvent e, DateTimeOffset now, SocialProofToastLabels labels)
    {
        var time = Time(e, now, labels);
        if (string.IsNullOrEmpty(e.Meta))
        {
            return time;
        }
        return time.Length == 0 ? e.Meta : e.Meta + labels.Separator + time;
    }

    /// <summary>The badge's label, or null when the event is not verified.</summary>
    public static string? Verified(SocialProofEvent e, SocialProofToastLabels labels) =>
        !e.ShowsVerified ? null : string.IsNullOrEmpty(e.VerifiedLabel) ? labels.Verified : e.VerifiedLabel;

    /// <summary>What a screen reader reads for a toast: "Sofia started a Pro trial, Madrid · 2 min ago, Verified".</summary>
    public static string Accessible(SocialProofEvent e, DateTimeOffset now, SocialProofToastLabels labels)
    {
        var text = e.Sentence;
        var meta = Meta(e, now, labels);
        if (meta.Length > 0)
        {
            text += ", " + meta;
        }
        if (Verified(e, labels) is { } verified)
        {
            text += ", " + verified;
        }
        return text;
    }

    /// <summary>The letter of a company's monogram: the first letter or digit of its name, upper-cased.</summary>
    public static string Monogram(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsLetterOrDigit(c))
            {
                return char.ToUpperInvariant(c).ToString();
            }
        }
        return string.Empty;
    }

    /// <summary>One or two upper-case initials for a person's avatar.</summary>
    public static string PersonInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        ReadOnlySpan<char> span = name.AsSpan().Trim();
        char first = '\0';
        char second = '\0';
        bool nextWord = true;
        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (char.IsWhiteSpace(c))
            {
                nextWord = true;
                continue;
            }
            if (nextWord && char.IsLetterOrDigit(c))
            {
                if (first == '\0')
                {
                    first = char.ToUpperInvariant(c);
                }
                else
                {
                    second = char.ToUpperInvariant(c);
                    break;
                }
                nextWord = false;
            }
        }
        if (first == '\0')
        {
            return "?";
        }
        return second == '\0' ? first.ToString() : string.Concat(first, second);
    }
}
