using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace AwA.Arc.AgentDocs;

public sealed record SourceTypeDoc(string TypeName, string File, string? Summary, IReadOnlyDictionary<string, string> PropertyDocs);

public static partial class SourceInspector
{
    public static IReadOnlyDictionary<string, SourceTypeDoc> Scan(string repoRoot)
    {
        var result = new Dictionary<string, SourceTypeDoc>(StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(Path.Combine(repoRoot, "src"), "*.cs", SearchOption.AllDirectories))
        {
            string normalized = file.Replace('\\', '/');
            if (normalized.Contains("/bin/", StringComparison.Ordinal) || normalized.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }
            string text;
            try
            {
                text = File.ReadAllText(file);
            }
            catch (IOException)
            {
                continue;
            }
            foreach (Match match in TypeWithDocsRegex().Matches(text))
            {
                string name = match.Groups["name"].Value;
                string docs = match.Groups["docs"].Value;
                string? summary = ExtractSummary(docs);
                string relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
                var doc = new SourceTypeDoc(name, relative, summary, ExtractPropertyDocs(text));
                var namespaceMatch = Regex.Match(text, "^namespace\\s+(?<ns>[A-Za-z0-9_.]+)", RegexOptions.Multiline);
                if (namespaceMatch.Success)
                {
                    result.TryAdd(namespaceMatch.Groups["ns"].Value + "." + name, doc);
                }
                result.TryAdd(name, doc);
            }
        }
        return result;
    }

    private static string? ExtractSummary(string docs)
    {
        string cleaned = string.Join('\n', docs.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("///", StringComparison.Ordinal))
            .Select(line => line[3..].TrimStart()));
        var match = Regex.Match(cleaned, "<summary>(?<body>.*?)</summary>", RegexOptions.Singleline);
        string body = match.Success ? match.Groups["body"].Value : cleaned;
        body = Regex.Replace(body, "<see\\s+cref=\"(?:T:)?(?:[^\".]+\\.)*(?<name>[^\"]+)\"\\s*/>", "${name}");
        body = Regex.Replace(body, "<c>(?<body>.*?)</c>", "`${body}`", RegexOptions.Singleline);
        body = Regex.Replace(body, "<[^>]+>", " ");
        body = Regex.Replace(body, "\\s+", " ").Trim();
        return body.Length == 0 ? null : body;
    }

    private static IReadOnlyDictionary<string, string> ExtractPropertyDocs(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in PropertyWithDocsRegex().Matches(text))
        {
            string name = match.Groups["name"].Value;
            if (result.ContainsKey(name) || name is "class" or "record" or "enum" or "interface")
            {
                continue;
            }
            string? summary = ExtractSummary(match.Groups["docs"].Value);
            if (!string.IsNullOrWhiteSpace(summary))
            {
                result[name] = summary;
            }
        }
        foreach (Match match in EnumMemberWithDocsRegex().Matches(text))
        {
            string name = match.Groups["name"].Value;
            if (result.ContainsKey(name))
            {
                continue;
            }
            string? summary = ExtractSummary(match.Groups["docs"].Value);
            if (!string.IsNullOrWhiteSpace(summary))
            {
                result[name] = summary;
            }
        }
        return result;
    }

    [GeneratedRegex("(?<docs>(?:^[ \\t]*///[^\\r\\n]*(?:\\r?\\n|$))+)(?<attrs>(?:^[ \\t]*\\[[^\\r\\n]+\\](?:\\r?\\n|$))*)^[ \\t]*public\\s+(?:sealed\\s+)?(?:abstract\\s+)?(?:partial\\s+)?(?:class|record|enum|struct)\\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\\b", RegexOptions.Multiline)]
    private static partial Regex TypeWithDocsRegex();

    [GeneratedRegex("(?<docs>(?:^[ \\t]*///[^\\r\\n]*(?:\\r?\\n|$))+)^[ \\t]*public\\s+(?!class\\b|record\\b|enum\\b|interface\\b|static\\b)(?:required\\s+)?[A-Za-z0-9_<>,.?\\[\\] \\t]+\\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\\s*\\{", RegexOptions.Multiline)]
    private static partial Regex PropertyWithDocsRegex();

    [GeneratedRegex(@"(?<docs>(?:^[ \t]*///[^\r\n]*(?:\r?\n|$))+)^[ \t]*(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*(?:=\s*[^,\r\n]+)?\s*,", RegexOptions.Multiline)]
    private static partial Regex EnumMemberWithDocsRegex();
}
