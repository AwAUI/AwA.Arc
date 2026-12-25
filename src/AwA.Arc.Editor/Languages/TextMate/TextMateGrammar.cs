using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AwA.Arc.Editor.Languages.TextMate;

/// <summary>
/// Parsed, immutable TextMate grammar (<c>.tmLanguage.json</c> or XML Plist <c>.tmLanguage</c>).
/// 100% reflection-free and NativeAOT-compatible.
/// </summary>
internal sealed class TextMateGrammar
{
    public TextMateGrammar(
        string scopeName,
        string? name,
        IReadOnlyList<TextMateRule> patterns,
        IReadOnlyDictionary<string, TextMateRule> repository,
        IReadOnlyDictionary<string, TextMateRule> injections)
    {
        ScopeName = scopeName;
        Name = name;
        Patterns = patterns;
        Repository = repository;
        Injections = injections;
    }

    public string ScopeName { get; }
    public string? Name { get; }
    public IReadOnlyList<TextMateRule> Patterns { get; }
    public IReadOnlyDictionary<string, TextMateRule> Repository { get; }
    public IReadOnlyDictionary<string, TextMateRule> Injections { get; }
}

/// <summary>A capture-group descriptor inside a TextMate rule (<c>captures</c>, <c>beginCaptures</c>, <c>endCaptures</c>, <c>whileCaptures</c>).</summary>
internal sealed class TextMateCapture
{
    public TextMateCapture(string? name, IReadOnlyList<TextMateRule>? patterns)
    {
        Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        Patterns = patterns is { Count: > 0 } ? patterns : null;
    }

    public string? Name { get; }
    public IReadOnlyList<TextMateRule>? Patterns { get; }
}

/// <summary>A single pattern rule in a TextMate grammar.</summary>
internal sealed class TextMateRule
{
    private readonly ConcurrentDictionary<string, Regex?> _dynamicEndCache = new(StringComparer.Ordinal);
    private Regex? _matchRegex;
    private Regex? _beginRegex;
    private Regex? _endRegex;
    private Regex? _whileRegex;
    private bool _matchCompiled;
    private bool _beginCompiled;
    private bool _endCompiled;
    private bool _whileCompiled;

    public TextMateRule(
        string? name = null,
        string? contentName = null,
        string? include = null,
        string? matchPattern = null,
        string? beginPattern = null,
        string? endPattern = null,
        string? whilePattern = null,
        bool applyEndPatternLast = false,
        IReadOnlyDictionary<int, TextMateCapture>? captures = null,
        IReadOnlyDictionary<int, TextMateCapture>? beginCaptures = null,
        IReadOnlyDictionary<int, TextMateCapture>? endCaptures = null,
        IReadOnlyDictionary<int, TextMateCapture>? whileCaptures = null,
        IReadOnlyList<TextMateRule>? patterns = null,
        IReadOnlyDictionary<string, TextMateRule>? repository = null)
    {
        Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        ContentName = string.IsNullOrWhiteSpace(contentName) ? null : contentName.Trim();
        Include = string.IsNullOrWhiteSpace(include) ? null : include.Trim();
        MatchPattern = string.IsNullOrEmpty(matchPattern) ? null : matchPattern;
        BeginPattern = string.IsNullOrEmpty(beginPattern) ? null : beginPattern;
        EndPattern = string.IsNullOrEmpty(endPattern) ? null : endPattern;
        WhilePattern = string.IsNullOrEmpty(whilePattern) ? null : whilePattern;
        ApplyEndPatternLast = applyEndPatternLast;
        Captures = captures is { Count: > 0 } ? captures : null;
        BeginCaptures = beginCaptures is { Count: > 0 } ? beginCaptures : null;
        EndCaptures = endCaptures is { Count: > 0 } ? endCaptures : null;
        WhileCaptures = whileCaptures is { Count: > 0 } ? whileCaptures : null;
        Patterns = patterns is { Count: > 0 } ? patterns : null;
        Repository = repository is { Count: > 0 } ? repository : null;

        MatchHasAnchorG = MatchPattern is not null && TextMateRegexTranslator.ContainsAnchorG(MatchPattern);
        BeginHasAnchorG = BeginPattern is not null && TextMateRegexTranslator.ContainsAnchorG(BeginPattern);
        EndHasBackreference = EndPattern is not null && TextMateRegexTranslator.ContainsBackreference(EndPattern);
        WhileHasBackreference = WhilePattern is not null && TextMateRegexTranslator.ContainsBackreference(WhilePattern);
    }

    public string? Name { get; }
    public string? ContentName { get; }
    public string? Include { get; }
    public string? MatchPattern { get; }
    public string? BeginPattern { get; }
    public string? EndPattern { get; }
    public string? WhilePattern { get; }
    public bool ApplyEndPatternLast { get; }
    public IReadOnlyDictionary<int, TextMateCapture>? Captures { get; }
    public IReadOnlyDictionary<int, TextMateCapture>? BeginCaptures { get; }
    public IReadOnlyDictionary<int, TextMateCapture>? EndCaptures { get; }
    public IReadOnlyDictionary<int, TextMateCapture>? WhileCaptures { get; }
    public IReadOnlyList<TextMateRule>? Patterns { get; }
    public IReadOnlyDictionary<string, TextMateRule>? Repository { get; }

    public bool MatchHasAnchorG { get; }
    public bool BeginHasAnchorG { get; }
    public bool EndHasBackreference { get; }
    public bool WhileHasBackreference { get; }

    public bool IsIncludeOnly =>
        Include is not null && MatchPattern is null && BeginPattern is null;

    public bool IsMatchRule =>
        MatchPattern is not null && BeginPattern is null;

    public bool IsBeginEndRule =>
        BeginPattern is not null && WhilePattern is null;

    public bool IsBeginWhileRule =>
        BeginPattern is not null && WhilePattern is not null;

    public Regex? GetMatchRegex()
    {
        if (!_matchCompiled)
        {
            _matchRegex = MatchPattern is not null ? TextMateRegexTranslator.TryCompile(MatchPattern) : null;
            _matchCompiled = true;
        }
        return _matchRegex;
    }

    public Regex? GetBeginRegex()
    {
        if (!_beginCompiled)
        {
            _beginRegex = BeginPattern is not null ? TextMateRegexTranslator.TryCompile(BeginPattern) : null;
            _beginCompiled = true;
        }
        return _beginRegex;
    }

    public Regex? GetEndRegex(Match beginMatch)
    {
        if (EndPattern is null) return null;
        if (!EndHasBackreference)
        {
            if (!_endCompiled)
            {
                _endRegex = TextMateRegexTranslator.TryCompile(EndPattern);
                _endCompiled = true;
            }
            return _endRegex;
        }

        var resolved = TextMateRegexTranslator.ResolveBackreferences(EndPattern, beginMatch);
        return GetOrAddDynamicRegex(resolved);
    }

    public Regex? GetWhileRegex(Match beginMatch)
    {
        if (WhilePattern is null) return null;
        if (!WhileHasBackreference)
        {
            if (!_whileCompiled)
            {
                _whileRegex = TextMateRegexTranslator.TryCompile(WhilePattern);
                _whileCompiled = true;
            }
            return _whileRegex;
        }

        var resolved = TextMateRegexTranslator.ResolveBackreferences(WhilePattern, beginMatch);
        return GetOrAddDynamicRegex(resolved);
    }

    private Regex? GetOrAddDynamicRegex(string resolvedPattern)
    {
        if (_dynamicEndCache.TryGetValue(resolvedPattern, out var cached))
            return cached;

        if (_dynamicEndCache.Count >= 64)
            _dynamicEndCache.Clear();

        var compiled = TextMateRegexTranslator.TryCompile(resolvedPattern);
        _dynamicEndCache[resolvedPattern] = compiled;
        return compiled;
    }
}

/// <summary>
/// Parses VS Code TextMate grammars from JSON (<c>.tmLanguage.json</c>) or XML Plist (<c>.tmLanguage</c>).
/// </summary>
internal static class TextMateGrammarParser
{
    private static readonly JsonDocumentOptions s_jsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
        MaxDepth = 64,
    };

    public static TextMateGrammar? TryParse(string content, bool? isPlist = null)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        var trimmed = content.AsSpan().TrimStart("\uFEFF \t\r\n");
        if (trimmed.IsEmpty)
            return null;

        var parseAsPlist = isPlist ?? (trimmed[0] == '<');
        try
        {
            return parseAsPlist ? ParsePlist(content) : ParseJson(content);
        }
        catch
        {
            return null;
        }
    }

    public static TextMateGrammar? ParseJson(string json)
    {
        using var doc = JsonDocument.Parse(json, s_jsonOptions);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            return null;

        var scopeName = ReadString(root, "scopeName");
        if (string.IsNullOrWhiteSpace(scopeName))
            return null;

        var name = ReadString(root, "name");
        var patterns = ReadRuleList(root, "patterns");
        var repository = ReadRuleDictionary(root, "repository");
        var injections = ReadRuleDictionary(root, "injections");
        return new TextMateGrammar(scopeName.Trim(), name, patterns, repository, injections);
    }

    public static TextMateGrammar? ParsePlist(string xml)
    {
        var doc = XDocument.Parse(xml, LoadOptions.None);
        var dict = doc.Root?.Element("dict");
        if (dict is null)
            return null;

        var map = ReadPlistDict(dict);
        if (!map.TryGetValue("scopeName", out var scopeEl) || scopeEl.Name.LocalName != "string")
            return null;

        var scopeName = scopeEl.Value.Trim();
        if (scopeName.Length == 0)
            return null;

        var name = map.TryGetValue("name", out var nameEl) && nameEl.Name.LocalName == "string"
            ? nameEl.Value
            : null;
        var patterns = map.TryGetValue("patterns", out var patEl)
            ? ParsePlistRuleList(patEl)
            : Array.Empty<TextMateRule>();
        var repository = map.TryGetValue("repository", out var repoEl)
            ? ParsePlistRuleDictionary(repoEl)
            : new Dictionary<string, TextMateRule>(StringComparer.Ordinal);
        var injections = map.TryGetValue("injections", out var injEl)
            ? ParsePlistRuleDictionary(injEl)
            : new Dictionary<string, TextMateRule>(StringComparer.Ordinal);

        return new TextMateGrammar(scopeName, name, patterns, repository, injections);
    }

    private static string? ReadString(JsonElement obj, string property) =>
        obj.TryGetProperty(property, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString()
            : null;

    private static bool ReadBool(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var el)) return false;
        return el.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.Number => el.TryGetInt32(out var n) && n != 0,
            _ => false,
        };
    }

    private static IReadOnlyList<TextMateRule> ReadRuleList(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var el) || el.ValueKind != JsonValueKind.Array)
            return Array.Empty<TextMateRule>();

        var list = new List<TextMateRule>(el.GetArrayLength());
        foreach (var item in el.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object)
                list.Add(ParseJsonRule(item));
        }
        return list;
    }

    private static IReadOnlyDictionary<string, TextMateRule> ReadRuleDictionary(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var el) || el.ValueKind != JsonValueKind.Object)
            return new Dictionary<string, TextMateRule>(StringComparer.Ordinal);

        var dict = new Dictionary<string, TextMateRule>(StringComparer.Ordinal);
        foreach (var prop in el.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.Object)
                dict[prop.Name] = ParseJsonRule(prop.Value);
        }
        return dict;
    }

    private static IReadOnlyDictionary<int, TextMateCapture>? ReadCaptures(JsonElement obj, string property)
    {
        if (!obj.TryGetProperty(property, out var el) || el.ValueKind != JsonValueKind.Object)
            return null;

        Dictionary<int, TextMateCapture>? dict = null;
        foreach (var prop in el.EnumerateObject())
        {
            if (prop.Value.ValueKind != JsonValueKind.Object)
                continue;
            if (!int.TryParse(prop.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var groupIndex) || groupIndex < 0)
                continue;

            var name = ReadString(prop.Value, "name");
            var patterns = ReadRuleList(prop.Value, "patterns");
            if (string.IsNullOrWhiteSpace(name) && patterns.Count == 0)
                continue;

            dict ??= new Dictionary<int, TextMateCapture>();
            dict[groupIndex] = new TextMateCapture(name, patterns);
        }
        return dict;
    }

    private static TextMateRule ParseJsonRule(JsonElement obj) =>
        new(
            name: ReadString(obj, "name"),
            contentName: ReadString(obj, "contentName"),
            include: ReadString(obj, "include"),
            matchPattern: ReadString(obj, "match"),
            beginPattern: ReadString(obj, "begin"),
            endPattern: ReadString(obj, "end"),
            whilePattern: ReadString(obj, "while"),
            applyEndPatternLast: ReadBool(obj, "applyEndPatternLast"),
            captures: ReadCaptures(obj, "captures"),
            beginCaptures: ReadCaptures(obj, "beginCaptures"),
            endCaptures: ReadCaptures(obj, "endCaptures"),
            whileCaptures: ReadCaptures(obj, "whileCaptures"),
            patterns: ReadRuleList(obj, "patterns"),
            repository: ReadRuleDictionary(obj, "repository"));

    private static Dictionary<string, XElement> ReadPlistDict(XElement dictElement)
    {
        var map = new Dictionary<string, XElement>(StringComparer.Ordinal);
        string? currentKey = null;
        foreach (var child in dictElement.Elements())
        {
            if (child.Name.LocalName == "key")
            {
                currentKey = child.Value;
            }
            else if (currentKey is not null)
            {
                map[currentKey] = child;
                currentKey = null;
            }
        }
        return map;
    }

    private static IReadOnlyList<TextMateRule> ParsePlistRuleList(XElement arrayEl)
    {
        if (arrayEl.Name.LocalName != "array")
            return Array.Empty<TextMateRule>();

        var list = new List<TextMateRule>();
        foreach (var child in arrayEl.Elements("dict"))
            list.Add(ParsePlistRule(child));
        return list;
    }

    private static IReadOnlyDictionary<string, TextMateRule> ParsePlistRuleDictionary(XElement dictEl)
    {
        var result = new Dictionary<string, TextMateRule>(StringComparer.Ordinal);
        if (dictEl.Name.LocalName != "dict")
            return result;

        foreach (var (key, value) in ReadPlistDict(dictEl))
        {
            if (value.Name.LocalName == "dict")
                result[key] = ParsePlistRule(value);
        }
        return result;
    }

    private static IReadOnlyDictionary<int, TextMateCapture>? ParsePlistCaptures(XElement dictEl)
    {
        if (dictEl.Name.LocalName != "dict")
            return null;

        Dictionary<int, TextMateCapture>? result = null;
        foreach (var (key, value) in ReadPlistDict(dictEl))
        {
            if (value.Name.LocalName != "dict")
                continue;
            if (!int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) || index < 0)
                continue;

            var inner = ReadPlistDict(value);
            var name = inner.TryGetValue("name", out var nEl) && nEl.Name.LocalName == "string" ? nEl.Value : null;
            var patterns = inner.TryGetValue("patterns", out var pEl) ? ParsePlistRuleList(pEl) : Array.Empty<TextMateRule>();
            if (string.IsNullOrWhiteSpace(name) && patterns.Count == 0)
                continue;

            result ??= new Dictionary<int, TextMateCapture>();
            result[index] = new TextMateCapture(name, patterns);
        }
        return result;
    }

    private static TextMateRule ParsePlistRule(XElement dictEl)
    {
        var map = ReadPlistDict(dictEl);
        string? Str(string k) => map.TryGetValue(k, out var el) && el.Name.LocalName == "string" ? el.Value : null;
        bool Bool(string k)
        {
            if (!map.TryGetValue(k, out var el)) return false;
            return el.Name.LocalName switch
            {
                "true" => true,
                "integer" => int.TryParse(el.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n != 0,
                _ => false,
            };
        }

        return new TextMateRule(
            name: Str("name"),
            contentName: Str("contentName"),
            include: Str("include"),
            matchPattern: Str("match"),
            beginPattern: Str("begin"),
            endPattern: Str("end"),
            whilePattern: Str("while"),
            applyEndPatternLast: Bool("applyEndPatternLast"),
            captures: map.TryGetValue("captures", out var cap) ? ParsePlistCaptures(cap) : null,
            beginCaptures: map.TryGetValue("beginCaptures", out var bcap) ? ParsePlistCaptures(bcap) : null,
            endCaptures: map.TryGetValue("endCaptures", out var ecap) ? ParsePlistCaptures(ecap) : null,
            whileCaptures: map.TryGetValue("whileCaptures", out var wcap) ? ParsePlistCaptures(wcap) : null,
            patterns: map.TryGetValue("patterns", out var pats) ? ParsePlistRuleList(pats) : null,
            repository: map.TryGetValue("repository", out var repo) ? ParsePlistRuleDictionary(repo) : null);
    }
}

/// <summary>
/// Translates common Oniguruma regex constructs used in VS Code TextMate grammars into safe, bounded .NET
/// <see cref="Regex"/> instances.
/// </summary>
internal static class TextMateRegexTranslator
{
    private static readonly TimeSpan s_matchTimeout = TimeSpan.FromMilliseconds(50);

    public static bool ContainsAnchorG(string pattern)
    {
        bool inClass = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\' && i + 1 < pattern.Length)
            {
                if (!inClass && pattern[i + 1] == 'G')
                    return true;
                i++;
                continue;
            }
            if (c == '[') inClass = true;
            else if (c == ']' && inClass) inClass = false;
        }
        return false;
    }

    public static bool ContainsBackreference(string pattern)
    {
        bool inClass = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\' && i + 1 < pattern.Length)
            {
                if (!inClass && pattern[i + 1] is >= '1' and <= '9')
                    return true;
                i++;
                continue;
            }
            if (c == '[') inClass = true;
            else if (c == ']' && inClass) inClass = false;
        }
        return false;
    }

    public static string ResolveBackreferences(string pattern, Match beginMatch)
    {
        var sb = new StringBuilder(pattern.Length + 16);
        bool inClass = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\' && i + 1 < pattern.Length)
            {
                char next = pattern[i + 1];
                if (!inClass && next is >= '1' and <= '9')
                {
                    int groupNum = next - '0';
                    if (groupNum < beginMatch.Groups.Count && beginMatch.Groups[groupNum].Success)
                    {
                        sb.Append(Regex.Escape(beginMatch.Groups[groupNum].Value));
                    }
                    else
                    {
                        sb.Append('\\').Append(next);
                    }
                    i++;
                    continue;
                }
                sb.Append(c).Append(next);
                i++;
                continue;
            }

            if (c == '[') inClass = true;
            else if (c == ']' && inClass) inClass = false;
            sb.Append(c);
        }
        return sb.ToString();
    }

    public static Regex? TryCompile(string onigurumaPattern)
    {
        if (string.IsNullOrEmpty(onigurumaPattern))
            return null;

        var translated = Translate(onigurumaPattern);
        try
        {
            return new Regex(
                translated,
                RegexOptions.CultureInvariant | RegexOptions.Multiline,
                s_matchTimeout);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    internal static string Translate(string pattern)
    {
        var sb = new StringBuilder(pattern.Length + 16);
        bool inClass = false;
        int classStart = -1;

        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];

            if (c == '\\' && i + 1 < pattern.Length)
            {
                char next = pattern[i + 1];
                if (next == 'h')
                {
                    sb.Append(inClass ? " \\t" : "[ \\t]");
                    i++;
                    continue;
                }
                if (next == 'H')
                {
                    sb.Append(inClass ? "^ \\t" : "[^ \\t]");
                    i++;
                    continue;
                }
                sb.Append(c).Append(next);
                i++;
                continue;
            }

            if (inClass)
            {
                // POSIX character classes inside [...], e.g. [[:alpha:]_], [[:xdigit:]]
                if (c == '[' && i + 2 < pattern.Length && pattern[i + 1] == ':')
                {
                    int close = pattern.IndexOf(":]", i + 2, StringComparison.Ordinal);
                    if (close > i + 2)
                    {
                        var posix = pattern.AsSpan(i + 2, close - (i + 2));
                        if (TryMapPosixClass(posix, out var mapped))
                        {
                            sb.Append(mapped);
                            i = close + 1;
                            continue;
                        }
                    }
                }

                if (c == ']' && i > classStart + 1)
                    inClass = false;

                sb.Append(c);
                continue;
            }

            if (c == '[')
            {
                inClass = true;
                classStart = i;
                if (i + 1 < pattern.Length && pattern[i + 1] == '^')
                    classStart = i + 1;
                sb.Append(c);
                continue;
            }

            // Convert simple possessive quantifiers (*+, ++, ?+) into non-possessive or atomic equivalents
            // so .NET Regex accepts Oniguruma grammars cleanly.
            if (c == '+' && i > 0 && pattern[i - 1] is '*' or '+' or '?' or '}')
            {
                // Avoid stripping escaped \+ or valid ++ when previous char was escaped
                if (!IsPrecededByOddBackslashes(pattern, i - 1))
                {
                    // .NET Regex does not support possessive '+' suffix; omitting the possessive modifier
                    // preserves identical matching for well-formed token rules while keeping compilation valid.
                    continue;
                }
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool IsPrecededByOddBackslashes(string s, int index)
    {
        int count = 0;
        for (int j = index - 1; j >= 0 && s[j] == '\\'; j--)
            count++;
        return (count & 1) == 1;
    }

    private static bool TryMapPosixClass(ReadOnlySpan<char> name, out string mapped)
    {
        mapped = name switch
        {
            "alpha" => "A-Za-z",
            "alnum" => "A-Za-z0-9",
            "ascii" => "\\x00-\\x7F",
            "blank" => " \\t",
            "cntrl" => "\\x00-\\x1F\\x7F",
            "digit" => "0-9",
            "graph" => "\\x21-\\x7E",
            "lower" => "a-z",
            "print" => "\\x20-\\x7E",
            "punct" => "!\"#$%&'()*+,\\-./:;<=>?@\\[\\\\\\]^_`{|}~",
            "space" => "\\s",
            "upper" => "A-Z",
            "word" => "A-Za-z0-9_",
            "xdigit" => "0-9A-Fa-f",
            _ => string.Empty,
        };
        return mapped.Length > 0;
    }
}
