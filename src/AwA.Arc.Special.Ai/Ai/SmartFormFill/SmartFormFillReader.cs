using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Built-in stand-in reader used when <see cref="SmartFormFill"/> has no external extractor:
/// returns a matching sample's known result, or runs a deterministic, NativeAOT-safe
/// source-generated regex rule parser for arbitrary pasted text.
/// Ported 1:1 from official <c>TKCode.Arc.SmartFormFillReader</c>.
/// </summary>
public static partial class SmartFormFillReader
{
    /// <summary>How long the simulated read takes (1100 ms).</summary>
    public static TimeSpan ReadTime => SmartFormFillTokens.SimulatedReadTime;

    /// <summary>How long the simulated save takes (700 ms).</summary>
    public static TimeSpan SaveTime => SmartFormFillTokens.SimulatedSaveTime;

    private static readonly string[] s_titleWords =
    [
        "head", "director", "manager", "engineer", "founder", "co-founder", "ceo", "cto", "cfo", "coo", "vp", "vice president",
        "lead", "designer", "president", "partner", "consultant", "officer", "specialist", "analyst", "architect", "owner",
    ];

    private static readonly string[] s_companyWords =
    [
        "inc", "inc.", "llc", "ltd", "ltd.", "labs", "studio", "studios", "group", "co.", "corp", "corp.", "gmbh", "partners", "freight",
        "systems", "software", "agency", "cloud",
    ];

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\+?\(?\d[\d \t().-]{6,}\d")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"\b(?:https?://)?(?:[a-z0-9-]+\.)+(?:com|org|net|io|dev|co|app|cloud)\b(?:/[^\s]*)?", RegexOptions.IgnoreCase)]
    private static partial Regex UrlPattern();

    [GeneratedRegex(@"^\d+\s+[A-Za-z]")]
    private static partial Regex AddressPattern();

    [GeneratedRegex(@"^[A-Z][a-zA-Z'’-]+(?:\s+[A-Z][a-zA-Z'’.-]+){1,2}$")]
    private static partial Regex NamePattern();

    /// <summary>
    /// Reads <paramref name="text"/>: returns a sample's known <see cref="SmartFormFillSample.Extracted"/>
    /// when the trimmed text matches, otherwise falls back to <see cref="Parse"/>.
    /// </summary>
    public static SmartFormFillResult Read(
        string text,
        IReadOnlyList<SmartFormFillField> fields,
        IReadOnlyList<SmartFormFillSample> samples)
    {
        string trimmed = (text ?? string.Empty).Trim();
        for (int i = 0; i < samples.Count; i++)
        {
            var sample = samples[i];
            if (sample.Extracted is { } known && string.Equals(sample.Text.Trim(), trimmed, StringComparison.Ordinal))
            {
                return new SmartFormFillResult(known);
            }
        }
        return Parse(text ?? string.Empty, fields);
    }

    /// <summary>
    /// Deterministic rule-based parser for unstructured signatures, forwarded messages, and notes.
    /// Confidence drops when multiple candidates exist or when a field is inferred.
    /// </summary>
    public static SmartFormFillResult Parse(string text, IReadOnlyList<SmartFormFillField> fields)
    {
        var found = new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new SmartFormFillResult();
        }

        string[] lines = text.Split('\n')
            .Select(static l => l.Trim())
            .Where(static l => l.Length > 0)
            .ToArray();

        var emails = EmailPattern().Matches(text);
        if (emails.Count > 0)
        {
            string email = emails[0].Value;
            found["email"] = emails.Count == 1
                ? new SmartFormFillValue(email, 0.97, Note: null, Source: email)
                : new SmartFormFillValue(email, 0.70, Note: "Several addresses in the text; picked the first.", Source: email);
        }

        var phoneMatches = PhonePattern().Matches(text);
        var phones = new List<string>(phoneMatches.Count);
        for (int i = 0; i < phoneMatches.Count; i++)
        {
            string val = phoneMatches[i].Value;
            int digits = 0;
            for (int c = 0; c < val.Length; c++)
            {
                if (char.IsDigit(val[c])) digits++;
            }
            if (digits >= 7) phones.Add(val.Trim());
        }
        if (phones.Count > 0)
        {
            string phone = phones[0];
            found["phone"] = phones.Count == 1
                ? new SmartFormFillValue(phone, 0.88, Note: null, Source: phone)
                : new SmartFormFillValue(phone, 0.70, Note: "Several numbers in the text; picked the first.", Source: phone);
        }

        var urlMatches = UrlPattern().Matches(text);
        for (int i = 0; i < urlMatches.Count; i++)
        {
            var m = urlMatches[i];
            if (!m.Value.Contains('@') && !IsInsideEmail(text, m.Index))
            {
                found["url"] = new SmartFormFillValue(m.Value, 0.90, Note: null, Source: m.Value);
                break;
            }
        }

        string? titleLine = null;
        for (int i = 0; i < lines.Length && !found.ContainsKey("title"); i++)
        {
            string line = lines[i];
            foreach (string segment in Segments(line))
            {
                if (HasWord(segment, s_titleWords) && segment.Length <= 60 && !segment.Contains('@'))
                {
                    found["title"] = new SmartFormFillValue(segment, 0.80, Note: null, Source: segment);
                    titleLine = line;
                    break;
                }
            }
        }

        for (int i = 0; i < lines.Length && !found.ContainsKey("name"); i++)
        {
            string line = lines[i];
            if (NamePattern().IsMatch(line) && !HasWord(line, s_titleWords) && !HasWord(line, s_companyWords))
            {
                found["name"] = new SmartFormFillValue(line, 0.85, Note: null, Source: line);
            }
        }

        if (titleLine is not null)
        {
            foreach (string seg in Segments(titleLine))
            {
                if (!HasWord(seg, s_titleWords) && seg.Length > 1)
                {
                    found["company"] = new SmartFormFillValue(seg, 0.82, Note: null, Source: seg);
                    break;
                }
            }
        }

        if (!found.ContainsKey("company"))
        {
            string? companyLine = null;
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                if (HasWord(l, s_companyWords) && !l.Contains('@') && l.Length <= 60)
                {
                    companyLine = l;
                    break;
                }
            }

            if (companyLine is not null)
            {
                found["company"] = new SmartFormFillValue(companyLine, 0.76, Note: null, Source: companyLine);
            }
            else if (emails.Count > 0)
            {
                string emailVal = emails[0].Value;
                string domain = emailVal[(emailVal.IndexOf('@') + 1)..];
                string domName = domain.Split('.')[0];
                if (domName.Length > 1
                    && !domName.Equals("example", StringComparison.OrdinalIgnoreCase)
                    && !domName.Equals("gmail", StringComparison.OrdinalIgnoreCase))
                {
                    string guessed = char.ToUpperInvariant(domName[0]) + domName[1..];
                    found["company"] = new SmartFormFillValue(
                        guessed,
                        0.50,
                        Note: "Guessed from the email domain.",
                        Source: domain);
                }
            }
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string l = lines[i];
            int prefixLen = Math.Min(l.Length, 12);
            if (AddressPattern().IsMatch(l) && !PhonePattern().IsMatch(l[..prefixLen]))
            {
                found["address"] = new SmartFormFillValue(
                    l,
                    0.70,
                    Note: "Read from one line; check the city and postcode.",
                    Source: l);
                break;
            }
        }

        var result = new SmartFormFillResult();
        var usedValues = new HashSet<SmartFormFillValue>();
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            string key = field.Kind switch
            {
                SmartFormFillFieldKind.Email => "email",
                SmartFormFillFieldKind.Phone => "phone",
                SmartFormFillFieldKind.Url => "url",
                SmartFormFillFieldKind.Company => "company",
                _ => field.Id,
            };
            if (found.TryGetValue(key, out var val) && usedValues.Add(val))
            {
                result[field.Id] = val;
            }
        }
        return result;
    }

    private static bool IsInsideEmail(string text, int index) => index > 0 && text[index - 1] == '@';

    private static IEnumerable<string> Segments(string line)
    {
        string[] parts = line.Split(['|', '·', ',', '—'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string[] sub = parts[i].Split([" at ", " @ "], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int j = 0; j < sub.Length; j++)
            {
                yield return sub[j];
            }
        }
    }

    private static bool HasWord(string text, string[] words)
    {
        string lower = " " + text.ToLowerInvariant().Replace(',', ' ').Replace('|', ' ').Replace('—', ' ') + " ";
        for (int i = 0; i < words.Length; i++)
        {
            if (lower.Contains(" " + words[i] + " ", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
