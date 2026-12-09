using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Address parsing, normalization, plain-preview derivation, and text-change link conversion rules
/// matching official <c>TKCode.Arc.LinkUnfurlAddress</c>.
/// </summary>
internal static class LinkUnfurlAddress
{
    /// <summary>
    /// Returns true when <paramref name="text"/> (trimmed) is a single HTTP/HTTPS or bare <c>www.</c> URL
    /// whose host contains a dot and an alphabetic TLD of at least two characters (so <c>https://x</c>
    /// and <c>localhost:3000</c> remain plain text).
    /// </summary>
    public static bool TryParse(string? text, out string url)
    {
        url = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        string value = text.Trim();
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                return false;
            }
        }

        string rest;
        if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            rest = value[8..];
        }
        else if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            rest = value[7..];
        }
        else if (value.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            rest = value;
            value = "https://" + value;
        }
        else
        {
            return false;
        }

        string host = HostOf(rest);
        int colon = host.LastIndexOf(':');
        if (colon >= 0)
        {
            host = host[..colon];
        }
        int dot = host.LastIndexOf('.');
        if (dot <= 0 || dot == host.Length - 1)
        {
            return false;
        }
        string tld = host[(dot + 1)..];
        if (tld.Length < 2)
        {
            return false;
        }
        for (int i = 0; i < tld.Length; i++)
        {
            if (!char.IsLetter(tld[i]))
            {
                return false;
            }
        }
        for (int i = 0; i < host.Length; i++)
        {
            char c = host[i];
            if (!(char.IsLetterOrDigit(c) || c is '.' or '-'))
            {
                return false;
            }
        }
        url = value;
        return true;
    }

    /// <summary>The address without its scheme and without a leading <c>www.</c> (e.g. <c>ridgeway.trails/routes/48213907</c>).</summary>
    public static string ShortForm(string url)
    {
        string rest = StripScheme(url);
        if (rest.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            rest = rest[4..];
        }
        return rest;
    }

    /// <summary>Lowercase host without port or leading <c>www.</c> (e.g. <c>ridgeway.trails</c>).</summary>
    public static string Host(string url)
    {
        string host = HostOf(StripScheme(url));
        int colon = host.LastIndexOf(':');
        if (colon >= 0)
        {
            host = host[..colon];
        }
        if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            host = host[4..];
        }
        return host.ToLowerInvariant();
    }

    /// <summary>
    /// Derives a readable title from the last path segment without extension (<c>-</c>/<c>_</c> become spaces,
    /// first letter capitalized), or falls back to <see cref="Host"/> when there is no path.
    /// </summary>
    public static string PlainTitle(string url)
    {
        string rest = StripScheme(url);
        int end = rest.IndexOfAny(['?', '#']);
        if (end >= 0)
        {
            rest = rest[..end];
        }
        int slash = rest.IndexOf('/');
        string path = slash >= 0 ? rest[(slash + 1)..] : string.Empty;
        string[] segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return Host(url);
        }

        string segment;
        try
        {
            segment = Uri.UnescapeDataString(segments[^1]);
        }
        catch (UriFormatException)
        {
            segment = segments[^1];
        }

        int dot = segment.LastIndexOf('.');
        if (dot > 0)
        {
            segment = segment[..dot];
        }
        var builder = new StringBuilder(segment.Length);
        for (int i = 0; i < segment.Length; i++)
        {
            char c = segment[i];
            builder.Append(c is '-' or '_' ? ' ' : c);
        }
        string title = builder.ToString().Trim();
        if (title.Length == 0)
        {
            return Host(url);
        }
        return char.ToUpperInvariant(title[0]) + title[1..];
    }

    /// <summary>Text-only plain preview derived solely from the address (no media, monogram favicon).</summary>
    public static LinkUnfurlPreview PlainPreview(string url) =>
        new(url, Host(url), PlainTitle(url), ShortForm(url), ArtKind: -1);

    /// <summary>Two addresses name the same page when they match without scheme, <c>www.</c>, and trailing slash.</summary>
    public static bool SameAddress(string a, string b) =>
        string.Equals(ShortForm(a).TrimEnd('/'), ShortForm(b).TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Detects an address pasted whole (length >= 2) or the word immediately preceding a newly typed whitespace character.
    /// </summary>
    public static (int Start, string Address, bool Typed)? FindConversion(
        string oldText,
        string text,
        IReadOnlyList<TokenSpan> tokens)
    {
        int prefix = 0;
        int max = Math.Min(oldText.Length, text.Length);
        while (prefix < max && oldText[prefix] == text[prefix])
        {
            prefix++;
        }
        int suffix = 0;
        while (suffix < max - prefix && oldText[oldText.Length - 1 - suffix] == text[text.Length - 1 - suffix])
        {
            suffix++;
        }
        int insertedLength = text.Length - prefix - suffix;
        if (insertedLength <= 0)
        {
            return null;
        }
        string inserted = text.Substring(prefix, insertedLength);
        if (insertedLength == 1 && char.IsWhiteSpace(inserted[0]))
        {
            int start = prefix;
            while (start > 0 && !char.IsWhiteSpace(text[start - 1]))
            {
                start--;
            }
            string word = text[start..prefix];
            if (word.Length > 0 && !Covered(tokens, start, prefix) && TryParse(word, out _))
            {
                return (start, word, true);
            }
            return null;
        }
        if (insertedLength >= 2)
        {
            string trimmed = inserted.Trim();
            if (trimmed.Length == 0 || !TryParse(trimmed, out _))
            {
                return null;
            }
            int start = prefix + inserted.IndexOf(trimmed, StringComparison.Ordinal);
            if (Covered(tokens, start, start + trimmed.Length))
            {
                return null;
            }
            return (start, trimmed, false);
        }
        return null;
    }

    internal static bool Covered(IReadOnlyList<TokenSpan> tokens, int start, int end)
    {
        for (int i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Start < end && token.End > start)
            {
                return true;
            }
        }
        return false;
    }

    private static string StripScheme(string url)
    {
        int at = url.IndexOf("://", StringComparison.Ordinal);
        return at >= 0 ? url[(at + 3)..] : url;
    }

    private static string HostOf(string rest)
    {
        int end = rest.IndexOfAny(['/', '?', '#']);
        return end >= 0 ? rest[..end] : rest;
    }
}
