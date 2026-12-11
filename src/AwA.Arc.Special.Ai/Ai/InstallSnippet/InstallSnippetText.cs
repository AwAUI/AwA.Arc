using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>A range of one displayed snippet line: plain text, or a key slot holding the placeholder.</summary>
internal readonly record struct InstallSnippetSegment(int Start, int Length, bool IsSlot)
{
    public int End => Start + Length;
}

/// <summary>
/// Pure text work for <see cref="InstallSnippet"/>: install commands per package manager, filling in the key
/// (supporting both <c>{{key}}</c> and legacy <c>{{KEY}}</c>), masking keys, inferring highlighting language from
/// a file name, and splitting lines around key slots.
/// </summary>
internal static class InstallSnippetText
{
    /// <summary>Canonical placeholder token where the API key goes in a snippet.</summary>
    public const string KeyToken = "{{key}}";

    /// <summary>The command that installs <paramref name="packages"/> with <paramref name="manager"/>.</summary>
    public static string InstallCommand(InstallSnippetPackageManager manager, string? packages)
    {
        string names = string.Join(' ', (packages ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        string verb = manager switch
        {
            InstallSnippetPackageManager.Pnpm => "pnpm add",
            InstallSnippetPackageManager.Yarn => "yarn add",
            InstallSnippetPackageManager.Bun => "bun add",
            _ => "npm install",
        };
        return names.Length == 0 ? verb : verb + " " + names;
    }

    /// <summary>Line breaks as <c>\n</c>, tabs as four spaces, and no trailing line break.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }
        return code
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\t", "    ", StringComparison.Ordinal)
            .TrimEnd('\n');
    }

    /// <summary>Replaces every <c>{{key}}</c> (case-insensitive) with <paramref name="key"/>.</summary>
    public static string Fill(string? template, string key)
    {
        string norm = Normalize(template);
        if (norm.Length == 0 || !HasKey(norm))
        {
            return norm;
        }
        var sb = new StringBuilder(norm.Length + key.Length);
        int index = 0;
        while (index < norm.Length)
        {
            int at = norm.IndexOf(KeyToken, index, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                sb.Append(norm, index, norm.Length - index);
                break;
            }
            if (at > index)
            {
                sb.Append(norm, index, at - index);
            }
            sb.Append(key);
            index = at + KeyToken.Length;
        }
        return sb.ToString();
    }

    /// <summary>Whether the snippet contains a <c>{{key}}</c> (or <c>{{KEY}}</c>) slot.</summary>
    public static bool HasKey(string? template) =>
        template is not null && template.Contains(KeyToken, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns a masked display representation of an API key preserving prefix and last 4 characters.</summary>
    public static string MaskKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        if (key.Length <= 8) return new string('\u2022', key.Length);
        int prefixEnd = key.IndexOf('_');
        int keepHead = prefixEnd >= 0 && prefixEnd < key.Length - 6 ? prefixEnd + 1 : 4;
        const int keepTail = 4;
        int hidden = Math.Max(4, key.Length - keepHead - keepTail);
        return string.Concat(key.AsSpan(0, keepHead), new string('\u2022', Math.Min(hidden, 12)), key.AsSpan(key.Length - keepTail));
    }

    /// <summary>How many lines the snippet has (at least one).</summary>
    public static int LineCount(string? code)
    {
        string text = Normalize(code);
        int count = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') count++;
        }
        return count;
    }

    /// <summary>
    /// Highlighting language of a snippet: <paramref name="language"/> when set, else inferred from file name.
    /// </summary>
    public static string LanguageOf(string? fileName, string? language)
    {
        if (!string.IsNullOrWhiteSpace(language))
        {
            return language.Trim().ToLowerInvariant();
        }
        string name = (fileName ?? string.Empty).Trim();
        if (name.Length == 0
            || name.Equals("Terminal", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Shell", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith(".env", StringComparison.OrdinalIgnoreCase))
        {
            return "bash";
        }
        int dot = name.LastIndexOf('.');
        string extension = dot >= 0 ? name[(dot + 1)..].ToLowerInvariant() : string.Empty;
        return extension switch
        {
            "js" or "mjs" or "cjs" => "js",
            "ts" or "mts" or "cts" => "ts",
            "tsx" => "tsx",
            "jsx" => "jsx",
            "py" => "python",
            "go" => "go",
            "rb" => "ruby",
            "rs" => "rust",
            "cs" => "csharp",
            "html" or "htm" => "html",
            "vue" => "vue",
            "sh" or "bash" or "zsh" => "bash",
            "yml" or "yaml" => "yaml",
            "json" => "json",
            "" => "bash",
            _ => extension,
        };
    }

    /// <summary>
    /// Splits one line of a snippet around its key slots (<c>{{key}}</c> or <c>{{KEY}}</c>).
    /// <paramref name="display"/> is the line with every slot holding <paramref name="placeholder"/>.
    /// </summary>
    public static List<InstallSnippetSegment> Split(string line, string placeholder, out string display)
    {
        var segments = new List<InstallSnippetSegment>();
        var builder = new StringBuilder(line.Length);
        int index = 0;
        while (index <= line.Length)
        {
            int at = line.IndexOf(KeyToken, index, StringComparison.OrdinalIgnoreCase);
            int end = at < 0 ? line.Length : at;
            if (end > index)
            {
                segments.Add(new InstallSnippetSegment(builder.Length, end - index, false));
                builder.Append(line, index, end - index);
            }
            if (at < 0)
            {
                break;
            }
            segments.Add(new InstallSnippetSegment(builder.Length, placeholder.Length, true));
            builder.Append(placeholder);
            index = at + KeyToken.Length;
        }
        display = builder.ToString();
        return segments;
    }
}
