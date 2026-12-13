using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Standalone.Monarch;
using static AwA.Arc.Editor.Standalone.Monarch.MonarchBuilder;

namespace AwA.Arc;

/// <summary>
/// Shared built-in Monarch language index used by both <see cref="EditorDocument"/> and <see cref="CodeEditor"/>.
/// Adds built-in Monarch grammars for <c>json</c>, <c>jsonc</c>, <c>typescriptreact</c>, and <c>javascriptreact</c>
/// on top of <see cref="BuiltInLanguages.All"/> without modifying <c>AwA.Arc.Monarch</c>.
/// </summary>
internal static class BuiltInLanguageSupport
{
    private static readonly string[] s_markupEmbeddedLanguages = ["css", "javascript", "typescript", "json", "jsonc", "html"];
    private static readonly Lazy<Dictionary<string, BuiltInLanguage>> s_index = new(BuildIndex);

    private static readonly BuiltInLanguage s_jsonLanguage = CreateJsonBuiltInLanguage(
        id: "json",
        allowComments: false,
        extensions: [".json", ".bowerrc", ".jshintrc", ".jscsrc", ".eslintrc", ".babelrc"],
        aliases: ["JSON", "json"]);

    private static readonly BuiltInLanguage s_jsoncLanguage = CreateJsonBuiltInLanguage(
        id: "jsonc",
        allowComments: true,
        extensions: [".jsonc"],
        aliases: ["JSON with Comments", "jsonc"]);

    private static readonly BuiltInLanguage s_typescriptReactLanguage = new(
        new LanguageExtensionPoint("typescriptreact")
        {
            Extensions = [".tsx"],
            Aliases = ["TypeScript React", "tsx", "typescriptreact"],
            Mimetypes = ["text/typescript"],
        },
        TypescriptLanguage.Definition.CreateConfiguration,
        TypescriptLanguage.Definition.CreateMonarchLanguage);

    private static readonly BuiltInLanguage s_javascriptReactLanguage = new(
        new LanguageExtensionPoint("javascriptreact")
        {
            Extensions = [".jsx"],
            Aliases = ["JavaScript React", "jsx", "javascriptreact"],
            Mimetypes = ["text/javascript"],
        },
        JavascriptLanguage.Definition.CreateConfiguration,
        JavascriptLanguage.Definition.CreateMonarchLanguage);

    private static Dictionary<string, BuiltInLanguage> BuildIndex()
    {
        var all = BuiltInLanguages.All;
        var map = new Dictionary<string, BuiltInLanguage>((all.Count + 4) * 2, StringComparer.OrdinalIgnoreCase);

        void Add(BuiltInLanguage lang)
        {
            map.TryAdd(lang.Id, lang);
            if (lang.Registration.Aliases is { } aliases)
            {
                foreach (var alias in aliases)
                {
                    if (!string.IsNullOrEmpty(alias)) map.TryAdd(alias, lang);
                }
            }
        }

        foreach (var lang in all) Add(lang);
        Add(s_jsonLanguage);
        Add(s_jsoncLanguage);
        Add(s_typescriptReactLanguage);
        Add(s_javascriptReactLanguage);

        // Common short aliases that callers or files.associations may pass.
        if (map.TryGetValue("csharp", out var cs)) map.TryAdd("cs", cs);
        if (map.TryGetValue("markdown", out var md)) map.TryAdd("md", md);
        if (map.TryGetValue("shell", out var sh))
        {
            map.TryAdd("sh", sh);
            map.TryAdd("bash", sh);
            map.TryAdd("zsh", sh);
            map.TryAdd("shellscript", sh);
        }
        if (map.TryGetValue("yaml", out var yml)) map.TryAdd("yml", yml);

        return map;
    }

    public static bool TryGet(string? idOrAlias, out BuiltInLanguage language)
    {
        if (string.IsNullOrWhiteSpace(idOrAlias))
        {
            language = null!;
            return false;
        }
        return s_index.Value.TryGetValue(idOrAlias, out language!);
    }

    public static string EnsureRegistered(LanguageServices services, HashSet<string> registered, string? idOrAlias)
    {
        if (string.IsNullOrWhiteSpace(idOrAlias) || idOrAlias.Equals(LanguageIds.PlaintextLanguageId, StringComparison.OrdinalIgnoreCase))
        {
            return LanguageIds.PlaintextLanguageId;
        }

        if (s_index.Value.TryGetValue(idOrAlias, out var lang))
        {
            RegisterLanguageAndEmbedded(services, registered, lang);
            return lang.Id;
        }

        var langs = services.LanguageService;
        return langs.IsRegisteredLanguageId(idOrAlias)
            ? idOrAlias
            : langs.GetLanguageIdByLanguageName(idOrAlias) ?? idOrAlias;
    }

    public static void EnsureTokenizerReady(LanguageServices services, string languageId)
    {
        if (string.IsNullOrEmpty(languageId) || languageId.Equals(LanguageIds.PlaintextLanguageId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var registry = services.TokenizationRegistry;
        if (registry.Get(languageId) is null && !registry.IsResolved(languageId))
        {
            // Built-in Monarch factories resolve synchronously via Task.FromResult; await completion if needed.
            var task = registry.GetOrCreateAsync(languageId);
            if (!task.IsCompleted)
            {
                _ = task;
            }
        }
    }

    private static void RegisterLanguageAndEmbedded(LanguageServices services, HashSet<string> registered, BuiltInLanguage lang)
    {
        if (!registered.Add(lang.Id))
        {
            return;
        }

        lang.RegisterPermanent(services);

        if (lang.Id is "html" or "markdown" or "php" or "handlebars" or "razor" or "pug" or "twig" or "liquid" or "xml" or "mdx")
        {
            foreach (var embedded in s_markupEmbeddedLanguages)
            {
                if (registered.Add(embedded) && s_index.Value.TryGetValue(embedded, out var embLang))
                {
                    embLang.RegisterPermanent(services);
                }
            }
        }
    }

    private static BuiltInLanguage CreateJsonBuiltInLanguage(
        string id,
        bool allowComments,
        string[] extensions,
        string[] aliases) =>
        new(
            new LanguageExtensionPoint(id)
            {
                Extensions = extensions,
                Aliases = aliases,
                Mimetypes = ["application/json"],
            },
            () => new LanguageConfiguration
            {
                Comments = allowComments ? new CommentRule { LineComment = "//", BlockComment = ("/*", "*/") } : null,
                Brackets = [("{", "}"), ("[", "]")],
                AutoClosingPairs =
                [
                    new AutoClosingPairConditional("{", "}"),
                    new AutoClosingPairConditional("[", "]"),
                    new AutoClosingPairConditional("\"", "\"") { NotIn = ["string", "comment"] },
                ],
                SurroundingPairs =
                [
                    new AutoClosingPair("{", "}"),
                    new AutoClosingPair("[", "]"),
                    new AutoClosingPair("\"", "\""),
                ],
            },
            () =>
            {
                var rootRules = new List<MonarchLanguageRule>
                {
                    R("[ \\t\\r\\n]+", ""),
                };

                if (allowComments)
                {
                    rootRules.Add(R("\\/\\*", "comment", "@comment"));
                    rootRules.Add(R("\\/\\/.*$", "comment"));
                }

                // Property keys ("key":) get string.key.json; string values get string.value.json.
                rootRules.Add(R("\"(?:[^\"\\\\]|\\\\.)*\"(?=\\s*:)", "string.key.json"));
                rootRules.Add(R("\"(?:[^\"\\\\]|\\\\.)*\"", "string.value.json"));
                rootRules.Add(R("\"([^\"\\\\]|\\\\.)*$", "string.invalid"));
                rootRules.Add(R("-?(?:0|[1-9]\\d*)(?:\\.\\d+)?(?:[eE][+-]?\\d+)?", "number"));
                rootRules.Add(R("\\b(?:true|false|null)\\b", "constant"));
                rootRules.Add(R("[{}]", "delimiter.bracket"));
                rootRules.Add(R("[\\[\\]]", "delimiter.array"));
                rootRules.Add(R(":", "delimiter.colon"));
                rootRules.Add(R(",", "delimiter.comma"));

                var states = new MonarchStates
                {
                    ["root"] = rootRules,
                };

                if (allowComments)
                {
                    states["comment"] =
                    [
                        R("[^\\/*]+", "comment"),
                        R("\\*\\/", "comment", "@pop"),
                        R("[\\/*]", "comment"),
                    ];
                }

                return new MonarchLanguage
                {
                    DefaultToken = "",
                    TokenPostfix = "",
                    Brackets =
                    [
                        new("{", "}", "delimiter.bracket"),
                        new("[", "]", "delimiter.array"),
                    ],
                    Tokenizer = states,
                };
            });
}
