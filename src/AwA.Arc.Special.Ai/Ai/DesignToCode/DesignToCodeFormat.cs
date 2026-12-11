using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure rules of <see cref="DesignToCode"/> (1:1 port of official <c>TKCode.Arc.DesignToCodeFormat</c>):
/// what an accept list allows (MIME types such as <c>image/png</c>, wildcards such as <c>image/*</c> and extensions
/// such as <c>.png</c>, as in an input's accept attribute), how it and the size limit read in the drop zone,
/// and how many lines a piece of code has.
/// </summary>
public static class DesignToCodeFormat
{
    private static readonly Dictionary<string, string> s_mimeByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif",
        [".bmp"] = "image/bmp",
        [".svg"] = "image/svg+xml",
        [".avif"] = "image/avif",
    };

    private static readonly Dictionary<string, string> s_names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/png"] = "PNG",
        ["image/jpeg"] = "JPEG",
        ["image/webp"] = "WebP",
        ["image/gif"] = "GIF",
        ["image/bmp"] = "BMP",
        ["image/svg+xml"] = "SVG",
        ["image/avif"] = "AVIF",
        ["image/*"] = "image",
    };

    /// <summary>The accept list's entries, trimmed and lower case.</summary>
    public static string[] Entries(string? accept)
    {
        if (string.IsNullOrWhiteSpace(accept))
        {
            return [];
        }
        var raw = accept.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new string[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            result[i] = raw[i].ToLowerInvariant();
        }
        return result;
    }

    /// <summary>The MIME type a file name implies, or null when its extension is unknown.</summary>
    public static string? MimeOf(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }
        var extension = Path.GetExtension(fileName);
        return extension.Length > 0 && s_mimeByExtension.TryGetValue(extension, out var mime) ? mime : null;
    }

    /// <summary>Whether <paramref name="fileName"/> is allowed by <paramref name="accept"/> (an empty list allows anything).</summary>
    public static bool Accepts(string? accept, string fileName)
    {
        var entries = Entries(accept);
        if (entries.Length == 0)
        {
            return true;
        }
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var mime = MimeOf(fileName);
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.StartsWith('.'))
            {
                if (string.Equals(entry, extension, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (mime is not null)
            {
                if (string.Equals(entry, mime, StringComparison.Ordinal)
                    || (entry.EndsWith("/*", StringComparison.Ordinal) && mime.StartsWith(entry[..^1], StringComparison.Ordinal)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>The accept list as words: "PNG, JPEG or WebP".</summary>
    public static string TypesText(string? accept)
    {
        var entries = Entries(accept);
        var names = new List<string>(entries.Length);
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            string name;
            if (s_names.TryGetValue(entry, out var known))
            {
                name = known;
            }
            else if (entry.StartsWith('.'))
            {
                name = s_names.TryGetValue(MimeOf(entry) ?? string.Empty, out var byExtension)
                    ? byExtension
                    : entry[1..].ToUpperInvariant();
            }
            else
            {
                int slash = entry.IndexOf('/');
                name = (slash >= 0 ? entry[(slash + 1)..] : entry).ToUpperInvariant();
            }
            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }
        if (names.Count == 0) return "image";
        if (names.Count == 1) return names[0];
        return string.Join(", ", names.GetRange(0, names.Count - 1)) + " or " + names[^1];
    }

    /// <summary>A byte count as the drop zone reads it: "10 MB", "1.5 MB", "500 KB".</summary>
    public static string SizeText(long bytes)
    {
        const double kb = 1024;
        const double mb = kb * 1024;
        if (bytes >= mb)
        {
            return Trim(bytes / mb) + " MB";
        }
        if (bytes >= kb)
        {
            return Trim(bytes / kb) + " KB";
        }
        return bytes.ToString(CultureInfo.InvariantCulture) + " bytes";

        static string Trim(double value) => value.ToString(value >= 10 ? "0" : "0.#", CultureInfo.InvariantCulture);
    }

    /// <summary>The lines of <paramref name="code"/>, not counting the empty line after a final line break.</summary>
    public static int LineCount(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return 0;
        }
        int count = 1;
        for (int i = 0; i < code.Length; i++)
        {
            if (code[i] == '\n')
            {
                count++;
            }
        }
        return code[^1] == '\n' ? count - 1 : count;
    }
}
