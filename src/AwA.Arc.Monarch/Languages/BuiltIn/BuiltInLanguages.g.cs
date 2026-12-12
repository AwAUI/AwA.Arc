#nullable enable
// Built-in core Monarch languages plus extensibility hook for AwA.Arc.Monarch.Languages.Extra.

namespace AwA.Arc.Editor.Languages.BuiltIn;

/// <summary>Built-in core languages and any registered extra Monarch language packs.</summary>
internal static class BuiltInLanguages
{
    private static readonly object s_gate = new();
    private static BuiltInLanguage[]? s_allCache;
    private static readonly List<BuiltInLanguage> s_extra = [];

    /// <summary>The 21 mainstream core languages bundled directly in <c>AwA.Arc.Monarch</c>.</summary>
    public static IReadOnlyList<BuiltInLanguage> Core { get; } =
    [
        CLanguage.Definition,
        CppLanguage.Definition,
        CsharpLanguage.Definition,
        CssLanguage.Definition,
        DockerfileLanguage.Definition,
        GoLanguage.Definition,
        GraphqlLanguage.Definition,
        HtmlLanguage.Definition,
        IniLanguage.Definition,
        JavaLanguage.Definition,
        JavascriptLanguage.Definition,
        MarkdownLanguage.Definition,
        PythonLanguage.Definition,
        RazorLanguage.Definition,
        RustLanguage.Definition,
        ScssLanguage.Definition,
        ShellLanguage.Definition,
        SqlLanguage.Definition,
        TypescriptLanguage.Definition,
        XmlLanguage.Definition,
        YamlLanguage.Definition,
    ];

    /// <summary>All built-in languages currently registered (Core + any loaded extra language packs).</summary>
    public static IReadOnlyList<BuiltInLanguage> All
    {
        get
        {
            var cached = Volatile.Read(ref s_allCache);
            if (cached is not null) return cached;
            lock (s_gate)
            {
                if (s_allCache is not null) return s_allCache;
                if (s_extra.Count == 0)
                {
                    s_allCache = [.. Core];
                }
                else
                {
                    var merged = new List<BuiltInLanguage>(Core.Count + s_extra.Count);
                    merged.AddRange(Core);
                    merged.AddRange(s_extra);
                    merged.Sort(static (a, b) => string.CompareOrdinal(a.Id, b.Id));
                    s_allCache = [.. merged];
                }
                return s_allCache;
            }
        }
    }

    /// <summary>Registers additional <see cref="BuiltInLanguage"/> definitions (idempotent by language id).</summary>
    internal static void RegisterExtra(IReadOnlyList<BuiltInLanguage> languages)
    {
        ArgumentNullException.ThrowIfNull(languages);
        lock (s_gate)
        {
            var existing = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lang in Core) existing.Add(lang.Id);
            foreach (var lang in s_extra) existing.Add(lang.Id);
            bool added = false;
            foreach (var lang in languages)
            {
                if (existing.Add(lang.Id))
                {
                    s_extra.Add(lang);
                    added = true;
                }
            }
            if (added)
            {
                Volatile.Write(ref s_allCache, null);
            }
        }
    }
}
