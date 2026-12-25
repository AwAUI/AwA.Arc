using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Standalone.Monarch;
using static AwA.Arc.Editor.Standalone.Monarch.MonarchBuilder;

namespace AwA.Arc;

/// <summary>
/// Shared built-in Monarch language index used by both <see cref="EditorDocument"/> and <see cref="CodeEditor"/>.
/// Adds built-in Monarch grammars for <c>json</c>, <c>jsonc</c>, <c>typescriptreact</c>, and <c>javascriptreact</c>
/// and enhances offline Dark Modern highlighting for <c>csharp</c>, <c>markdown</c>, <c>typescript</c>, and
/// <c>python</c> on top of <see cref="BuiltInLanguages.All"/> without modifying generated <c>AwA.Arc.Monarch</c> files.
/// </summary>
internal static class BuiltInLanguageSupport
{
    private static readonly string[] s_markupEmbeddedLanguages =
        ["css", "javascript", "typescript", "json", "jsonc", "html", "csharp", "python", "shell", "yaml", "xml"];
    private static readonly Lazy<Dictionary<string, BuiltInLanguage>> s_index = new(BuildIndex);

    private static readonly BuiltInLanguage s_csharpLanguage = CreateEnhancedCSharpLanguage();
    private static readonly BuiltInLanguage s_markdownLanguage = CreateEnhancedMarkdownLanguage();
    private static readonly BuiltInLanguage s_typescriptLanguage = CreateEnhancedTypeScriptLanguage();
    private static readonly BuiltInLanguage s_pythonLanguage = CreateEnhancedPythonLanguage();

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

    private static readonly BuiltInLanguage s_formulaLanguage = CreateFormulaBuiltInLanguage();

    private static readonly BuiltInLanguage s_typescriptReactLanguage = new(
        new LanguageExtensionPoint("typescriptreact")
        {
            Extensions = [".tsx"],
            Aliases = ["TypeScript React", "tsx", "typescriptreact"],
            Mimetypes = ["text/typescript"],
        },
        TypescriptLanguage.Definition.CreateConfiguration,
        CreateEnhancedTypeScriptMonarchLanguage);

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
        var map = new Dictionary<string, BuiltInLanguage>((all.Count + 8) * 2, StringComparer.OrdinalIgnoreCase);

        void Add(BuiltInLanguage lang, bool overwrite = false)
        {
            if (overwrite) map[lang.Id] = lang;
            else map.TryAdd(lang.Id, lang);

            if (lang.Registration.Aliases is { } aliases)
            {
                foreach (var alias in aliases)
                {
                    if (string.IsNullOrEmpty(alias)) continue;
                    if (overwrite) map[alias] = lang;
                    else map.TryAdd(alias, lang);
                }
            }
        }

        foreach (var lang in all) Add(lang);

        // Enhanced offline Dark Modern Monarch grammars (do not mutate generated .g.cs definitions).
        Add(s_csharpLanguage, overwrite: true);
        Add(s_markdownLanguage, overwrite: true);
        Add(s_typescriptLanguage, overwrite: true);
        Add(s_pythonLanguage, overwrite: true);

        Add(s_jsonLanguage);
        Add(s_jsoncLanguage);
        Add(s_formulaLanguage);
        Add(s_typescriptReactLanguage);
        Add(s_javascriptReactLanguage);

        // Common short aliases that callers or files.associations may pass.
        if (map.TryGetValue("csharp", out var cs)) map["cs"] = cs;
        if (map.TryGetValue("markdown", out var md)) map["md"] = md;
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

        if (CodeEditorLanguages.TryResolveAliasToId(idOrAlias, out var customId)
            && (CodeEditorLanguages.ShouldOverrideBuiltIn(customId) || !s_index.Value.ContainsKey(idOrAlias)))
        {
            CodeEditorLanguages.TryApplyTo(services, registered, customId);
            return customId;
        }

        if (s_index.Value.TryGetValue(idOrAlias, out var lang))
        {
            RegisterLanguageAndEmbedded(services, registered, lang);
            return lang.Id;
        }

        if (CodeEditorLanguages.TryApplyTo(services, registered, idOrAlias))
        {
            return idOrAlias;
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

    private static BuiltInLanguage CreateEnhancedCSharpLanguage() =>
        new(
            CsharpLanguage.Definition.Registration,
            CsharpLanguage.Definition.CreateConfiguration,
            CreateEnhancedCSharpMonarchLanguage);

    private static MonarchLanguage CreateEnhancedCSharpMonarchLanguage() =>
        new()
        {
            DefaultToken = "",
            TokenPostfix = ".cs",
            Brackets =
            [
                new("{", "}", "delimiter.curly"),
                new("[", "]", "delimiter.square"),
                new("(", ")", "delimiter.parenthesis"),
                new("<", ">", "delimiter.angle"),
            ],
            Attributes = new MonarchAttributes
            {
                ["controlKeywords"] = MonarchValue.StringArray([
                    "if", "else", "switch", "case", "default", "for", "foreach", "while", "do",
                    "break", "continue", "goto", "return", "throw", "try", "catch", "finally",
                    "yield", "await", "when",
                ]),
                ["keywords"] = MonarchValue.StringArray([
                    "extern", "alias", "using", "global", "bool", "decimal", "sbyte", "byte", "short", "ushort",
                    "int", "uint", "long", "ulong", "nint", "nuint", "char", "float", "double", "object",
                    "dynamic", "string", "assembly", "is", "as", "not", "and", "or", "with", "ref", "out", "in",
                    "this", "base", "new", "typeof", "void", "checked", "unchecked", "delegate", "var", "const",
                    "lock", "from", "let", "where", "join", "on", "equals", "into", "orderby", "ascending",
                    "descending", "select", "group", "by", "namespace", "partial", "class", "record", "struct",
                    "interface", "enum", "field", "event", "method", "param", "public", "protected", "internal",
                    "private", "file", "abstract", "sealed", "static", "readonly", "volatile", "virtual",
                    "override", "params", "required", "scoped", "init", "get", "set", "add", "remove", "operator",
                    "true", "false", "implicit", "explicit", "null", "async", "fixed", "sizeof", "stackalloc",
                    "unsafe", "nameof",
                ]),
                ["namespaceFollows"] = MonarchValue.StringArray(["namespace", "using"]),
                ["operators"] = MonarchValue.StringArray([
                    "=", "??", "??=", "||", "&&", "|", "^", "&", "==", "!=", "<=", ">=", "<<", "+", "-", "*",
                    "/", "%", "!", "~", "++", "--", "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^=", "<<=",
                    ">>=", ">>>=", ">>", ">>>", "=>", "?", ":",
                ]),
                ["symbols"] = RegExp("[=><!~?:&|+\\-*\\/\\^%]+"),
                ["escapes"] = RegExp("\\\\(?:[abfnrtv\\\\\"'0]|x[0-9A-Fa-f]{1,4}|u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8})"),
            },
            Tokenizer = new MonarchStates
            {
                ["root"] =
                [
                    Include("@whitespace"),
                    R("\\$+\"\"\"", Token("string.quote", next: "@rawinterpstring")),
                    R("\"\"\"", Token("string.quote", next: "@rawstring")),
                    R("\\$\\@\"|\\@\\$\"", Token("string.quote", next: "@litinterpstring")),
                    R("\\@\"", Token("string.quote", next: "@litstring")),
                    R("\\$\"", Token("string.quote", next: "@interpolatedstring")),
                    R("\"([^\"\\\\]|\\\\.)*$", "string.invalid"),
                    R("\"", Token("string.quote", next: "@string")),
                    R("'[^\\\\']'", "string"),
                    R("(')(@escapes)(')", Groups("string", "string.escape", "string")),
                    R("'", "string.invalid"),
                    R("(interface)(\\s+)([A-Z]\\w*)", Groups("keyword", "", "interface")),
                    R("(struct)(\\s+)([A-Z]\\w*)", Groups("keyword", "", "struct")),
                    R("(enum)(\\s+)([A-Z]\\w*)", Groups("keyword", "", "enum")),
                    R("(class|record)(\\s+)([A-Z]\\w*)", Groups("keyword", "", "class")),
                    R("(new)(\\s+)([A-Z]\\w*)", Groups("keyword", "", "type.identifier")),
                    R("@@?[a-zA-Z_]\\w*(?=\\s*\\(|<[^<>\\r\\n]+>\\s*\\()", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@default", "function"))),
                    R("[A-Z]\\w*", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@default", "type.identifier"))),
                    R("@@?[a-z_]\\w*", Cases(
                        ("@namespaceFollows", Token("keyword", next: "@namespace")),
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@default", "variable"))),
                    R("}", Cases(
                        ("$S2==interpolatedstring", Token("delimiter.curly", next: "@pop")),
                        ("$S2==litinterpstring", Token("delimiter.curly", next: "@pop")),
                        ("$S2==rawinterpstring", Token("delimiter.curly", next: "@pop")),
                        ("@default", "@brackets"))),
                    R("[{}()\\[\\]]", "@brackets"),
                    R("[<>](?!@symbols)", "@brackets"),
                    R("\\.\\.", "delimiter"),
                    R("\\.", "delimiter", "@member"),
                    R("@symbols", Cases(
                        ("@operators", "delimiter"),
                        ("@default", ""))),
                    R("[0-9_]*\\.[0-9_]+([eE][\\-+]?\\d+)?[fFdDmM]?", "number.float"),
                    R("0[xX][0-9a-fA-F_]+[uUlL]*", "number.hex"),
                    R("0[bB][01_]+[uUlL]*", "number.hex"),
                    R("[0-9_]+[uUlLfFdDmM]*", "number"),
                    R("[;,]", "delimiter"),
                ],
                ["member"] =
                [
                    R("[a-zA-Z_]\\w*(?=\\s*\\(|<[^<>\\r\\n]+>\\s*\\()", Cases(
                        ("@controlKeywords", Token("keyword.flow", next: "@pop")),
                        ("@keywords", Token("keyword", next: "@pop")),
                        ("@default", Token("function", next: "@pop")))),
                    R("[a-zA-Z_]\\w*", Cases(
                        ("@controlKeywords", Token("keyword.flow", next: "@pop")),
                        ("@keywords", Token("keyword", next: "@pop")),
                        ("@default", Token("property", next: "@pop")))),
                    R("", "", "@pop"),
                ],
                ["namespace"] =
                [
                    Include("@whitespace"),
                    R("[A-Z]\\w*", "namespace"),
                    R("[\\.=]", "delimiter"),
                    R("", "", "@pop"),
                ],
                ["xmldoc"] =
                [
                    R("(<\\/?[a-zA-Z_][\\w:-]*)(\\s+)([a-zA-Z_][\\w:-]*)(=)(\"[^\"]*\"|'[^']*')(\\s*)(\\/?>)$",
                        Groups("comment.doc.tag", "comment.doc", "attribute.name", "comment.doc.tag", "string", "comment.doc", Token("comment.doc.tag", next: "@pop"))),
                    R("(<\\/?[a-zA-Z_][\\w:-]*)(\\s+)([a-zA-Z_][\\w:-]*)(=)(\"[^\"]*\"|'[^']*')(\\s*)(\\/?>)",
                        Groups("comment.doc.tag", "comment.doc", "attribute.name", "comment.doc.tag", "string", "comment.doc", "comment.doc.tag")),
                    R("(<\\/?[a-zA-Z_][\\w:-]*)(\\s*)(\\/?>)$",
                        Groups("comment.doc.tag", "comment.doc", Token("comment.doc.tag", next: "@pop"))),
                    R("(<\\/?[a-zA-Z_][\\w:-]*)(\\s*)(\\/?>)",
                        Groups("comment.doc.tag", "comment.doc", "comment.doc.tag")),
                    R("[^<]+$", "comment.doc", "@pop"),
                    R("[^<]+", "comment.doc"),
                    R("<$", "comment.doc", "@pop"),
                    R("<", "comment.doc"),
                ],
                ["comment"] =
                [
                    R("[^\\/*]+", "comment"),
                    R("\\*/", "comment", "@pop"),
                    R("[\\/*]", "comment"),
                ],
                ["string"] =
                [
                    R("[^\\\\\"]+", "string"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape.invalid"),
                    R("\"", Token("string.quote", next: "@pop")),
                ],
                ["litstring"] =
                [
                    R("[^\"]+", "string"),
                    R("\"\"", "string.escape"),
                    R("\"", Token("string.quote", next: "@pop")),
                ],
                ["litinterpstring"] =
                [
                    R("[^\"{]+", "string"),
                    R("\"\"", "string.escape"),
                    R("\\{\\{|\\}\\}", "string.escape"),
                    R("\\{", Token("delimiter.curly", next: "root.litinterpstring")),
                    R("\"", Token("string.quote", next: "@pop")),
                ],
                ["interpolatedstring"] =
                [
                    R("[^\\\\\"{]+", "string"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape.invalid"),
                    R("\\{\\{|\\}\\}", "string.escape"),
                    R("\\{", Token("delimiter.curly", next: "root.interpolatedstring")),
                    R("\"", Token("string.quote", next: "@pop")),
                ],
                ["rawstring"] =
                [
                    R("\"\"\"", Token("string.quote", next: "@pop")),
                    R("[^\"]+", "string"),
                    R("\"", "string"),
                ],
                ["rawinterpstring"] =
                [
                    R("\"\"\"", Token("string.quote", next: "@pop")),
                    R("\\{\\{|\\}\\}", "string.escape"),
                    R("\\{", Token("delimiter.curly", next: "root.rawinterpstring")),
                    R("[^\"{]+", "string"),
                    R("\"", "string"),
                ],
                ["whitespace"] =
                [
                    R("^[ \\t\\v\\f]*#\\s*(?:if|else|elif|endif|region|endregion|define|undef|pragma|nullable|warning|error|line|r|load)\\b.*$", "keyword.preprocessor"),
                    R("^[ \\t\\v\\f]*#\\w.*$", "keyword.preprocessor"),
                    R("[ \\t\\v\\f\\r\\n]+", ""),
                    R("\\/\\*", "comment", "@comment"),
                    R("\\/\\/\\/\\s*$", "comment.doc"),
                    R("\\/\\/\\/", "comment.doc", "@xmldoc"),
                    R("\\/\\/.*$", "comment"),
                ],
            },
        };

    private static BuiltInLanguage CreateEnhancedMarkdownLanguage() =>
        new(
            MarkdownLanguage.Definition.Registration,
            MarkdownLanguage.Definition.CreateConfiguration,
            CreateEnhancedMarkdownMonarchLanguage);

    private static MonarchLanguage CreateEnhancedMarkdownMonarchLanguage() =>
        new()
        {
            DefaultToken = "",
            TokenPostfix = ".md",
            Attributes = new MonarchAttributes
            {
                ["control"] = RegExp("[\\\\`*_\\[\\]{}()#+\\-\\.!]"),
                ["escapes"] = RegExp("\\\\(?:@control)"),
                ["empty"] = MonarchValue.StringArray([
                    "area", "base", "basefont", "br", "col", "frame", "hr", "img", "input", "isindex", "link", "meta",
                    "param",
                ]),
            },
            Tokenizer = new MonarchStates
            {
                ["root"] =
                [
                    R("^\\s*\\|", "@rematch", "@table_header"),
                    R("^(\\s{0,3})(#+(?:\\s+.*)?)$", Groups("white", "keyword")),
                    R("^\\s*(=+|\\-+)\\s*$", "keyword"),
                    R("^\\s*(?:(?:\\*[ ]?){3,}|(?:-[ ]?){3,}|(?:_[ ]?){3,})\\s*$", "meta.separator"),
                    R("^\\s*>+", "comment"),
                    R("^(\\s*)([-*+]|\\d+\\.)(?=\\s)", Groups("white", "keyword.list")),
                    R("^(\\t|[ ]{4})[^ ].*$", "string"),
                    R("^\\s*~~~\\s*((?:\\w|[\\/\\-#+])+)?\\s*$", Token("string", next: "@codeblock")),
                    R("^\\s*```\\s*((?:\\w|[\\/\\-#+])+).*$", Token("string", next: "@codeblockgh", nextEmbedded: "$1")),
                    R("^\\s*```\\s*$", Token("string", next: "@codeblock")),
                    Include("@linecontent"),
                ],
                ["table_header"] =
                [
                    Include("@table_common"),
                    R("[^\\|]+", "keyword.table.header"),
                ],
                ["table_body"] =
                [
                    Include("@table_common"),
                    Include("@linecontent"),
                ],
                ["table_common"] =
                [
                    R("\\s*[\\-:]+\\s*", Token("keyword.list", switchTo: "table_body")),
                    R("^\\s*\\|", "keyword.list"),
                    R("^\\s*[^\\|]", "@rematch", "@pop"),
                    R("^\\s*$", "@rematch", "@pop"),
                    R("\\|", "keyword.list"),
                ],
                ["codeblock"] =
                [
                    R("^\\s*~~~\\s*$", Token("string", next: "@pop")),
                    R("^\\s*```\\s*$", Token("string", next: "@pop")),
                    R(".*$", "variable.source"),
                ],
                ["codeblockgh"] =
                [
                    R("```\\s*$", Token("string", next: "@pop", nextEmbedded: "@pop")),
                    R("[^`]+", "variable.source"),
                ],
                ["linecontent"] =
                [
                    // Inline code MUST precede emphasis, links, and HTML tags so backtick spans with
                    // slashes, underscores, or `<Category>` placeholders stay unbroken and colored #CE9178.
                    R("``[^`\\r\\n]+``", "variable"),
                    R("`[^`\\r\\n]+`", "variable"),
                    R("&\\w+;", "string.escape"),
                    R("@escapes", "escape"),
                    R("\\*\\*(?:[^\\\\*`]|@escapes|\\*(?!\\*))+\\*\\*", "strong"),
                    R("\\b__(?:[^\\\\_`]|@escapes|_(?!_))+__\\b", "strong"),
                    R("\\*(?:[^\\\\*`]|@escapes)+\\*", "emphasis"),
                    R("\\b_(?:[^\\\\_`]|@escapes)+_\\b", "emphasis"),
                    R("\\{+[^}]+\\}+", "string.target"),
                    R("(!?\\[)((?:[^\\]\\\\]|@escapes)*)(\\]\\([^\\)]+\\))", Groups("string.link", "string.link", "string.link")),
                    R("(!?\\[)((?:[^\\]\\\\]|@escapes)*)(\\])", Groups("string.link", "string.link", "string.link")),
                    Include("html"),
                ],
                ["html"] =
                [
                    R("<(\\w+)\\/>", "tag"),
                    R("<(\\w+)(\\-|\\w)*", Cases(
                        ("@empty", Token("tag", next: "@tag.$1")),
                        ("@default", Token("tag", next: "@tag.$1")))),
                    R("<\\/(\\w+)(\\-|\\w)*\\s*>", Token("tag")),
                    R("<!--", "comment", "@comment"),
                ],
                ["comment"] =
                [
                    R("[^<\\-]+", "comment.content"),
                    R("-->", "comment", "@pop"),
                    R("<!--", "comment.content.invalid"),
                    R("[<\\-]", "comment.content"),
                ],
                ["tag"] =
                [
                    R("[ \\t\\r\\n]+", "white"),
                    R("(type)(\\s*=\\s*)(\")([^\"]+)(\")", Groups("attribute.name.html", "delimiter.html", "string.html", Token("string.html", switchTo: "@tag.$S2.$4"), "string.html")),
                    R("(type)(\\s*=\\s*)(')([^']+)(')", Groups("attribute.name.html", "delimiter.html", "string.html", Token("string.html", switchTo: "@tag.$S2.$4"), "string.html")),
                    R("(\\w+)(\\s*=\\s*)(\"[^\"]*\"|'[^']*')", Groups("attribute.name.html", "delimiter.html", "string.html")),
                    R("\\w+", "attribute.name.html"),
                    R("\\/>", "tag", "@pop"),
                    R(">", Cases(
                        ("$S2==style", Token("tag", switchTo: "embeddedStyle", nextEmbedded: "text/css")),
                        ("$S2==script", Cases(
                            ("$S3", Token("tag", switchTo: "embeddedScript", nextEmbedded: "$S3")),
                            ("@default", Token("tag", switchTo: "embeddedScript", nextEmbedded: "text/javascript")))),
                        ("@default", Token("tag", next: "@pop")))),
                ],
                ["embeddedStyle"] =
                [
                    R("[^<]+", ""),
                    R("<\\/style\\s*>", Token("@rematch", next: "@pop", nextEmbedded: "@pop")),
                    R("<", ""),
                ],
                ["embeddedScript"] =
                [
                    R("[^<]+", ""),
                    R("<\\/script\\s*>", Token("@rematch", next: "@pop", nextEmbedded: "@pop")),
                    R("<", ""),
                ],
            },
        };

    private static BuiltInLanguage CreateEnhancedTypeScriptLanguage() =>
        new(
            TypescriptLanguage.Definition.Registration,
            TypescriptLanguage.Definition.CreateConfiguration,
            CreateEnhancedTypeScriptMonarchLanguage);

    private static MonarchLanguage CreateEnhancedTypeScriptMonarchLanguage() =>
        new()
        {
            DefaultToken = "",
            TokenPostfix = ".ts",
            Brackets =
            [
                new("{", "}", "delimiter.bracket"),
                new("[", "]", "delimiter.square"),
                new("(", ")", "delimiter.parenthesis"),
                new("<", ">", "delimiter.angle"),
            ],
            Attributes = new MonarchAttributes
            {
                ["controlKeywords"] = MonarchValue.StringArray([
                    "break", "case", "catch", "continue", "default", "do", "else", "export", "finally",
                    "for", "from", "if", "import", "return", "switch", "throw", "try", "while", "with",
                    "yield", "await", "as", "of",
                ]),
                ["keywords"] = MonarchValue.StringArray([
                    "abstract", "asserts", "class", "const", "constructor", "debugger", "declare", "delete",
                    "enum", "extends", "false", "function", "get", "implements", "in", "infer", "instanceof",
                    "interface", "is", "keyof", "let", "module", "namespace", "new", "null", "out", "package",
                    "private", "protected", "public", "override", "readonly", "require", "global", "satisfies",
                    "set", "static", "super", "this", "true", "type", "typeof", "undefined", "unique", "var",
                    "void", "async",
                ]),
                ["typeKeywords"] = MonarchValue.StringArray([
                    "any", "bigint", "boolean", "never", "number", "object", "string", "symbol", "unknown",
                ]),
                ["operators"] = MonarchValue.StringArray([
                    "<=", ">=", "==", "!=", "===", "!==", "=>", "+", "-", "**", "*", "/", "%", "++", "--", "<<", "</",
                    ">>", ">>>", "&", "|", "^", "!", "~", "&&", "||", "??", "?", ":", "=", "+=", "-=", "*=", "**=", "/=",
                    "%=", "<<=", ">>=", ">>>=", "&=", "|=", "^=", "@",
                ]),
                ["symbols"] = RegExp("[=><!~?:&|+\\-*\\/\\^%]+"),
                ["escapes"] = RegExp("\\\\(?:[abfnrtv\\\\\"']|x[0-9A-Fa-f]{1,4}|u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8})"),
                ["digits"] = RegExp("\\d+(_+\\d+)*"),
                ["octaldigits"] = RegExp("[0-7]+(_+[0-7]+)*"),
                ["binarydigits"] = RegExp("[0-1]+(_+[0-1]+)*"),
                ["hexdigits"] = RegExp("[0-9a-fA-F]+(_+[0-9a-fA-F]+)*"),
                ["regexpctl"] = RegExp("[(){}\\[\\]\\$\\^|\\-*+?\\.]"),
                ["regexpesc"] = RegExp("\\\\(?:[bBdDfnrstvwWn0\\\\\\/]|@regexpctl|c[A-Z]|x[0-9a-fA-F]{2}|u[0-9a-fA-F]{4})"),
            },
            Tokenizer = new MonarchStates
            {
                ["root"] =
                [
                    R("[{}]", "delimiter.bracket"),
                    Include("common"),
                ],
                ["common"] =
                [
                    Include("@whitespace"),
                    R("(new)(\\s+)([A-Z][\\w$]*)", Groups("keyword", "", "type.identifier")),
                    R("@@[a-zA-Z_$][\\w$]*", "decorator"),
                    R("#?[a-z_$][\\w$]*(?=\\s*\\(|<[^<>\\r\\n]+>\\s*\\()", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@typeKeywords", "type"),
                        ("@default", "function"))),
                    R("#?[a-z_$][\\w$]*", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@typeKeywords", "type"),
                        ("@default", "variable"))),
                    R("[A-Z][\\w$]*", "type.identifier"),
                    R("\\/(?=([^\\\\\\/]|\\\\.)+\\/([dgimsuy]*)(\\s*)(\\.|;|,|\\)|\\]|\\}|$))", Token("regexp", next: "@regexp", bracket: "@open")),
                    R("[()\\[\\]]", "@brackets"),
                    R("[<>](?!@symbols)", "@brackets"),
                    R("!(?=([^=]|$))", "delimiter"),
                    R("@symbols", Cases(
                        ("@operators", "delimiter"),
                        ("@default", ""))),
                    R("(@digits)[eE]([\\-+]?(@digits))?", "number.float"),
                    R("(@digits)\\.(@digits)([eE][\\-+]?(@digits))?", "number.float"),
                    R("0[xX](@hexdigits)n?", "number.hex"),
                    R("0[oO]?(@octaldigits)n?", "number.octal"),
                    R("0[bB](@binarydigits)n?", "number.binary"),
                    R("(@digits)n?", "number"),
                    R("[;,.]", "delimiter"),
                    R("\"([^\"\\\\]|\\\\.)*$", "string.invalid"),
                    R("'([^'\\\\]|\\\\.)*$", "string.invalid"),
                    R("\"", "string", "@string_double"),
                    R("'", "string", "@string_single"),
                    R("`", "string", "@string_backtick"),
                ],
                ["whitespace"] =
                [
                    R("[ \\t\\r\\n]+", ""),
                    R("\\/\\*\\*(?!\\/)", "comment.doc", "@jsdoc"),
                    R("\\/\\*", "comment", "@comment"),
                    R("\\/\\/.*$", "comment"),
                ],
                ["comment"] =
                [
                    R("[^\\/*]+", "comment"),
                    R("\\*\\/", "comment", "@pop"),
                    R("[\\/*]", "comment"),
                ],
                ["jsdoc"] =
                [
                    R("[^\\/*]+", "comment.doc"),
                    R("\\*\\/", "comment.doc", "@pop"),
                    R("[\\/*]", "comment.doc"),
                ],
                ["regexp"] =
                [
                    R("(\\{)(\\d+(?:,\\d*)?)(\\})", Groups("regexp.escape.control", "regexp.escape.control", "regexp.escape.control")),
                    R("(\\[)(\\^?)(?=(?:[^\\]\\\\\\/]|\\\\.)+)", Groups("regexp.escape.control", Token("regexp.escape.control", next: "@regexrange"))),
                    R("(\\()(\\?:|\\?=|\\?!)", Groups("regexp.escape.control", "regexp.escape.control")),
                    R("[()]", "regexp.escape.control"),
                    R("@regexpctl", "regexp.escape.control"),
                    R("[^\\\\\\/]", "regexp"),
                    R("@regexpesc", "regexp.escape"),
                    R("\\\\\\.", "regexp.invalid"),
                    R("(\\/)([dgimsuy]*)", Groups(Token("regexp", next: "@pop", bracket: "@close"), "keyword.other")),
                ],
                ["regexrange"] =
                [
                    R("-", "regexp.escape.control"),
                    R("\\^", "regexp.invalid"),
                    R("@regexpesc", "regexp.escape"),
                    R("[^\\]]", "regexp"),
                    R("\\]", Token("regexp.escape.control", next: "@pop", bracket: "@close")),
                ],
                ["string_double"] =
                [
                    R("[^\\\\\"]+", "string"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape.invalid"),
                    R("\"", "string", "@pop"),
                ],
                ["string_single"] =
                [
                    R("[^\\\\']+", "string"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape.invalid"),
                    R("'", "string", "@pop"),
                ],
                ["string_backtick"] =
                [
                    R("\\$\\{", Token("delimiter.bracket", next: "@bracketCounting")),
                    R("[^\\\\`$]+", "string"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape.invalid"),
                    R("\\$", "string"),
                    R("`", "string", "@pop"),
                ],
                ["bracketCounting"] =
                [
                    R("\\{", "delimiter.bracket", "@bracketCounting"),
                    R("\\}", "delimiter.bracket", "@pop"),
                    Include("common"),
                ],
            },
        };

    private static BuiltInLanguage CreateEnhancedPythonLanguage() =>
        new(
            PythonLanguage.Definition.Registration,
            PythonLanguage.Definition.CreateConfiguration,
            CreateEnhancedPythonMonarchLanguage);

    private static MonarchLanguage CreateEnhancedPythonMonarchLanguage() =>
        new()
        {
            DefaultToken = "",
            TokenPostfix = ".python",
            Brackets =
            [
                new("{", "}", "delimiter.curly"),
                new("[", "]", "delimiter.bracket"),
                new("(", ")", "delimiter.parenthesis"),
            ],
            Attributes = new MonarchAttributes
            {
                ["controlKeywords"] = MonarchValue.StringArray([
                    "if", "elif", "else", "for", "while", "break", "continue", "pass", "return", "yield",
                    "try", "except", "finally", "raise", "with", "as", "import", "from", "assert",
                    "match", "case", "await",
                ]),
                ["keywords"] = MonarchValue.StringArray([
                    "def", "class", "lambda", "async", "and", "or", "not", "in", "is", "del",
                    "global", "nonlocal", "True", "False", "None",
                ]),
                ["builtinTypes"] = MonarchValue.StringArray([
                    "int", "float", "str", "bool", "bytes", "bytearray", "list", "dict", "set", "frozenset",
                    "tuple", "object", "type", "complex", "memoryview", "slice", "range",
                    "Exception", "ValueError", "TypeError", "KeyError", "RuntimeError",
                    "Any", "Optional", "Union", "Callable", "Iterable", "Sequence", "Mapping",
                ]),
                ["builtinFunctions"] = MonarchValue.StringArray([
                    "print", "len", "abs", "all", "any", "bin", "callable", "chr", "classmethod", "compile",
                    "delattr", "dir", "divmod", "enumerate", "eval", "exec", "filter", "format", "getattr",
                    "globals", "hasattr", "hash", "help", "hex", "id", "input", "isinstance", "issubclass",
                    "iter", "locals", "map", "max", "min", "next", "oct", "open", "ord", "pow", "property",
                    "repr", "reversed", "round", "setattr", "sorted", "staticmethod", "sum", "super",
                    "vars", "zip",
                ]),
                ["escapes"] = RegExp("\\\\(?:[abfnrtv\\\\\"'0]|x[0-9A-Fa-f]{2}|u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8})"),
            },
            Tokenizer = new MonarchStates
            {
                ["root"] =
                [
                    Include("@whitespace"),
                    Include("@numbers"),
                    Include("@strings"),
                    R("[,:;.]", "delimiter"),
                    R("[{}\\[\\]()]", "@brackets"),
                    R("@@[a-zA-Z_]\\w*(?:\\.[a-zA-Z_]\\w*)*", "decorator"),
                    R("(def)(\\s+)([a-zA-Z_]\\w*)", Groups("keyword", "", "function")),
                    R("(class)(\\s+)([a-zA-Z_]\\w*)", Groups("keyword", "", "type.identifier")),
                    R("[a-z_]\\w*(?=\\s*\\()", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@builtinTypes", "type"),
                        ("@default", "function"))),
                    R("[A-Z][a-zA-Z0-9_]*", Cases(
                        ("@keywords", "keyword"),
                        ("@builtinTypes", "type"),
                        ("@default", "type.identifier"))),
                    R("[a-zA-Z_]\\w*", Cases(
                        ("@controlKeywords", "keyword.flow"),
                        ("@keywords", "keyword"),
                        ("@builtinTypes", "type"),
                        ("@builtinFunctions", "function"),
                        ("@default", "variable"))),
                    R("[=+\\-*/%&|^~<>!]+", "delimiter"),
                ],
                ["whitespace"] =
                [
                    R("\\s+", "white"),
                    R("#.*$", "comment"),
                    R("'''", "string", "@endDocString"),
                    R("\"\"\"", "string", "@endDblDocString"),
                ],
                ["endDocString"] =
                [
                    R("'''", "string", "@pop"),
                    R("[^'\\\\]+", "string"),
                    R("\\\\.", "string.escape"),
                    R("'", "string"),
                ],
                ["endDblDocString"] =
                [
                    R("\"\"\"", "string", "@pop"),
                    R("[^\"\\\\]+", "string"),
                    R("\\\\.", "string.escape"),
                    R("\"", "string"),
                ],
                ["numbers"] =
                [
                    R("0[xX][0-9a-fA-F_]+", "number.hex"),
                    R("0[bB][01_]+", "number.hex"),
                    R("0[oO][0-7_]+", "number.hex"),
                    R("(?:\\d[\\d_]*\\.\\d[\\d_]*|\\.\\d[\\d_]*|\\d[\\d_]*)(?:[eE][+\\-]?\\d[\\d_]*)?[jJ]?", "number"),
                ],
                ["strings"] =
                [
                    R("[fF][rR]?'''|[rR][fF]'''", "string", "@endDocString"),
                    R("[fF][rR]?\"\"\"|[rR][fF]\"\"\"", "string", "@endDblDocString"),
                    R("[rRbBuU]{1,2}'''", "string", "@endDocString"),
                    R("[rRbBuU]{1,2}\"\"\"", "string", "@endDblDocString"),
                    R("[fF][rR]?'|[rR][fF]'", "string", "@fStringBody"),
                    R("[fF][rR]?\"|[rR][fF]\"", "string", "@fDblStringBody"),
                    R("[rRbBuU]{1,2}'|'", "string", "@stringBody"),
                    R("[rRbBuU]{1,2}\"|\"", "string", "@dblStringBody"),
                ],
                ["fStringBody"] =
                [
                    R("'", "string", "@pop"),
                    R("\\{\\{|\\}\\}", "string.escape"),
                    R("\\{", Token("delimiter.curly", next: "@fStringExpr")),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape"),
                    R("[^\\\\'\\{\\}]+", "string"),
                    R("\\}", "string"),
                ],
                ["fDblStringBody"] =
                [
                    R("\"", "string", "@pop"),
                    R("\\{\\{|\\}\\}", "string.escape"),
                    R("\\{", Token("delimiter.curly", next: "@fStringExpr")),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape"),
                    R("[^\\\\\"\\{\\}]+", "string"),
                    R("\\}", "string"),
                ],
                ["fStringExpr"] =
                [
                    R("\\}", Token("delimiter.curly", next: "@pop")),
                    R(":[^{}]+", "string"),
                    Include("@root"),
                ],
                ["stringBody"] =
                [
                    R("'", "string", "@pop"),
                    R("\\\\$", "string.escape"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape"),
                    R("[^\\\\']+$", "string", "@pop"),
                    R("[^\\\\']+", "string"),
                ],
                ["dblStringBody"] =
                [
                    R("\"", "string", "@pop"),
                    R("\\\\$", "string.escape"),
                    R("@escapes", "string.escape"),
                    R("\\\\.", "string.escape"),
                    R("[^\\\\\"]+$", "string", "@pop"),
                    R("[^\\\\\"]+", "string"),
                ],
            },
        };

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

    private static BuiltInLanguage CreateFormulaBuiltInLanguage() =>
        new(
            new LanguageExtensionPoint("formula")
            {
                Extensions = [".formula", ".fx"],
                Aliases = ["Formula", "formula", "fx"],
                Mimetypes = ["text/x-formula"],
            },
            () => new LanguageConfiguration
            {
                Brackets = [("(", ")")],
                AutoClosingPairs =
                [
                    new AutoClosingPairConditional("(", ")"),
                    new AutoClosingPairConditional("\"", "\"") { NotIn = ["string"] },
                    new AutoClosingPairConditional("'", "'") { NotIn = ["string"] },
                ],
                SurroundingPairs =
                [
                    new AutoClosingPair("(", ")"),
                    new AutoClosingPair("\"", "\""),
                    new AutoClosingPair("'", "'"),
                ],
                WordPattern = new System.Text.RegularExpressions.Regex(@"[A-Za-z_$][A-Za-z0-9_$.]*"),
            },
            () => new MonarchLanguage
            {
                DefaultToken = "",
                TokenPostfix = ".formula",
                IgnoreCase = true,
                Brackets =
                [
                    new("(", ")", "delimiter.parenthesis"),
                ],
                Tokenizer = new MonarchStates
                {
                    ["root"] =
                    [
                        R("[ \\t\\r\\n]+", ""),
                        R("\"(?:\"\"|[^\"\\\\]|\\\\.)*\"", "string"),
                        R("'(?:''|[^'\\\\]|\\\\.)*'", "string"),
                        R("\\b(?:true|false)\\b", "constant"),
                        R("\\b(?:and|or|not)\\b", "keyword.operator"),
                        R("[A-Za-z_$][A-Za-z0-9_$.]*(?=\\s*\\()", "entity.name.function"),
                        R("\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?", "number"),
                        R("\\.\\d+(?:[eE][+-]?\\d+)?", "number"),
                        R("[A-Za-z_$][A-Za-z0-9_$.]*", "variable"),
                        R("<=|>=|<>|!=|==|&&|\\|\\||[=+\\-*/%^&<>!]", "operator"),
                        R("[()]", "delimiter.parenthesis"),
                        R(",", "delimiter.comma"),
                    ],
                },
            });
}
